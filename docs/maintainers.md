# Maintainer workflow

Daniel Carvajal owns merge, release and permission decisions. Use GitHub Issues for work and PRs for review and evidence. Discuss user questions in Discussions and keep vulnerability reports private. A linked GitHub Project can show Issues as a board. Create it as the repository owner, set Status options to Backlog, Ready, In Progress, Review and Done, and move items manually. Disable template workflows that change item status automatically. GitHub CLI Project setup requires the project scope.

## Branch transition

1. Review the bootstrap PR against `trunk`. Check that the archived default `main`, historical branches and release tags still point to their recorded commits.
2. Verify the stable `Unity project integrity` check on a docs-only PR and on an external fork PR. Use a harmless documentation edit against a base branch that already contains the workflow. GitHub may require the maintainer to approve the fork's first workflow run. Verify it runs with no secrets on a GitHub-hosted runner and record links.
3. Require that check from GitHub Actions on `trunk` after verification. Keep PRs, resolved threads, squash-only merges, linear history, and zero mandatory independent reviews while solo. Confirm deletion and force pushes are disabled for protected refs. Use automatic deletion for eligible merged branches.
4. After Daniel approves the bootstrap and confirms required-check behavior, choose the cutover with him. Change the default to the verified protected branch. Renaming historical `main` later requires an explicit archival ref, link and GitHub redirect plan. Add the new canonical name to the CI push filter and protection before directing contributions there.

Keep maintenance and release branches for specific support needs. Keep historical links on pinned refs. For releases follow [release engineering](releasing.md).

## Publishing and permissions

Use GitHub-hosted runners for public PRs, read-only Actions defaults, committed full-SHA action pins and disabled Actions PR approvals. Review workflow diffs before approving a run. Treat issues, comments, diffs and attachments as untrusted. Keep credentialed builds on reviewed protected commits. Owners approve releases and manage the repository settings.

If scoped identities are needed later, prefer a repository-restricted GitHub App installation or fine-grained token with only the permissions required for the manual task. Grant Contents read for validation. Add Issues write only for triage, or Pull requests write when needed for PR management. Separate merge/admin and release credentials. Never place a human's personal token or Unity login in an untrusted workflow. See [GitHub Actions secure use](https://docs.github.com/en/actions/reference/security/secure-use).
