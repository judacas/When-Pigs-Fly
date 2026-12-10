"""Create checksum and provenance files for already-built release assets."""
import argparse
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import re
import subprocess

ROOT = Path(__file__).resolve().parents[2]


def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--tag", required=True)
    parser.add_argument("--commit", required=True)
    parser.add_argument("--target", required=True)
    parser.add_argument("--build-environment", required=True)
    parser.add_argument("--output", type=Path, required=True, help="new output directory")
    parser.add_argument("artifacts", nargs="+", type=Path)
    args = parser.parse_args()
    if not re.fullmatch(r"v(?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*)){2}(?:-(?:alpha|beta|rc)\.(?:0|[1-9][0-9]*))?", args.tag):
        parser.error("tag must be a stable or alpha/beta/rc version, for example v3.0.0-beta.1")
    if args.commit != git("rev-parse", "HEAD").decode().strip():
        parser.error("commit must match the full checkout HEAD")
    editor = git("show", "HEAD:ProjectSettings/ProjectVersion.txt").decode().splitlines()
    lock = git("show", "HEAD:Packages/packages-lock.json")
    entries = []
    names = set()
    for path in sorted(args.artifacts, key=lambda artifact: artifact.name):
        if path.name in names or not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9._-]*", path.name):
            parser.error(f"artifact names must be unique and portable: {path}")
        if not path.is_file() or path.is_symlink():
            parser.error(f"expected an artifact file: {path}")
        names.add(path.name)
        with path.open("rb") as stream:
            checksum = hashlib.file_digest(stream, "sha256").hexdigest()
        entries.append({"name": path.name, "sha256": checksum, "bytes": path.stat().st_size})

    suffix = args.target
    if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9_-]*", suffix):
        parser.error("use a portable target name, such as macos or windows-x64")
    args.output.mkdir()
    (args.output / f"SHA256SUMS-{suffix}.txt").write_text(
        "".join(f"{entry['sha256']}  {entry['name']}\n" for entry in entries), encoding="utf-8")
    metadata = {
        "commit": args.commit, "tag": args.tag, "editor": editor, "target": args.target,
        "build_environment": args.build_environment,
        "packages_lock_sha256": hashlib.sha256(lock).hexdigest(),
        "recorded_at": datetime.now(timezone.utc).isoformat(),
        "artifacts": entries,
    }
    (args.output / f"build-metadata-{suffix}.json").write_text(
        json.dumps(metadata, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
