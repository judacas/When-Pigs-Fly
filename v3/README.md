# V3 development lane

This is the public change set, not a complete Unity checkout or a playable build. Recover and mount the matching V2 Mac adaptation separately, then apply the cumulative gameplay patch from this folder to that clean checkout. The original public game and V2 archive are unchanged. The full local integration copy contains extracted assets, renderer data and machine settings that are not part of this source overlay.

- Open a scoped issue with steps to reproduce or observable acceptance criteria.
- Compare Codex and OpenCode on the same local model in isolated candidate branches. Require a fresh review and Unity Play Mode for gameplay changes.
- Keep the archive and stable branch out of development.
- Open a pull request into `v3` with the accepted patch and test evidence. The hosted check validates the public overlay; it does not replace compilation and Play Mode on the private Unity checkout.
- Only tag a playable V3 release once a clean build and gameplay smoke test pass. Mark source-only milestones as previews.
