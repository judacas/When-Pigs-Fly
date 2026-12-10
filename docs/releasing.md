# Prepare a release

Daniel reviews rights, candidate, tag and publication. Keep existing archives and their provenance as described in [Release and asset provenance](provenance.md). Confirm redistribution rights for every included asset and notice before preparing a public build.

1. Choose the reviewed commit on protected `main`. Record the full SHA, Unity Editor and revision, package lock, target and modules, build options, operating system and toolchain. Make any version or release-note change in a PR first.
2. Build from a fresh checkout pinned to that SHA. Use Unity Build Profiles for the selected platform. Set the numeric player version in the release PR (for example, `3.0.0` for `v3.0.0-beta.1`) and record the relevant Unity profile and architecture. The local script below builds a macOS candidate using the checked-in Editor entry point. Run tests, launch each target build, and record smoke evidence before describing platform support.
3. Run the manual [Release preflight workflow](https://github.com/judacas/When-Pigs-Fly/actions/workflows/release-preflight.yml) on `main` with the reviewed SHA and proposed tag. It checks the exact commit, player version, unused tag and staged project integrity. Archive each player separately with stable names such as `When-Pigs-Fly-v3.0.0-beta.1-macos.zip`. Include applicable notices and record metadata and SHA-256 for the final distributable files:

   ```sh
   python3 Tools/CI/release-metadata.py --tag v3.0.0-beta.1 --commit <full-sha> \
       --target macos --build-environment 'Unity macOS module, macOS version, architecture and options' \
       --output /tmp/wpf-macos-metadata /tmp/When-Pigs-Fly-v3.0.0-beta.1-macos.zip
   ```

   Record any nondeterministic build inputs. Test a second clean build when reproducibility matters. Unity archives may contain timestamps, local signatures and platform-specific files, so compare logical contents when byte-for-byte reproducibility is unavailable.
4. Daniel creates a new annotated SemVer tag at the verified SHA. Use `vMAJOR.MINOR.PATCH-alpha.N`, `-beta.N` or `-rc.N` for preview tags. Keep their GitHub release marked prerelease. The stable channel uses `vMAJOR.MINOR.PATCH` and the GitHub latest stable release.
5. Daniel creates a draft release at the exact tag, generates release notes in GitHub (or uses `gh release create --verify-tag --draft --generate-notes` with the new tag), and adds player archives, checksum and metadata files. Review notes, download and verify the draft assets and publish manually when ready. Published immutable releases lock the tag and assets, so assemble everything before publication. See [immutable releases](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository).
6. If builds later run in a trusted GitHub Actions workflow, consider [artifact attestations](https://docs.github.com/en/actions/how-tos/secure-your-work/use-artifact-attestations/use-artifact-attestations) using a narrowly scoped publishing workflow. A local build can be traced to its commit using the metadata and SHA-256 checksums.

## macOS release candidates

Use Unity 6000.6.6f1 with Mac Build Support, a usable graphics session for Play Mode, Bash, Git and Python 3.11 or later. The release tool checks a clean checkout at the supplied commit, runs integrity, Edit Mode and Play Mode checks, builds the app, packages it and verifies the SHA-256 manifest. Start from the reviewed commit on `main`. Use a new output directory outside the checkout.

```sh
Tools/CI/prepare-macos-release.sh v3.0.0-beta.1 <full-reviewed-sha> /absolute/path/to/new-candidate
```

The output includes the ZIP, checksum, JSON metadata and Unity logs. The ZIP includes the app and the repository license notices. The build uses a separate checkout of the selected commit. Launch and playtest the candidate before publication. Signing and notarization are separate steps if the distribution target requires them. Run the same release checks on the final signed distributable, and generate metadata for those final bytes.

## CI and build trust

GitHub Actions runs a read-only preflight on protected `main`. The Unity build runs in a licensed local editor from the same reviewed SHA. No external build service, Unity secrets or self-hosted runner is needed for the current workflow. Keep public PR workflows on GitHub-hosted runners. The maintainer reviews the candidate and its final checksums before manually attaching files and publishing the GitHub Release.
