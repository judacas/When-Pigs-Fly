"""Ensure public Unity overlay consists strictly of intended game scripts."""
import argparse
from pathlib import Path
import re
import subprocess
import sys

root=Path(__file__).resolve().parents[1]


def fail(message):
    raise SystemExit(message)


def check_pr_scope():
    changed = [line.rstrip('\n') for line in sys.stdin]
    allowed = (
        '.github/workflows/v3-overlay.yml',
        'tools/check-v3-overlay.py',
    )
    unexpected = [
        path for path in changed
        if path not in allowed and not path.startswith('v3/')
    ]
    if not changed:
        fail('No changed paths were provided for the pull request scope check.')
    if unexpected:
        fail('Pull request changes outside the V3 overlay scope: ' + ', '.join(unexpected))
    print('Validated pull request change scope.')


def check_overlay():
    patch = root / 'v3/gameplay.patch'
    if not patch.exists():
        if {path.name for path in patch.parent.iterdir()} != {'README.md'}:
            fail('V3 scaffolding may contain only README.md when no patch exists.')
        print('V3 branch scaffolding is valid; no patch in this commit.')
        return

    content = patch.read_bytes()
    if not 0 < len(content) < 200_000 or b'GIT binary patch' in content:
        fail('Patch must be non-empty, smaller than 200 KB, and text-only.')

    paths = re.findall(rb'^diff --git a/([^\n]+) b/([^\n]+)$', content, re.M)
    if not paths or len(paths) != content.count(b'\ndiff --git ') + int(content.startswith(b'diff --git ')):
        fail('Patch contains missing or malformed file references.')

    targets = set()
    for source, target in paths:
        if source != target or not re.fullmatch(
            rb'Assets/Scripts/Assembly-CSharp/[A-Za-z0-9_]+\.cs', source
        ):
            fail(f'Unexpected overlay path: {source.decode(errors="replace")}')
        if source in targets:
            fail(f'Duplicate overlay target: {source.decode()}')
        targets.add(source)

        script_name = source.rsplit(b'/', 1)[-1].decode()
        counterparts = [
            path for path in (root / 'Scripts').rglob(script_name)
            if path.is_file()
        ]
        if len(counterparts) != 1:
            fail(
                f'Overlay target {source.decode()} must map to exactly one '
                f'Scripts/**/*.cs source; found {len(counterparts)}.'
            )

    if b'new file mode' in content or b'deleted file mode' in content:
        fail('Overlay patches may modify existing scripts only.')
    subprocess.run(['git', 'apply', '--numstat', str(patch)], check=True, cwd=root)
    print('Validated patch syntax, Unity script references, and overlay scope.')


def check_logging_overlay():
    patch = root / 'v3/structured-logging.patch'
    if not patch.exists():
        return
    content = patch.read_bytes()
    if not 0 < len(content) < 20_000 or b'GIT binary patch' in content:
        fail('Structured logging patch must be non-empty, smaller than 20 KB, and text-only.')

    script_dir = 'Assets/Scripts/Assembly-CSharp/'
    expected = {script_dir + name for name in ('Variables.cs', 'WpfLog.cs', 'WpfLog.cs.meta')}
    headers = re.findall(rb'^diff --git a/(\S+) b/(\S+)$', content, re.M)
    if (len(headers) != len(expected)
            or any(source != target for source, target in headers)
            or {target.decode() for _, target in headers} != expected):
        fail('Unexpected file in the structured logging patch.')

    stats = subprocess.check_output(['git', 'apply', '--numstat', str(patch)], cwd=root, text=True)
    if sorted(row.split('\t', 2)[-1] for row in stats.splitlines()) != sorted(expected):
        fail('Unexpected patch target in the structured logging patch.')

    summary = subprocess.check_output(['git', 'apply', '--summary', str(patch)], cwd=root, text=True)
    additions = [f'create mode 100644 {script_dir}{name}' for name in ('WpfLog.cs', 'WpfLog.cs.meta')]
    if sorted(row.strip() for row in summary.splitlines()) != sorted(additions):
        fail('Structured logging must add the logger and its Unity metadata.')
    print('Validated structured logging patch syntax and scope.')


parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument(
    '--check-pr-scope',
    action='store_true',
    help='validate changed paths read from standard input',
)
if parser.parse_args().check_pr_scope:
    check_pr_scope()
else:
    check_overlay()
    check_logging_overlay()
