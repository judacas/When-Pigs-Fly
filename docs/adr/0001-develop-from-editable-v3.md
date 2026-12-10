# 0001. Develop from the editable Unity V3 project

The historical default branch and V3 overlay omit parts of the Unity source tree. A fresh clone needs the full scene, packages, ProjectSettings, assets and stable GUIDs to open in Unity and validate reproducibly.

Base transitional `trunk` on verified commit `76a706b7513e74ea573806cc471827383056f4b5`. Review the migration in a PR targeting `trunk`. Preserve historical refs and the published tags. Daniel merged the bootstrap PR and approved moving the default branch to `main` at `0faf5b127a25ea77ab255aa00ac4ff29db50309f`. The former default is preserved at commit `1a3575151c1fd09c2b4545b58a75a5b3952ce9ba` and the existing release tags. Later PRs can integrate on `develop` before promotion to `main`. Required status-check activation still depends on an external fork run. See [maintainer workflow](../maintainers.md).

This provides a complete edit/test loop and protects the provenance of previous releases. Historical links should use explicit tags or commit IDs when the branch name matters.
