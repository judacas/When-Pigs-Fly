---
name: unity-validation
description: Validate a When Pigs Fly Unity change with staged integrity checks, compilation and Edit Mode tests.
---

Stage the intended files and run `python3 Tools/CI/verify-unity-project.py`. Check the pinned Editor and run `Tools/CI/run-unity-tests.sh EditMode` for changes that affect the Unity project. Follow [Unity validation](../../../docs/unity.md#checks) for environment setup and evidence. Review import-generated changes before staging again.
