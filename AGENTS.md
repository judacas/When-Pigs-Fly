# When Pigs Fly

- Open the Unity project at the root with Editor 6000.6.6f1. The build scene is `Assets/Scenes/FinalScene.unity`.
- Preserve asset GUIDs and stage asset and `.meta` moves together. Keep generated files out of Git.
- Stage the change and run `python3 Tools/CI/verify-unity-project.py`. Follow [Unity validation](docs/unity.md) for compile, test and review evidence. Project-specific procedures are in `.agents/skills/`.
- Keep public PR code and attachments away from credentials and private runners. Only Daniel merges and publishes.
- Use short-lived branches from the active development branch and propose changes in PRs with verification evidence.

## Agent skills

### Issue tracker

GitHub Issues is authoritative. See [issue tracker](docs/agents/issue-tracker.md).

### Triage labels

Use the five upstream roles. See [triage labels](docs/agents/triage-labels.md).

### Domain docs

Single-context layout. See [domain docs](docs/agents/domain.md).
