# Prepare a release

Daniel reviews rights, candidate, tag and publication. Keep existing archives and their provenance as described in [Release and asset provenance](provenance.md). Confirm redistribution rights for every included asset and notice before preparing a public build.

1. Choose the reviewed commit on the protected development line. Record the full SHA, Unity Editor and revision, package lock, target and modules, build options, operating system and toolchain. Make any version or release-note change in a PR first.
2. Build from a fresh checkout pinned to that SHA. Use Unity Build Profiles for the selected platform. Set the exact player version in the release PR and record the relevant Unity profile and architecture. The local script below builds a macOS candidate using the checked-in Editor entry point. Run tests, launch each target build, and record smoke evidence before describing platform support.
3. Archive each player separately with stable names such as `When-Pigs-Fly-v3.0.0-beta.1-macos.zip`. Include applicable notices and record metadata and SHA-256 for the final distributable files:

   ```sh
   python3 Tools/CI/release-metadata.py --tag v3.0.0-beta.1 --commit <full-sha> \
       --target macos --build-environment 'Unity macOS module, macOS version, architecture and options' \
       --output /tmp/wpf-macos-metadata /tmp/When-Pigs-Fly-v3.0.0-beta.1-macos.zip
   ```

   Record any nondeterministic build inputs. Test a second clean build when reproducibility matters. Unity archives may contain timestamps, local signatures and platform-specific files, so compare logical contents when byte-for-byte reproducibility is unavailable.
4. Daniel creates a new annotated SemVer tag at the verified SHA. Use `vMAJOR.MINOR.PATCH-alpha.N`, `-beta.N` or `-rc.N` for preview tags. Keep their GitHub release marked prerelease. The stable channel uses `vMAJOR.MINOR.PATCH` and the GitHub latest stable release.
5. Daniel creates a draft release at the exact tag, generates release notes in GitHub (or uses `gh release create --verify-tag --draft --generate-notes` with the new tag), and adds player archives, checksum and metadata files. Review notes, download and verify the draft assets and publish manually when ready. Published immutable releases lock the tag and assets, so assemble everything before publication. See [immutable releases](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository).
6. If builds later run in a trusted GitHub Actions workflow, consider [artifact attestations](https://docs.github.com/en/actions/how-tos/secure-your-work/use-artifact-attestations/use-artifact-attestations) using a narrowly scoped publishing workflow. A local build can be traced to its commit using the metadata and SHA-256 checksums.

## Local macOS candidate

Use the pinned Editor and Mac Build Support, and Python 3.11 or later for metadata. Pass a new output path outside the checkout. Current distribution status and rights are in the [provenance record](provenance.md).

```sh
Tools/CI/build-macos.sh /absolute/output/WhenPigsFly.app
```
