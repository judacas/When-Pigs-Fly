# When Pigs Fly Unity source

Open this checkout at its root in Unity 6000.6.6f1. Unity Package Manager
resolves the dependencies in `Packages/manifest.json`. Open
`Assets/Scenes/FinalScene.unity` and enter Play Mode.

This project carries the V3 gameplay updates through the victory restart guard.
The public `v3` branch carries the source overlay, and `main` and `v2` carry
the older release material. Keep gameplay branches based on `unity-v3`.

Run `python3 Tools/CI/verify-unity-project.py` after staging or committing changes
to check the tracked Unity layout and scene metadata. Build outputs and editor
caches are local. See [third-party notices](THIRD-PARTY-NOTICES.md).

## Level 4 preview

The checked-in FinalScene already contains Level 4. The Editor authoring tool
can regenerate it from the preceding level, and the progression probe is
available as `Level4ProgressionProbe.Begin`.
