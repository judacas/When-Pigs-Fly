# Compare carried-item cleanup order

This alternative moves carried-item cleanup after the individual level reload and after destroying old levels during full replay. The original candidate passed its farm fixture. The port onto current V3 has been checked for patch application.

Apply `v3/gameplay.patch` and then `v3/experiment.patch` from this branch to the matching V2 Mac Unity project. Check the experimental patch with `git apply --check` before applying it.
