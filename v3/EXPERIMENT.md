# Preserve the Level 4 authoring tools

Includes the scene authoring and progression probe sources. The editor command regenerates the proposed level from the matching V2 Mac scene in an isolated Unity checkout. Verify level progression and playability before proposing integration.

Apply `v3/gameplay.patch` and then `v3/experiment.patch` from this branch to the matching V2 Mac Unity project. Check the experimental patch with `git apply --check` before applying it.
