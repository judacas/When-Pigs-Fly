"""Fast, license-free Unity repository integrity check."""
from pathlib import Path
import json, re, subprocess
root=Path(__file__).resolve().parents[2]
def git(*args):
    return subprocess.check_output(['git',*args],cwd=root)
paths={x for x in git('ls-files','-z').decode().split('\x00') if x}
for f in ('Assets/Scenes/FinalScene.unity','Assets/Scenes/FinalScene.unity.meta','Packages/manifest.json','Packages/packages-lock.json','ProjectSettings/ProjectVersion.txt'):
    assert f in paths, f'missing tracked {f}'
for f in paths:
    assert not f.split('/')[0] in {'Library','Temp','Logs','UserSettings','Builds'}, f'generated file tracked: {f}'
    if f.startswith('Assets/') and f.endswith(('.cs','.unity','.fbx','.blend','.prefab','.mat')):
        assert f+'.meta' in paths, f'missing Unity meta for {f}'
for f in ('Packages/manifest.json','Packages/packages-lock.json'):
    assert isinstance(json.loads((root/f).read_text()).get('dependencies'),dict),f'invalid {f}'
for scene in root.glob('Assets/Scenes/*.unity.meta'):
    assert re.search(r'^guid: [0-9a-f]{32}$',scene.read_text(),re.M),f'invalid GUID: {scene}'
print(f'Unity repo integrity passed for {len(paths)} tracked files.')
