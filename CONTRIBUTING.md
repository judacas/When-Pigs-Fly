# Contributing

Use [GitHub Issues](https://github.com/judacas/When-Pigs-Fly/issues) for proposal, bug and playtest reports. Check for an existing issue first. Describe the expected result, acceptance criteria, dependencies and how to verify the work. Follow the [code of conduct](CODE_OF_CONDUCT.md). For vulnerabilities, follow [Security](SECURITY.md).

1. Create a short-lived `feature/…`, `fix/…` or `refactor/…` branch from the active development branch (`trunk` during migration). Public contributors can use a fork.
2. Make the smallest change that satisfies the issue. Move or rename assets with their `.meta` files and stage them together. Record provenance and redistribution terms for new code and assets.
3. Run the [Unity checks](docs/unity.md) that cover your change. Include the test results and before/after visual evidence when gameplay or UI changes.
4. Open a PR against the same development branch. Link the issue, report any verification gaps and resolve review threads. Daniel makes the final squash-merge decision.

Builds, editor caches, logs and local evidence stay outside the source diff. Share evidence using PR attachments you have permission to post.
