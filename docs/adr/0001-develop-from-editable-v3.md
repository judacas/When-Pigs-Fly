# 0001. Develop from the editable Unity V3 project

The historical default branch and V3 overlay omit parts of the Unity source tree. A fresh clone needs the full scene, packages, ProjectSettings, assets and stable GUIDs to open in Unity and validate reproducibly.

Base transitional `trunk` on verified commit `76a706b7513e74ea573806cc471827383056f4b5`. Review the migration in a PR targeting `trunk`. Preserve historical refs and the published tags. The eventual canonical branch is `main`. Daniel will handle the default-branch transition after reviewing the bootstrap and proving CI on both docs-only and external-fork PRs. See [maintainer workflow](../maintainers.md).

This provides a complete edit/test loop and protects the provenance of previous releases. Historical links should use explicit tags or commit IDs when the branch name matters.
