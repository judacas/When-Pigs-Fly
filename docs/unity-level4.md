# Level 4

The editable `FinalScene` includes Level 4. The game advances into it at world X = 300 and reaches victory after X = 400. The authoring tool can regenerate the scene design when the Level needs further editing.

Run the progression probe with Unity 6000.6.6f1 from a disposable checkout:

```sh
"$UNITY_EDITOR" -batchmode -projectPath "$PWD" \
  -executeMethod Level4ProgressionProbe.Begin -logFile "$PWD/Logs/level4-progress.log"
```

The probe checks game startup, advancement from Level 3, Level 4 spawns and HUD, life loss and respawn, victory, and returning to Level 1. It calls the restart handlers directly to keep the batch probe independent of keyboard focus.
