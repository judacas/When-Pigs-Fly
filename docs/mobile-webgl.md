# Private WebGL playtest

Build with Web Build Support for Unity 6000.6.6f1 from a disposable checkout of the reviewed commit. The preview build converts materials and writes temporary scene and texture import settings inside that checkout. The native desktop project uses its original rendering and settings.

```sh
WPF_WEB_OUTPUT=/absolute/path/to/new-site "$UNITY_EDITOR" \
  -batchmode -nographics -quit -buildTarget WebGL -projectPath "$PWD" \
  -executeMethod PrivateWebPlaytestBuild.Run -logFile /absolute/path/to/build.log
```

Serve the resulting directory using a private HTTP server that sends `.wasm` as `application/wasm`. Open the page on desktop and on a phone in both orientations. Wait for the Help overlay, verify that its edges and labels fit, then enter Level 1. Check the grass pattern, pig colors, trees, run HUD and touch controls. On a phone use Start / Replay, then drag and release the stick. Verify movement stops on release. Browser device emulation is useful for layout checks. A physical phone pass still checks Safari memory, safe-area and touch behavior.

The web renderer uses a compatible Built-in rendering fallback. HDRP-specific post-processing and the animated marker effect are outside the preview's fidelity target.
