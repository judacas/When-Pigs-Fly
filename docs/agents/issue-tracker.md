# Issue tracker

GitHub Issues in [judacas/When-Pigs-Fly](https://github.com/judacas/When-Pigs-Fly/issues) holds tasks, specs and playtest reports. Verify the target with `gh repo view --json nameWithOwner` in a fresh checkout. Use `-R judacas/When-Pigs-Fly` in a fork.

- Read with `gh issue view <number>` and list with `gh issue list`.
- Create with `gh issue create --body-file <file>` and include acceptance criteria and verification.
- Use native sub-issues and blocking relationships when relevant. With recent `gh`, use `gh issue edit <parent> --add-sub-issue <child>` and `gh issue edit <child> --add-blocked-by <blocker>`.
- **PRs as a request surface: no.** Use PRs for changes and evidence.
- The optional Project is a manual view of Issues. Use Backlog, Ready, In Progress, Review and Done. GitHub Issues retains the work and discussion. Discuss pickup and assignment through the issue.
