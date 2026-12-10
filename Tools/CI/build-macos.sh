#!/usr/bin/env bash
set -euo pipefail

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
version=$(awk '$1 == "m_EditorVersion:" { print $2 }' "$root/ProjectSettings/ProjectVersion.txt")
editor=${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}
output=${1:-}
if [[ "$output" != /*.app || -e "$output" || -L "$output" ]]; then
  echo "Provide a new absolute .app output path." >&2
  exit 2
fi
parent=$(cd "$(dirname "$output")" && pwd -P)
case "$parent/" in
  "$root/"*) echo "Choose an output directory outside the checkout." >&2; exit 2 ;;
esac
mkdir -p "$root/Logs"
PIGS_MAC_OUTPUT="$parent/$(basename "$output")" "$editor" -batchmode -quit \
  -projectPath "$root" -buildTarget StandaloneOSX -executeMethod LocalMacBuild.Build \
  -logFile "$root/Logs/build-macos.log"
test -d "$output"
