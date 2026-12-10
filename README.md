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

## Mobile WebGL preview

Install Web Build Support for Unity 6000.6.6f1. Run the build from a disposable
checkout. The preview builder converts HDRP materials in that checkout to the
built-in pipeline. It writes output to a new absolute directory supplied in
`WPF_WEB_OUTPUT`.

```sh
"$UNITY_EDITOR" -batchmode -nographics -quit \
  -projectPath "$PWD" -executeMethod PrivateWebPlaytestBuild.Run \
  -logFile "$WEB_BUILD_LOG"
```

Serve the build directory over HTTP and open it on a touch device. The
MobilePlaytest template includes the original touch overlay and its gamepad
bridge. It uses a project-owned host page and CSS in place of the stock Unity
template's graphics, diagnostic chrome and branding.
