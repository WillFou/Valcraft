"""Offline source checks and independent synthetic geometry/progress oracle; not Unity execution."""
from pathlib import Path
from collections import Counter
from math import floor, sqrt
import hashlib
import json
import random
import re
import sys
import zipfile

ROOT = Path(__file__).resolve().parent
SRC = ROOT / 'Assets/Valcraft'


def require(ok, label):
    if not ok:
        raise AssertionError(label)
    print('PASS:', label)


def compare_base(path):
    with zipfile.ZipFile(path) as z:
        base = {n.split('/', 1)[1]: z.read(n) for n in z.namelist() if '/' in n and not n.endswith('/')}
    now = {p.relative_to(ROOT).as_posix(): p.read_bytes() for p in ROOT.rglob('*') if p.is_file()}
    require(not (base.keys()-now.keys()), 'All G2 files retained')
    allowed = {'Assets/Valcraft/'+n for n in ('Explorer.cs', 'Game.Check.cs', 'Game.CheckBiomes.cs',
        'Game.Inventory.cs', 'Game.Map.cs', 'Game.UI.cs', 'Game.Worlds.cs', 'Game.cs', 'Valley.cs')} | {'README.md'}
    changed = {n for n in base.keys() & now.keys() if base[n] != now[n]}
    require(changed == allowed, 'Exactly 10 existing files changed; graphics, weather, recipes, dragon/farm systems, build and packages unchanged')
    for n, addition in [('Explorer.cs', b'        public ExpeditionSite[] expeditions;\n'),
                        ('Valley.cs', b'        public int expedition; // 0 for ordinary or historical chests; 1..6 for expedition loot.\n')]:
        name = 'Assets/Valcraft/'+n
        require(now[name].replace(addition, b'', 1) == base[name], n+' only additive save field')
    name = 'Assets/Valcraft/Game.Check.cs'
    dispatch = b'            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftExpeditionsCheck")>=0)\n            {\n                yield return CheckExpeditionGame();\n                yield break;\n            }\n'
    require(now[name].replace(dispatch,b'',1)==base[name], 'Historical primary test source preserved except new dispatch')
    name = 'Assets/Valcraft/Game.CheckBiomes.cs'
    text=now[name].decode('utf-8')
    text=text.replace('System.Array.FindAll(valley.Chests,c=>c.expedition==0).Length==5 &&\n                Expeditions.Length>0 && valley.Chests.Length==5+Expeditions.Length &&','valley.Chests.Length==5 &&')
    text=text.replace('System.Array.FindAll(valley.Chests,c=>c.expedition==0).Length==8 &&\n                Expeditions.Length>0 && valley.Chests.Length==8+Expeditions.Length && Seals==0 &&','valley.Chests.Length==8 &&')
    require(text.encode('utf-8')==base[name], 'Historical seeded-world assertions preserved for original chests; independent new counts added')
    print('G2 SHA-256:',hashlib.sha256(Path(path).read_bytes()).hexdigest())


def source_checks():
    guids=[]
    for p in (ROOT/'Assets').rglob('*'):
        if p.suffix=='.meta':
            guid=re.search(r'^guid: ([0-9a-f]{32})\s*$',p.read_text(encoding='utf-8-sig'),re.M)
            assert guid,p
            guids.append(guid.group(1))
        elif p.is_file():
            assert Path(str(p)+'.meta').is_file(),p
    require(len(guids)==len(set(guids)), f'{len(guids)} unique Unity asset GUIDs and complete metadata')
    for p in (ROOT/'Packages').glob('*.json'):
        json.loads(p.read_text(encoding='utf-8-sig'))
    require(True,'Package JSON parses')
    paths=list(SRC.glob('*.cs'))
    for p in paths:
        clean=re.sub(r'//[^\n]*|/\*[\s\S]*?\*/|@?"(?:\\.|""|[^"\\])*"|\'(?:\\.|[^\'\\])*\'','',p.read_text(encoding='utf-8-sig'))
        stack=[]; pairs={')':'(',']':'[','}':'{'}
        for c in clean:
            if c in '([{': stack.append(c)
            elif c in ')]}': assert stack and stack.pop()==pairs[c],p
        assert not stack,p
    require(True,f'Balanced delimiters across {len(paths)} C# runtime files (lexical only)')
    game=(SRC/'Game.cs').read_text(); ui=(SRC/'Game.UI.cs').read_text(); world=(SRC/'Valley.Expeditions.cs').read_text()
    create=(SRC/'Game.Worlds.cs').read_text(); inv=(SRC/'Game.Inventory.cs').read_text(); journal=(SRC/'Game.Expeditions.cs').read_text()
    require(create.index('land.AddCaches();')<create.index('state.expeditions=land.AddExpeditions();')<create.index('file.Write(state,land)'), 'Only new world path generates sites, after original caches and before first save')
    production=[p for p in paths if not p.name.startswith('Game.Check')]
    require(sum(p.read_text().count('.AddExpeditions()') for p in production)==1,'Single production generation call; no retrofit on load')
    require('ExpeditionSite.Normalize(player.State.expeditions)' in game and 'ClaimExpedition(chest);' in inv and 'DiscoverExpeditions();' in game,'Load, discovery and chest opening hooks present')
    require(all(t in world for t in ('(uint)kind<Kinds','chest.expedition=kind+1','opened.expedition!=kind+1','opened.position!=chest','collected=discovered=true','<=24*24','-v-4)/6f','-z-4)/6f','occupied.Contains','corner?5','z==-4 && Abs(x)<=1','PutAt(0,1,0,Block.Chest)')),'Oracle parameters and safety hooks match source')
    require('KeyCode.L' in game and 'DrawExpeditions();' in ui and 'MenuAction.ExpeditionGuide: GuideExpedition(button.index)' in ui and 'site.chest.z-16' in journal, 'Journal keyboard, UI dispatch and approximate marker wired')
    require('Expeditions[1]' in (SRC/'Game.CheckExpeditions.cs').read_text() and '-valcraftExpeditionsCheck' in (ROOT/'TEST-EXPEDITIONS.ps1').read_text(),'Dedicated Unity test and launcher present')


def shape(kind, end):
    """Independent sparse voxel model of the authored structure on a leveled foundation."""
    solid={}
    put=lambda x,y,z,t='wall':solid.__setitem__((x,y,z),t)
    for x in range(-4,5):
        for z in range(-4,5): put(x,0,z,'floor')
    for z in range(-5,-11,-1):
        for x in (-1,0,1): put(x,round(end*(-z-4)/6),z,'floor')
    for x in range(-4,5):
        for z in range(-4,5):
            if max(abs(x),abs(z))!=4 or z==-4 and abs(x)<=1: continue
            corner=abs(x)==4 and abs(z)==4
            height=[5 if corner else 2,4,4 if corner else 2,4,4 if corner else 1,2 if z==4 else 1][kind]
            for y in range(1,height+1): put(x,y,z)
            if corner: put(x,height+1,z,'lamp')
    if kind in (1,3):
        for x in range(-4,5):
            for z in range(-4,5): put(x,5,z,'roof')
        for x in range(-3,4):
            for z in range(-3,4):
                if kind==1 or abs(x)==3 or abs(z)==3: put(x,6,z,'accent')
        put(0,4,-4,'accent')
    if kind in (0,4):
        for x in range(-2,3): put(x,5,3,'accent')
        for y in range(1,5):
            put(-2,y,3);put(2,y,3)
    if kind==2:
        for x in range(-2,3): put(x,1,3,'accent')
        put(-2,2,3,'lamp');put(2,2,3,'lamp')
    if kind==5:
        for y in range(1,8): put(0,y,3,'mast')
        for x in range(1,4):
            for y in range(4,8-x//2): put(x,y,3,'sail')
    put(-2,1,-1,'lamp');put(2,1,-1,'lamp');put(0,1,0,'chest')
    return solid


def check_geometry():
    cases=0
    for kind in range(6):
        for end in range(-4,5):
            solid=shape(kind,end)
            last=end
            for z in range(-10,0):
                level=0 if z>=-4 else round(end*(-z-4)/6)
                assert abs(level-last)<=1
                assert solid[0,level,z]=='floor'
                for y in (level+1,level+2): assert (0,y,z) not in solid
                last=level
            # Independent line-of-sight ray from player's eyes to chest center; first solid must be chest.
            origin=(.5,2.62,-1.5); target=(.5,1.5,.5)
            encountered=None
            for i in range(1001):
                t=i/1000; p=tuple(floor(a+(b-a)*t) for a,b in zip(origin,target))
                if p in solid:
                    encountered=solid[p];break
            assert encountered=='chest'
            assert sum(v=='chest' for v in solid.values())==1
            assert all(-4<=x<=4 and -10<=z<=4 and -4<=y<=7 for x,y,z in solid)
            cases+=1
    require(True,f'{cases} synthetic structure/ramp combinations: floor, headroom, slope, bounds, chest sightline (independent model)')


def check_progress():
    rng=random.Random(137)
    cases=0
    for k in range(6):
        discovered=collected=False; count=0
        for i in range(1000):
            distance=rng.choice([0,24,24.01,30,100])
            tag=rng.choice([0,k+1,99]); same=rng.choice([False,True]); before=collected
            if distance<=24: discovered=True
            if not collected and same and tag==k+1:
                discovered=collected=True;count+=1
            assert count<=1 and (not collected or discovered) and (not before or collected)
            # Persist optional state as independent JSON model; ordinary old records have no field.
            saved=json.loads(json.dumps({'kind':k,'discovered':discovered,'collected':collected}))
            discovered,collected=saved['discovered'],saved['collected'];cases+=1
        assert collected and count==1
    require(True,f'{cases} synthetic discovery/reward transitions: idempotence and saved flags (independent model)')


if __name__=='__main__':
    if len(sys.argv)>1: compare_base(sys.argv[1])
    source_checks()
    check_geometry()
    check_progress()
    print('LIMITATION: no C# compilation, Unity terrain, real player collision, graphics or performance executed; independent synthetic oracles and source checks only.')
