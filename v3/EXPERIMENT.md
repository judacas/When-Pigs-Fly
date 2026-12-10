# Preview WebGL touch and gamepad inputs

Contains the gamepad bindings, WebGL input bridge, and touch overlay script and stylesheet. Add these to a suitably licensed WebGL template, include the stylesheet and script, and call `window.initUnityTouchControls(instance)` after the loader resolves the Unity instance. Check the exported game on touch hardware.

Apply `v3/gameplay.patch` and then `v3/experiment.patch` from this branch to the matching V2 Mac Unity project. Check the experimental patch with `git apply --check` before applying it.
