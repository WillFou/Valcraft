"""Run from the root with Python 3 and the .NET 8 SDK. No personal saves are read."""
from pathlib import Path
import sys, subprocess, re
root=Path(__file__).resolve().parent
src=root/'Assets/Valcraft'
def check(cond,label):
    if not cond: raise RuntimeError(label)
for path in src.glob('*.cs'):
    check(Path(str(path)+'.meta').exists(),str(path)+' missing meta')
check('bundleVersion: 0.37' in (root/'ProjectSettings/ProjectSettings.asset').read_text(),'version')
check('6000.6.3f1' in (root/'ProjectSettings/ProjectVersion.txt').read_text(),'editor')
check('mouseScrollDelta' not in (src/'Game.Hud.cs').read_text(),'wheel')
check(all((root/f).is_file() for f in ['Assets/Valcraft.unity','TEST-037.cmd','BUILD-AND-TEST-037.cmd','LAN-037.cmd']),'files')
for name in ['run','test_hotbar','test_creative','test_creative_lan','test_world37']:
    subprocess.run([sys.executable,str(root/'Tests'/(name+'.py'))],cwd=root,check=True)
subprocess.run(['dotnet','run','--project','Tests/Relief','--configuration','Release'],cwd=root,check=True)
print('PASS VALCRAFT 0.37 - headless tests')
