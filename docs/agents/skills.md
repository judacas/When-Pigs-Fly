# Agent skills

The [Matt Pocock collection](https://github.com/mattpocock/skills) supplies general engineering skills. This repo adds four Unity procedures in `.agents/skills/`. Use `grill-with-docs`, `to-spec` and `to-tickets` to define work, `triage` for issues, `implement`, `tdd` and `diagnosing-bugs` for implementation, and `codebase-design`, `code-review`, `pr` and `handoff` for architecture, review and transfer. Run them manually using the conventions in [issue tracker](issue-tracker.md).

## User-level install on macOS

The 27 skills in upstream's published plugin manifest were installed with [Vercel Skills CLI](https://github.com/vercel-labs/skills) at source commit `de544d8daf3a6da0c6e55fee8b0c136bef0b1b8e`. The manifest excludes experimental and frozen extras. The canonical directory is `~/.agents/skills`, which Codex reads directly. Claude Code uses links in `~/.claude/skills`. The existing Claude `grilling` registration is retained. Codex listed all 27 shared skills in its native inventory. Claude Code startup reported the 26 linked skills alongside its four existing personal skills. OpenCode 2.4.6 was targeted by the CLI through the same shared root. Its native skill API reported only bundled entries during validation, so discovery remains unverified on that version. Preserve that directory and any client profiles. Use one method per agent to avoid duplicate registration.

To update, review the desired upstream commit and compare its published manifest. Re-run the supported CLI against the revised pin with the manifest's approved names, using only Codex as the install target to update the shared files. In the following example set `MP_COMMIT` and `MP_MANIFEST` to the reviewed commit and the manifest in a checkout of that commit.

```bash
names=()
while IFS= read -r name; do names+=("$name"); done < <(jq -r '.skills[] | split("/") | last' "$MP_MANIFEST")
DISABLE_TELEMETRY=1 npm_config_ignore_scripts=true npx --yes skills@1.10.1 add \
  "https://github.com/mattpocock/skills.git#$MP_COMMIT" --global \
  --agent codex --skill "${names[@]}" --yes
```

Review new names for collisions, then add links for new skills only in clients that need them. Restart clients as needed and check their own skill list. Use `skills/list` on the [Codex app server](https://developers.openai.com/codex/app-server) or slash-command completion in Claude Code. Other supported clients may use the shared root or need a native installer. The [upstream installation guide](https://github.com/mattpocock/skills#installation-30-second-setup) documents Gemini CLI and GitHub Copilot methods. Avoid registering the native plugin on top of shared files.
