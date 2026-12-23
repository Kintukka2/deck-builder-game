#!/usr/bin/env bash
# Copies everything that differs from the pristine port (inside ./unity-project)
# into overlay/, so it can be committed and sent back.
#
#   tools/capture.sh          capture changes
#   tools/capture.sh --yes    capture even if more than 500 files changed
#
# Run it after editing in Unity. Unity reserializes lots of files the first time
# a project is opened in a new version; if the count is huge, check before saying --yes.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
DEST="${DEST:-$ROOT/unity-project}"
OVERLAY="$ROOT/overlay"
GIT=(git -c core.longpaths=true)
YES=0
[ "${1:-}" = "--yes" ] && YES=1

die() { echo "error: $*" >&2; exit 1; }
[ -d "$DEST/.git" ] || die "no $DEST. Run ./setup.sh first."
[ -f "$DEST/.git/overlay-applied" ] || die "overlay not applied yet. Run ./setup.sh first, so capture can't wipe it."

cd "$DEST"
mapfile -d '' changed < <("${GIT[@]}" ls-files -m -o --exclude-standard -z)
mapfile -d '' deleted < <("${GIT[@]}" ls-files -d -z)
# Files owned by patches/*.sh are rebuilt by setup.sh, so they must not be copied into overlay/.
if [ -f "$ROOT/patches/touched.txt" ]; then
  kept=()
  for f in "${changed[@]}"; do
    [ -n "$f" ] || continue
    if ! grep -qxF -- "$f" "$ROOT/patches/touched.txt"; then kept+=("$f"); fi
  done
  changed=("${kept[@]}")
fi
total=$(( ${#changed[@]} + ${#deleted[@]} ))
echo "Changed or new files: ${#changed[@]}   Deleted files: ${#deleted[@]}"

if [ "$total" -gt 500 ] && [ "$YES" -ne 1 ]; then
  die "$total files differ from the port. That is a lot (a Unity re-import?). Re-run with --yes if intended."
fi

# Build the new overlay in a temp folder first; only swap it in if everything copied.
STAGE="$(mktemp -d)"
trap 'rm -rf "$STAGE"' EXIT

for f in "${changed[@]}"; do
  [ -n "$f" ] || continue
  [ -e "$f" ] || continue          # 'ls-files -m' also lists deleted files; those go in .deletions
  mkdir -p "$STAGE/$(dirname "$f")"
  cp -p -- "$f" "$STAGE/$f"
done

{
  echo "# Files removed from the port. One path per line, relative to the project root."
  for f in "${deleted[@]}"; do [ -n "$f" ] && echo "$f"; done
} > "$STAGE/.deletions"

# Keep our own housekeeping files, drop everything else, then move the new set in.
cp -p "$OVERLAY/_OVERLAY.md" "$STAGE/_OVERLAY.md" 2>/dev/null || true
[ -e "$STAGE/.gitkeep" ] || touch "$STAGE/.gitkeep"
find "$OVERLAY" -mindepth 1 -delete
cp -a "$STAGE"/. "$OVERLAY"/

echo "Captured into overlay/. Review with 'git status', then commit."
