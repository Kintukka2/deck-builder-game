# overlay/

Everything in here is copied on top of the Card Wars port by `../setup.sh`, using the same
relative paths as the Unity project. Example:

    overlay/Assets/StreamingAssets/Blueprints/db_Creatures.json
    -> unity-project/Assets/StreamingAssets/Blueprints/db_Creatures.json

Only files we have changed or added belong here. `.deletions` lists port files we removed.
Don't edit this folder's contents by hand after working in Unity: run `../tools/capture.sh`.
