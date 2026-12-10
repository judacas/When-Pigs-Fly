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
if [[ ! "$tag" =~ ^v(0|[1-9][0-9]*)(\.(0|[1-9][0-9]*)){2}(-(alpha|beta|rc)\.(0|[1-9][0-9]*))?$ ]]; then
  echo "Use a stable, alpha, beta or RC version tag." >&2
  exit 2
fi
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

python3 Tools/CI/verify-unity-project.py
mkdir "$output"
Tools/CI/run-unity-tests.sh EditMode
Tools/CI/run-unity-tests.sh PlayMode
bundle="$output/When Pigs Fly.app"
artifact="When-Pigs-Fly-$tag-macos.zip"
Tools/CI/build-macos.sh "$bundle"
ditto -c -k --keepParent "$bundle" "$output/$artifact"
python3 Tools/CI/release-metadata.py --tag "$tag" --commit "$commit" --target macos \
  --build-environment "macOS $(sw_vers -productVersion), $(uname -m) host, Mac Build Support, BuildOptions.None" \
  --output "$output/metadata" "$output/$artifact"
(cd "$output" && shasum -a 256 -c metadata/SHA256SUMS-macos.txt)
