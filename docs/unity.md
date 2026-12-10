# Unity development and verification

Install Unity **6000.6.6f1** with Unity Hub and the target platform module. Open the repository root, await package resolution, open `Assets/Scenes/FinalScene.unity`, and check the Console. Close that checkout in the GUI before running batch commands.

## Checks

| Check | Entry point | Evidence |
| --- | --- | --- |
| Staged project integrity | `python3 Tools/CI/verify-unity-project.py` | Editor pin, Force Text, package lock, asset metadata and build scene GUIDs |
| Compile and Edit Mode | `Tools/CI/run-unity-tests.sh EditMode` | A clean import and result XML in `Logs/Tests/EditMode/` |
| Play Mode startup smoke | `Tools/CI/run-unity-tests.sh PlayMode` | Result XML and Editor log in `Logs/Tests/PlayMode/` |
| Gameplay or visual change | Unity Game view, or a local player build | Matched before/after screenshots, video where motion matters, and concise playtest results |

Set `UNITY_EDITOR` to the executable when it is outside the default macOS Hub path. On Windows set the executable path in a Bash environment or run from Unity's Test Runner. A usable graphics environment is needed for Play Mode because the project uses HDRP. Unity writes import and editor-generated files on open. Review the working tree after a run and keep incidental asset rewrites separate.

## Gameplay smoke and evidence

Use a fresh Play Mode session and verify the title and help flow, camera framing, controls, HUD and lives on level start. Use H for controls. Move, pick up a Pig, use a Catapult, and verify its reset and the landing or respawn. Repeat Defeat and Retry twice, check the HUD and active Level, then exercise Full restart and the victory-to-restart path when the PR touches those behaviors. Record each exercised path and its result. The automated smoke test covers startup bindings, both Help shortcuts, the restart momentum reset and [lifecycle logs](unity-logs.md). Playtest input and visual behavior through the Game view or a local player.

Capture the same viewport size, camera position, scene or Level, and inputs on baseline and candidate commits. Label evidence with the commit, Editor, platform, resolution, steps and elapsed time if relevant. Share screenshots or a short clip in the PR. Scene and prefab reviews can also use a before/after JSON export from the existing Editor method `LabSceneEvidence.Export` with `PIGS_SCENE_EVIDENCE` set to an absolute output path. Inspect asset references and changes to relevant serialized fields.

## Git and Unity assets

Use Force Text and commit `.meta` files alongside assets and folders. Move assets in Unity or move the file and its `.meta` together. Use the asset's existing GUID when moving or modifying it. The validator explicitly allows two retained empty-folder metas from recovery, `Assets/Plugins.meta` and `Assets/Shader.meta`.

For scene, prefab, animation and controller merges, add UnityYAMLMerge to the checkout's Git configuration. Use the executable that ships with the pinned editor. For a Hub install on macOS:

```sh
git config --local merge.unityyamlmerge.name 'Unity Smart Merge'
git config --local merge.unityyamlmerge.driver '"/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/Tools/UnityYAMLMerge" merge -p %O %B %A %A'
```

Adjust the executable path on other systems. Review merged files in Unity and save only intended changes. Unity's [Smart Merge reference](https://docs.unity.com/en-us/engine/6000.6/manual/get-started/project-configuration/version-control/smart-merge) describes tool setup. Unity `.asset` files can be text or binary. Inspect their format before adding a specific merge rule.

Discuss Git LFS before adding a new large binary file. Check rights, storage and bandwidth first. If approved, track the new path with Git LFS, commit its attributes and verify a fresh clone downloads the actual object. Keep the current history and existing asset objects intact.

## Hosted CI

The GitHub-hosted integrity job uses no stored secrets and runs for docs-only changes. Review GitHub's external-contributor workflow approvals before requiring the job. Never send untrusted code or assets to a personal machine or a credentialed Unity job. Run Editor tests on a reviewed commit using the maintainer's existing entitlement.

[GameCI activation](https://game.ci/docs/github/activation/) needs Unity activation. The common Personal setup requires Unity account secrets, which public forks cannot use. Unity Build Automation depends on DevOps subscription and available Editor images, and measures build minutes, concurrency and storage. [Unity Build Automation pricing and usage](https://docs.unity.com/en-us/build-automation/pricing-and-usage). Revisit either route only for reviewed commits once entitlement, exact Editor availability, fork isolation and actual costs are verified.
