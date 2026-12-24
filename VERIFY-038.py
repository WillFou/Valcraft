"""Run from the root with Python 3 and the .NET 8 SDK. No personal saves are read."""
from pathlib import Path
import sys, subprocess, re
root=Path(__file__).resolve().parent
src=root/'Assets/Valcraft'
def check(cond,label):
    if not cond: raise RuntimeError(label)
for path in src.glob('*.cs'):
    check(Path(str(path)+'.meta').exists(),str(path)+' missing meta')
check('bundleVersion: 0.38' in (root/'ProjectSettings/ProjectSettings.asset').read_text(),'version')
check('6000.6.3f1' in (root/'ProjectSettings/ProjectVersion.txt').read_text(),'editor')
check('mouseScrollDelta' not in (src/'Game.Hud.cs').read_text(),'wheel')
check(all((root/f).is_file() for f in ['Assets/Valcraft.unity','TEST-038.cmd','BUILD-AND-TEST-038.cmd','LAN-038.cmd']),'files')
for name in ['run','test_hotbar','test_creative','test_creative_lan','test_world37']:
    subprocess.run([sys.executable,str(root/'Tests'/(name+'.py'))],cwd=root,check=True)
subprocess.run(['dotnet','run','--project','Tests/Relief','--configuration','Release'],cwd=root,check=True)
subprocess.run(['dotnet','run','--project','Tests/Horizon','--configuration','Release'],cwd=root,check=True)
res=root/'Assets/Resources'
for name in ['Horizon','Valley','Lake']:
    f=res/(name+'.shader')
    check('ValcraftViewFog(range)' in f.read_text() and Path(str(f)+'.meta').exists(),name+' shared haze')
terrain=(res/'Valley.shader').read_text()
mask=terrain[:terrain.index('albedo.rgb=FrostSurface')].split('if (')[-1]
check(set(map(int,re.findall(r'tile==(\d+)',mask)))=={8,11,61},'Frost on ice and snow only')
check('GenerationVersion=37,' in (src/'Valley.Generation.cs').read_text(),'world generation id')
check('Mondes-037' in (src/'Game.Worlds.cs').read_text() and 'coop-037-' in (src/'Game.Coop.cs').read_text(),'save folders')
print('PASS VALCRAFT 0.38 - headless tests')
