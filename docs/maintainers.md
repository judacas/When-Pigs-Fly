# Maintainer workflow

Daniel Carvajal owns merge, release and permission decisions. Use GitHub Issues for work and PRs for review and evidence. Discuss user questions in Discussions and keep vulnerability reports private. A linked GitHub Project can show Issues as a board. Create it as the repository owner, set Status options to Backlog, Ready, In Progress, Review and Done, and move items manually. Disable template workflows that change item status automatically. GitHub CLI Project setup requires the project scope.

## Development branch

Use protected `develop` to integrate feature and fix PRs. Review promotion to protected `main` separately and build release candidates from reviewed commits that reach `main`. The previous default is preserved at commit `1a3575151c1fd09c2b4545b58a75a5b3952ce9ba`. Pin historical references to their commit IDs or tags.

Keep squash-only PRs, linear history, resolved threads and zero mandatory independent approvals while solo. Protect historical refs and automatically delete eligible merged branches. Keep maintenance branches for specific support needs.

Before requiring the `Unity project integrity` status check, verify a PR from an external fork. Review the first-time contributor workflow approval when GitHub requests one. Link the fork run in [issue #21](https://github.com/judacas/When-Pigs-Fly/issues/21), which also records the docs-only and development-branch runs. Then require that check from GitHub Actions.

Follow [release engineering](releasing.md) for candidate builds and publication.

## Publishing and permissions

Use GitHub-hosted runners for public PRs, read-only Actions defaults, committed full-SHA action pins and disabled Actions PR approvals. Review workflow diffs before approving a run. Treat issues, comments, diffs and attachments as untrusted. Keep credentialed builds on reviewed protected commits. Owners approve releases and manage the repository settings.

If scoped identities are needed later, prefer a repository-restricted GitHub App installation or fine-grained token with only the permissions required for the manual task. Grant Contents read for validation. Add Issues write only for triage, or Pull requests write when needed for PR management. Separate merge/admin and release credentials. Never place a human's personal token or Unity login in an untrusted workflow. See [GitHub Actions secure use](https://docs.github.com/en/actions/reference/security/secure-use).
