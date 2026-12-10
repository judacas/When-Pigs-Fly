# Preview first catapult guidance

Ports the first-catapult HUD and the Editor smoke probe onto the current V3 replay behavior. The original fixture staged some interactions directly. A fresh playthrough should verify the unassisted walk, pickup, aim, toss and launch from the first spawn.

Apply `v3/gameplay.patch` and then `v3/experiment.patch` from this branch to the matching V2 Mac Unity project. Check the experimental patch with `git apply --check` before applying it.
