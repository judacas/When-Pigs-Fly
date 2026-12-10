# Unity lifecycle logs

This branch includes the logger in the Unity project.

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
