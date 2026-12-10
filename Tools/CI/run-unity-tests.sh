#!/usr/bin/env bash
set -euo pipefail

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
mode=${1:-}
case "$mode" in
  EditMode|PlayMode) ;;
  *) echo "Usage: UNITY_EDITOR=/path/to/Unity $0 EditMode|PlayMode" >&2; exit 2 ;;
esac
version=$(awk '$1 == "m_EditorVersion:" { print $2 }' "$root/ProjectSettings/ProjectVersion.txt")
editor=${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}
output="$root/Logs/Tests/$mode"
mkdir -p "$output"
rm -f "$output/results.xml"
args=(-batchmode -projectPath "$root" -runTests -testPlatform "$mode"
      -testResults "$output/results.xml" -logFile "$output/editor.log")
if [[ "$mode" == EditMode ]]; then
  args+=(-nographics)
fi
"$editor" "${args[@]}" || { status=$?; echo "Unity exited $status. See $output/editor.log" >&2; exit "$status"; }
python3 - "$output/results.xml" <<'PY'
from pathlib import Path
import sys
from xml.etree import ElementTree

path = Path(sys.argv[1])
if not path.is_file():
    raise SystemExit(f"Unity produced no test result: {path}")
result = ElementTree.parse(path).getroot()
if result.get("result") != "Passed" or int(result.get("passed", "0")) < 1:
    raise SystemExit(f"Unity tests did not pass: {path}")
print(f"{result.get('passed')} Unity test(s) passed. Results: {path}")
PY
