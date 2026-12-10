"""Check the staged Unity project layout without an editor or network."""
import json
from pathlib import Path, PurePosixPath
import re
import subprocess

ROOT = Path(__file__).resolve().parents[2]
EDITOR_VERSION = "6000.6.6f1"
MAIN_SCENE = "Assets/Scenes/FinalScene.unity"
# Recovery retained these folder GUIDs. Git doesn't carry their empty folders.
EMPTY_FOLDER_METAS = {"Assets/Plugins.meta", "Assets/Shader.meta"}
GENERATED_DIRS = {
    "library", "temp", "obj", "logs", "usersettings", "build", "builds",
    "memorycaptures", "recordings", ".vs", ".idea",
}


def require(condition, message):
    if not condition:
        raise SystemExit(message)


def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT)


def staged(path):
    return git("show", f":{path}").decode("utf-8-sig")


def main():
    index = git("ls-files", "--stage", "-z").decode().split("\0")
    tracked = {}
    for entry in filter(None, index):
        details, path = entry.split("\t", 1)
        mode, _, stage = details.split()
        require(stage == "0", f"Unmerged index entry: {path}")
        require(path.split("/")[0].casefold() not in GENERATED_DIRS,
                f"Generated file tracked: {path}")
        tracked[path] = mode

    required = {
        MAIN_SCENE, f"{MAIN_SCENE}.meta", "Packages/manifest.json",
        "Packages/packages-lock.json", "ProjectSettings/ProjectVersion.txt",
        "ProjectSettings/EditorSettings.asset",
        "ProjectSettings/EditorBuildSettings.asset",
    }
    require(required <= tracked.keys(), f"Missing required files: {sorted(required - tracked.keys())}")
    version = staged("ProjectSettings/ProjectVersion.txt")
    require(f"m_EditorVersion: {EDITOR_VERSION}" in version.splitlines(),
            f"Expected Unity Editor {EDITOR_VERSION}")
    settings = staged("ProjectSettings/EditorSettings.asset")
    require("  m_SerializationMode: 2" in settings.splitlines(), "Use Force Text serialization")

    asset_files = {path for path in tracked if path.startswith("Assets/")}
    asset_dirs = {
        str(parent) for path in asset_files for parent in PurePosixPath(path).parents
        if str(parent).startswith("Assets/")
    }
    folded_paths = {}
    for path in sorted(asset_files | asset_dirs):
        other = folded_paths.setdefault(path.casefold(), path)
        require(path == other, f"Case collision: {other} and {path}")
    guids = {}
    for path in sorted(asset_files | asset_dirs):
        if path in asset_dirs or not path.endswith(".meta"):
            require(f"{path}.meta" in asset_files, f"Missing meta: {path}.meta")
            continue
        require(path[:-5] in asset_files | asset_dirs or path in EMPTY_FOLDER_METAS,
                f"Orphan meta: {path}")
        match = re.search(r"^guid: ([a-f0-9]{32})\r?$", staged(path), re.MULTILINE)
        require(match, f"Invalid GUID: {path}")
        guid = match[1]
        require(guid not in guids, f"Duplicate GUID: {guids.get(guid)} and {path}")
        guids[guid] = path
    for path in sorted(asset_files | required):
        require(tracked[path] in {"100644", "100755"}, f"Expected a regular file: {path}")

    build_settings = staged("ProjectSettings/EditorBuildSettings.asset")
    enabled_scenes = re.findall(r"^  - enabled: 1\r?\n    path: ([^\r\n]+)\r?\n    guid: ([a-f0-9]{32})\r?$",
                                build_settings, re.MULTILINE)
    require(any(scene == MAIN_SCENE for scene, _ in enabled_scenes),
            f"Enable {MAIN_SCENE} in the build")
    for scene, guid in enabled_scenes:
        require(scene in asset_files and guids.get(guid) == f"{scene}.meta",
                f"Build scene GUID doesn't match: {scene}")

    manifest, lock = (json.loads(staged(path)).get("dependencies") for path in
                      ("Packages/manifest.json", "Packages/packages-lock.json"))
    require(isinstance(manifest, dict) and isinstance(lock, dict), "Invalid package dependencies")
    for package, version in sorted(manifest.items()):
        require(lock.get(package, {}).get("version") == version,
                f"Resolve and commit the package lock for {package}")
    print(f"Unity project integrity passed for {len(tracked)} tracked files.")


if __name__ == "__main__":
    main()
