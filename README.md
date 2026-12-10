# When Pigs Fly

A Unity game about launching pigs, by Daniel Carvajal. Model work is credited to Bisho Pramanik.

## Play

- [V2 Windows archive](https://github.com/judacas/When-Pigs-Fly/releases/tag/v2.0.0) is the surviving original public build. See the release notes for its checksum and provenance.
- [V3 alpha source preview](https://github.com/judacas/When-Pigs-Fly/releases/tag/v3.0.0-alpha.1) is a source patch. The editable V3 project is on the development branch.
- [Original project page](https://when-pigs-fly.itch.io/when-pigs-fly)

## Develop

Use [`develop`](https://github.com/judacas/When-Pigs-Fly/tree/develop) for contributions. Future releases come from reviewed commits on `main`. This checkout contains the full V3 Unity project. In Unity Hub, add its root using Editor **6000.6.6f1**, then open `Assets/Scenes/FinalScene.unity` and enter Play Mode. Press H in the game for controls.

Run `python3 Tools/CI/verify-unity-project.py` from the repository root after staging changes. See [Contributing](CONTRIBUTING.md) and the [Unity guide](docs/unity.md) for the test, playtest and review steps.

See [Licensing](LICENSE.md), [third-party notices](THIRD-PARTY-NOTICES.md) and [release provenance](docs/provenance.md) before reusing files or redistributing a build.
