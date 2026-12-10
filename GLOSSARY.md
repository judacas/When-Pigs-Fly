# When Pigs Fly

## Language

**Level** is a playable area within the game scene, with its own spawn points and gameplay settings.

**Catapult** launches a Pig. Its availability and reset behavior are part of the Level state.

**Life** is an attempt shown by the heart display. Losing the final Life triggers Defeat.

**Defeat** is the end state after the last Life is lost. Avoid using “respawn” for this state.

**Retry** starts gameplay again after Defeat. Avoid “full restart” for a retry that should resume directly in gameplay.

**Full restart** runs the initial startup sequence again.

## Relationships

- `FinalScene` contains the Levels and the UI.
- A Level contains Pig and Catapult spawn points.
- Retry and Full restart have distinct entry points and should be verified separately.

## Flagged ambiguities

- “V3 source” may refer to the public overlay or the complete Unity project. Say “V3 overlay” or “editable V3 project” when provenance matters.
