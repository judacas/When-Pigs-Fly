#!/usr/bin/env bash
set -euo pipefail

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd -P)
cd "$root"
tag=${1:-}
commit=${2:-}
if [[ ! "$tag" =~ ^v((0|[1-9][0-9]*)(\.(0|[1-9][0-9]*)){2})(-(alpha|beta|rc)\.(0|[1-9][0-9]*))?$ ]]; then
  echo "Use a stable, alpha, beta or RC version tag." >&2
  exit 2
fi
expected_version=${BASH_REMATCH[1]}
channel=Stable
if [[ "$tag" == *-* ]]; then channel=Prerelease; fi
if [[ "$commit" != "$(git rev-parse HEAD)" ]]; then
  echo "The reviewed full SHA must be the checked-out commit." >&2
  exit 2
fi
upstream=https://github.com/judacas/When-Pigs-Fly.git
main_ref=$(git ls-remote --exit-code --refs "$upstream" refs/heads/main | cut -f1)
git fetch --quiet --no-tags "$upstream" refs/heads/main
if ! git merge-base --is-ancestor "$commit" "$main_ref"; then
  echo "The release commit must be in protected main history." >&2
  exit 2
fi
player_version=$(git show HEAD:ProjectSettings/ProjectSettings.asset | awk '$1 == "bundleVersion:" { print $2 }')
if [[ "$player_version" != "$expected_version" ]]; then
  echo "Unity player version is $player_version. Set it to $expected_version in the release PR." >&2
  exit 2
fi
if git ls-remote --exit-code --refs "$upstream" "refs/tags/$tag" >/dev/null; then
  echo "The tag $tag already exists." >&2
  exit 2
else
  status=$?
  if [[ "$status" != 2 ]]; then
    echo "Could not verify tag availability on origin." >&2
    exit "$status"
  fi
fi

printf '## Release source verified\n\n- Tag: `%s`\n- Commit: `%s`\n- Channel: %s\n- Unity player version: `%s`\n' \
  "$tag" "$commit" "$channel" "$player_version"
