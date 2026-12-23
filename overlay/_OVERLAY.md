# overlay/

Everything in here is copied on top of the Card Wars port by `../setup.sh`, using the same
relative paths as the Unity project. Example:

    overlay/Assets/StreamingAssets/Blueprints/db_Creatures.json
    -> unity-project/Assets/StreamingAssets/Blueprints/db_Creatures.json

Only files we have changed or added belong here. `.deletions` lists port files we removed.
Don't edit this folder's contents by hand after working in Unity: run `../tools/capture.sh`.

Prefer `../patches/*.sh` for edits to the port's text files, so the repo holds only our edits and
not copies of the original content. Use the overlay for new files of ours, and for changed files
that can't be patched (scenes, binary assets). Files listed in `../patches/touched.txt` belong to
patches and are skipped by capture.
