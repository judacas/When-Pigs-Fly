# Unity lifecycle logs

Apply `gameplay.patch` from this directory to the matching V2 Mac Unity project,
then check and apply `structured-logging.patch` from the Unity project root.

```sh
git apply --check /path/to/v3/structured-logging.patch
git apply /path/to/v3/structured-logging.patch
```

The Unity Console and player log record lifecycle events on lines starting with
`[WPF] `, followed by a JSON object. The object has a numeric `version` of
`1`, an `eventName`, and numeric `level` and `lives` fields.

- `level_loaded` records a level load through the level selection path.
- `life_lost` records the post-decrement life count before the defeat check.
- `run_reset` records the starting level and lives after a full reset.

The Unity Play Mode smoke test on the V3 overlay observed two `level_loaded`
records, one `life_lost` record and two `run_reset` records. It used keyboard
input for R and Enter and checked for duplicate events after replay.

To inspect a particular Editor or player log, use its exact path.

```sh
grep -F '[WPF] ' "$UNITY_LOG_FILE"
```
