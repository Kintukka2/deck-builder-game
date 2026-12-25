# deck-builder-game

Private experiment: a roguelite deck-builder about medieval armies riding dinosaurs, built
on top of a local copy of a Card Wars port and replaced piece by piece.

Design decisions so far: [docs/design-notes.md](docs/design-notes.md)

## How this repo works

This repo is small on purpose. It does not contain the port. It contains only what we change.

| Path | What it is |
|---|---|
| `PORT_COMMIT` | The exact port commit we build on |
| `UNITY_VERSION` | The Unity Editor version the project needs |
| `patches/` | Our edits to the port's own files: `.sh` scripts for data, `.patch` diffs for code. Preferred: they store only our edits |
| `overlay/` | New files of ours, and changed binaries/scenes that can't be patched, using the project's own paths |
| `setup.sh` | Builds `unity-project/` = port + overlay |
| `tools/capture.sh` | Copies your edits from `unity-project/` back into `overlay/` |

## First-time setup (Windows: use Git Bash)

```bash
PORT_SOURCE=/path/to/your/local/port ./setup.sh    # uses your own copy of the port
# or, without PORT_SOURCE, it downloads the pinned commit (about 400 MB)
```

Then install Unity **6000.0.85f2** in Unity Hub (exactly that version, not 6.7), and add
`unity-project/` as a project.

## Round trip

1. We change data or code in `overlay/` and push.
2. You pull and run `./setup.sh` to re-apply the overlay.
3. If you edit inside Unity, run `tools/capture.sh`, commit `overlay/`, and push. Capture copies
   whole changed files, so check `git status` first and prefer a patch script when the change is
   to a text file (so we don't commit copies of the port's own content).

## Checking the nations

With Unity 6000.0.85f2 installed, this loads the faction table and checks every nation is wired
up. The result is written to `unity-project/Logs/nationcheck.txt`:

```bash
Unity -batchmode -nographics -projectPath unity-project -executeMethod NationCheck.Run
```

## Playing a battle automatically (Linux)

```bash
tools/battle-test.sh                                        # quest 2, default deck
BOT_PLAYER_DECK=Nations_Test_Deck tools/battle-test.sh      # player uses the new nations
BOT_DECK_BUILDER=1 tools/battle-test.sh                     # build a deck first, then fight
tools/balance.sh                                            # win rates of every nation against every other
```

The report and pictures land in `unity-project/Logs/battle/`.
