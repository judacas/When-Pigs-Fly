# Unity lifecycle logs

The Unity Console and player log include JSON records with the `[WPF]` prefix. Use them when investigating progress, restarts and lives.

| Event | When emitted |
| --- | --- |
| `level_loaded` | A Level is selected and its objects are spawned, including on Full restart |
| `life_lost` | The current attempt ends and the life count has been decremented |
| `run_reset` | Full restart restores the starting Level and starting lives |

Each record has `version`, `eventName`, `level`, and `lives`. The game writes these records to Unity's standard logs alongside other messages.
