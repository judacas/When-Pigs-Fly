"""Ensure public Unity overlay consists strictly of intended game scripts."""
from pathlib import Path
import re, subprocess
root=Path(__file__).resolve().parents[1]
p=root/'v3/gameplay.patch'
if not p.exists():
    assert set(f.name for f in p.parent.iterdir())=={'README.md'}
    print('V3 branch scaffolding is valid; no patch in this commit')
    raise SystemExit()
s=p.read_bytes()
assert 0<len(s)<200_000 and b'GIT binary patch' not in s
names=re.findall(rb'^diff --git a/([^\n]+) b/([^\n]+)$',s,re.M)
assert names and len(names)==s.count(b'\ndiff --git ')+int(s.startswith(b'diff --git '))
for a,b in names:
    assert a==b and re.fullmatch(rb'Assets/Scripts/Assembly-CSharp/[A-Za-z0-9_]+\.cs',a), a
assert b'new file mode' not in s and b'deleted file mode' not in s
subprocess.run(['git','apply','--numstat',str(p)],check=True,cwd=root)
print('Validated patch syntax and existing Unity gameplay script scope.')
