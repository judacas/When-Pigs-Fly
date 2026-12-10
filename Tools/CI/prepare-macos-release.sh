#!/usr/bin/env bash
set -euo pipefail

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd -P)
cd "$root"
if [[ $# != 3 ]]; then
  echo "Usage: $0 <release-tag> <full-commit-sha> <new-absolute-output-directory>" >&2
  exit 2
fi
tag=$1
commit=$2
output=$3
if [[ "$(git rev-parse HEAD)" != "$commit" || -n "$(git status --porcelain)" ]]; then
  echo "Start from a clean checkout at the full reviewed release SHA." >&2
  exit 2
fi
if [[ "$output" != /* || -e "$output" || -L "$output" ]]; then
  echo "Provide a new absolute output directory outside the checkout." >&2
  exit 2
fi
parent=$(cd "$(dirname "$output")" && pwd -P)
case "$parent/" in
  "$root/"*) echo "Choose an output directory outside the checkout." >&2; exit 2 ;;
esac
output="$parent/$(basename "$output")"

Tools/CI/check-release-source.sh "$tag" "$commit"
mkdir "$output"
scratch=$(mktemp -d)
checkout="$scratch/source"
cleanup() {
  status=$?
  cd "$root"
  if [[ -d "$checkout/Logs" ]]; then
    ditto "$checkout/Logs" "$output/Logs" || true
  fi
  if [[ -d "$checkout" ]]; then
    git worktree remove --force "$checkout" || true
  fi
  if [[ -n "${package:-}" ]]; then rm -rf -- "$package"; fi
  rmdir "$scratch" || true
  exit "$status"
}
trap cleanup EXIT
git worktree add --quiet --detach "$checkout" "$commit"
cd "$checkout"
python3 Tools/CI/verify-unity-project.py
Tools/CI/run-unity-tests.sh EditMode
Tools/CI/run-unity-tests.sh PlayMode
package="$scratch/When Pigs Fly"
mkdir "$package"
cp LICENSE.md THIRD-PARTY-NOTICES.md "$package/"
cp -R licenses "$package/"
bundle="$package/When Pigs Fly.app"
artifact="When-Pigs-Fly-$tag-macos.zip"
Tools/CI/build-macos.sh "$bundle"
ditto -c -k --keepParent "$package" "$output/$artifact"
python3 Tools/CI/release-metadata.py --tag "$tag" --commit "$commit" --target macos \
  --build-environment "macOS $(sw_vers -productVersion), $(uname -m) host, Mac Build Support, BuildOptions.None" \
  --output "$output/metadata" "$output/$artifact"
(cd "$output" && shasum -a 256 -c metadata/SHA256SUMS-macos.txt)
