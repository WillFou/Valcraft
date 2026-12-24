"""Independent geometry reference and source/package checks; not a Unity or C# test."""
from pathlib import Path
from collections import Counter, deque
import random
import sys
import zipfile

ROOT=Path(__file__).resolve().parent
SRC=ROOT/'Assets'/'Valcraft'

def geometry(kind, seed):
    p={}
    def add(x,y,z,b): p[x,y,z]=b
    if kind==0:
        for y in range(1,5+seed%2): add(0,y,0,'Cactus')
        for y in (2,3):
            for x in (-1,1): add(x,y,0,'Cactus')
        add(-1,4,0,'Cactus'); add(2,1,1,'Sandstone'); add(-2,1,-1,'Sandstone')
    if kind==1:
        for y in range(1,6): add(0,y,0,'Sunstone' if y==5 else 'Shale')
        for x in (-1,1):
            for y in range(1,4): add(x,y,0,'Sunstone' if y==3 else 'Shale')
            add(0,1,x,'Shale'); add(0,2,x,'Shale')
    if kind==2:
        for y in range(1,7): add(0,y,0,'Polar' if y>=4 else 'Ice')
        for x in (-1,1):
            for y in range(1,4): add(x,y,0,'Ice')
            add(x,4,0,'Polar'); add(0,1,x,'Snow'); add(0,2,x,'Polar')
    if kind==3:
        for y in range(1,7): add(0,y,0,'Wool')
        for x in range(-2,3):
            for z in range(-2,3):
                d=x*x+z*z
                if d<=5: add(x,6,z,'GlowCap')
                if d<=2: add(x,7,z,'GlowCap')
    if kind==4:
        for y in range(1,4): add(0,y,0,'CoralStone')
        for x in (-1,1):
            add(x,1,0,'CoralStone'); add(x,2,0,'CoralStone'); add(0,1,x,'CoralStone')
    return p

for kind in range(5):
    for seed in range(2):
        shape=geometry(kind,seed)
        assert shape and all(abs(x)<=3 and 1<=y<=7 and abs(z)<=3 for x,y,z in shape)
        linked={p for p in shape if p[1]==1}; q=deque(linked)
        while q:
            x,y,z=q.popleft()
            for d in ((1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)):
                n=(x+d[0],y+d[1],z+d[2])
                if n in shape and n not in linked: linked.add(n);q.append(n)
        assert linked==set(shape),(kind,seed,set(shape)-linked)
print('PASS independent model: 10 bounded, ground-connected geometry variants')

# Simulate all-or-nothing addition to a synthetic set of original occupied cells.
# This oracle does not execute NatureFits, Unity or terrain Perlin noise.
r=random.Random(18017); refusals=accepts=0
for _ in range(1000):
    shape=geometry(r.randrange(5),r.randrange(2))
    occupied={(x,y,z):'Original' for x,y,z in shape if r.random()<.05}
    before=dict(occupied)
    if set(shape)&set(occupied):
        refusals+=1
        assert occupied==before
    else:
        accepts+=1
        occupied.update(shape)
        assert all(occupied[k]==v for k,v in before.items())
        assert len(occupied)==len(before)+len(shape)
assert accepts>0 and refusals>0
print(f'PASS independent model: 1000 synthetic footprint cases ({accepts} accepted, {refusals} refused)')

world=(SRC/'Game.Worlds.cs').read_text(encoding='utf-8')
life=(SRC/'Game.Life.cs').read_text(encoding='utf-8')
land=(SRC/'Valley.Nature.cs').read_text(encoding='utf-8')
fauna=(SRC/'Game.Nature.cs').read_text(encoding='utf-8')
check=(SRC/'Game.Check.cs').read_text(encoding='utf-8')
assert world.count('land.AddNatureHabitats()')==1
assert world.index('land.AddExpeditions()')<world.index('land.AddNatureHabitats()')<world.index('file.Write(state,land)')
assert 'if (Seed==0) return' in land and 'HabitatLimit=3' in land and 'HabitatAttemptLimit=96' in land
assert 'if (!NatureFits(region,origin,cells)) continue;' in land and '!Natural(p) || Get(p)!=Block.Air' in land
assert 'NatureWildlifeLimit=4' in fauna and 'attempt<8' in fauna and 'nextNatureSurvey=now+.65f' in fauna
assert 'natureAnimationTime<1f/30f' in fauna and 'ShadowCastingMode.Off' in fauna
assert 'if (!testing) StepNatureWildlife' in life and 'ResetNatureWildlife();' in life
assert 'KeyCode.F8' in (SRC/'Game.Graphics.cs').read_text(encoding='utf-8')
assert '-valcraftNatureCheck' in check and 'VALCRAFT NATURE CHECK PASSED' in (ROOT/'TEST-NATURE.ps1').read_text(encoding='utf-8')
assert 'journalLeft' in (SRC/'Game.CheckQuests.cs').read_text(encoding='utf-8')
print('PASS static wiring: creation, preflight, limits, lifecycle, F8, Unity check and CS0136 fix')

# The 0.17.1 ZIP can optionally be supplied for an exact byte comparison.
if len(sys.argv)>1:
    with zipfile.ZipFile(sys.argv[1]) as z:
        previous={n.split('/',1)[1]:z.read(n) for n in z.namelist() if '/' in n and not n.endswith('/')}
    current={p.relative_to(ROOT).as_posix():p.read_bytes() for p in ROOT.rglob('*') if p.is_file()}
    changed={k for k in previous.keys()&current.keys() if previous[k]!=current[k]}
    expected={'README.md'}|{'Assets/Valcraft/'+n for n in ['Game.Check.cs','Game.Graphics.cs','Game.Life.cs','Game.Regions.cs','Game.UI.cs','Game.Worlds.cs']}
    assert changed==expected,(changed,expected)
    assert not (previous.keys()-current.keys())
    print(f'PASS comparison: {len(changed)} existing files modified; {len(previous)-len(changed)} unchanged; no file deleted')
    print('PASS unchanged: original terrain generation, shaders, data formats, quests, dragon, recipes, and previous check scripts')
print('NOT RUN: Unity compilation, C# runtime checks, actual terrain generation and visual/performance measurements')
