#!/usr/bin/env bash
# Builds ./unity-project  =  pinned Card Wars port  +  our overlay/.
#
#   ./setup.sh                      first run: fetch the port, apply the overlay
#   ./setup.sh                      later runs: just re-apply the overlay
#   PORT_SOURCE=/path/to/port ./setup.sh
#                                   use your own local copy of the port instead of
#                                   downloading it (it must match PORT_COMMIT, or at
#                                   least be close to it)
#
# On Windows run this from Git Bash (installed with Git for Windows).
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PORT_URL="https://github.com/shishkabob27/CardWars.git"
PORT_COMMIT="$(tr -d '[:space:]' < "$ROOT/PORT_COMMIT")"
UNITY_VERSION="$(tr -d '[:space:]' < "$ROOT/UNITY_VERSION")"
DEST="${DEST:-$ROOT/unity-project}"
OVERLAY="$ROOT/overlay"
GIT=(git -c core.longpaths=true)

die() { echo "error: $*" >&2; exit 1; }

case "${1:-}" in
  "") ;;
  -h|--help) sed -n '2,12p' "$0"; exit 0 ;;
  *) die "unknown argument '$1' (try --help)" ;;
esac

unpack_from_local() {
  local src="$1"
  [ -f "$src/ProjectSettings/ProjectVersion.txt" ] || die "PORT_SOURCE '$src' is not a Unity project"
  echo "Copying port from $src ..."
  mkdir -p "$DEST"
  (cd "$src" && tar --exclude=./.git --exclude=./Library --exclude=./Temp --exclude=./Logs \
        --exclude=./obj --exclude=./UserSettings -cf - .) | (cd "$DEST" && tar -xf -)
  # Local baseline, so tools/capture.sh can tell what we changed.
  "${GIT[@]}" -C "$DEST" init -q
  "${GIT[@]}" -C "$DEST" config user.name  "overlay-baseline"
  "${GIT[@]}" -C "$DEST" config user.email "overlay-baseline@localhost"
  "${GIT[@]}" -C "$DEST" add -A
  "${GIT[@]}" -C "$DEST" commit -q -m "port baseline"
}

unpack_from_github() {
  echo "Fetching port $PORT_COMMIT from GitHub (about 400 MB) ..."
  mkdir -p "$DEST"
  "${GIT[@]}" -C "$DEST" init -q
  "${GIT[@]}" -C "$DEST" remote add origin "$PORT_URL"
  if "${GIT[@]}" -C "$DEST" fetch -q --depth 1 origin "$PORT_COMMIT" 2>/dev/null; then
    "${GIT[@]}" -C "$DEST" checkout -q FETCH_HEAD
  else
    echo "Could not fetch the pinned commit directly; falling back to the default branch."
    "${GIT[@]}" -C "$DEST" fetch -q --depth 1 origin HEAD
    "${GIT[@]}" -C "$DEST" checkout -q FETCH_HEAD
    got="$("${GIT[@]}" -C "$DEST" rev-parse HEAD)"
    [ "$got" = "$PORT_COMMIT" ] || echo "warning: got $got, expected $PORT_COMMIT. The port has moved; your local copy (PORT_SOURCE) is safer."
  fi
  "${GIT[@]}" -C "$DEST" config user.name  "overlay-baseline"
  "${GIT[@]}" -C "$DEST" config user.email "overlay-baseline@localhost"
}

if [ ! -d "$DEST/.git" ]; then
  [ ! -e "$DEST" ] || [ -z "$(ls -A "$DEST")" ] || die "$DEST exists but was not made by this script. Move it away first."
  if [ -n "${PORT_SOURCE:-}" ]; then unpack_from_local "$PORT_SOURCE"; else unpack_from_github; fi
else
  echo "Port already unpacked in $DEST; re-applying overlay only."
fi

# 1. Copy overlay files over the port.
echo "Applying overlay ..."
(cd "$OVERLAY" && tar --exclude=./_OVERLAY.md --exclude=./.deletions --exclude=./.gitkeep -cf - .) \
  | (cd "$DEST" && tar -xf -)

# 2. Remove files the overlay deletes.
if [ -f "$OVERLAY/.deletions" ]; then
  while IFS= read -r line || [ -n "$line" ]; do
    case "$line" in ""|"#"*) continue ;; esac
    rm -f -- "$DEST/$line"
  done < "$OVERLAY/.deletions"
fi

# 3. Run the patch scripts (small, repeatable edits to the port's own text files).
for patch in "$ROOT"/patches/*.sh "$ROOT"/patches/*.patch; do
  [ -e "$patch" ] || continue
  echo "Patch: $(basename "$patch")"
  case "$patch" in
    *.sh) bash "$patch" "$DEST" ;;
    *.patch)
      # Remember what was applied: a later patch may change the same lines, and then the
      # "is it already in?" check below can no longer recognise the earlier one.
      id="$(basename "$patch") $(cksum < "$patch" | cut -d' ' -f1)"
      applied="$DEST/.git/applied-patches"; touch "$applied"
      # --ignore-whitespace so Windows line endings don't stop a patch applying
      if grep -qxF -- "$id" "$applied"; then
        echo "  already applied"
      elif "${GIT[@]}" -C "$DEST" apply --ignore-whitespace --check --reverse "$patch" 2>/dev/null; then
        echo "  already applied"
        echo "$id" >> "$applied"
      else
        "${GIT[@]}" -C "$DEST" apply --ignore-whitespace "$patch"
        echo "$id" >> "$applied"
      fi ;;
  esac
done

touch "$DEST/.git/overlay-applied"
echo
echo "Done. Next:"
echo "  1. Install Unity $UNITY_VERSION in Unity Hub (exactly this version)."
echo "  2. Hub > Projects > Add > $DEST"
echo "  3. After you change things inside Unity, run tools/capture.sh to copy"
echo "     your changes back into overlay/ so they can be committed."
