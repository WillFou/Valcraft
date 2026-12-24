"""Static package checks and independent integer geometry model. Does not execute C# or Perlin."""
import json,re,random,sys,zipfile
from pathlib import Path
ROOT=Path(__file__).resolve().parent
SRC=ROOT/'Assets'/'Valcraft'
def read(name): return (SRC/name).read_text(encoding='utf-8')
def require(test, label):
    if not test: raise AssertionError(label)
    print('PASS:',label)

require('6000.6.3f1' in (ROOT/'ProjectSettings/ProjectVersion.txt').read_text(),'Unity version unchanged')
require(json.loads((ROOT/'Packages/manifest.json').read_text())['dependencies']['com.unity.render-pipelines.universal']=='17.6.0','URP unchanged')
require('bundleVersion: 0.22' in (ROOT/'ProjectSettings/ProjectSettings.asset').read_text(),'build version')
sources=list((ROOT/'Assets').rglob('*.cs'))
require(all(p.with_suffix(p.suffix+'.meta').exists() for p in sources),f'{len(sources)} C# scripts with meta')
guids=[]
for p in (ROOT/'Assets').rglob('*.meta'):
    m=re.search(r'^guid:\s*([0-9a-f]{32})\s*$',p.read_text(encoding='utf-8-sig'),re.M)
    if m: guids.append(m[1])
require(len(set(guids))==len(guids),f'{len(guids)} unique asset GUIDs')
# Ignore comments, character literals and simple strings; this is not a syntax parser.
pattern=re.compile(r'//[^\n]*|/\*[\s\S]*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\'')
modified=[]
if len(sys.argv)>1:
    with zipfile.ZipFile(sys.argv[1]) as z:
        old={n.split('/',1)[1]:z.read(n) for n in z.namelist() if '/' in n and not n.endswith('/')}
    new={p.relative_to(ROOT).as_posix():p.read_bytes() for p in ROOT.rglob('*') if p.is_file()}
    require(not old.keys()-new.keys(),'no original file removed')
    changed=[k for k in old.keys()&new.keys() if old[k]!=new[k]]
    modified=[ROOT/k for k in changed if k.endswith('.cs')]+[ROOT/k for k in new.keys()-old.keys() if k.endswith('.cs')]
    require(all(old[k]==new[k] for k in old if k.endswith(('.shader','.hlsl'))),'original shaders unchanged')
    print(f'INFO: {len(changed)} original files changed, {len(new.keys()-old.keys())} added')
else:
    modified=[p for p in sources if p.name.startswith('Valley') or 'Worldgen' in p.name]
for p in modified:
    stack=[]
    for c in pattern.sub('',p.read_text(encoding='utf-8-sig')):
        if c in '([{': stack.append(c)
        elif c in ')]}':
            assert stack and stack.pop()=='([{ '[ ')]}'.index(c)],f'{p.name}: {c}'
    assert not stack,p.name
print(f'PASS: lexical delimiter balance in {len(modified)} scripts (not compilation)')
v=read('Valley.cs');w=read('Valley.World.cs');g=read('Valley.Generation.cs')
require('Core * Core * Height' not in v and 'Central(' not in w and 'world.GenerateColumn' in w,'single sector generator')
require('Page(x,z).blocks' in v and 'page.Generate(this,x&~15,z&~15,changes)' in w,'absolute chunk generation and cache')
require('if (changes!=null)' in w and 'UpdateTop(x,z);' in w,'edits applied after procedural base')
require('Mondes-022' in read('Game.Worlds.cs') and 'progress.version!=Valley.GenerationVersion' in read('LocalSave.cs'),'isolated save version')
require('Protocol=22001, WorldSeed=22021' in read('LanTransport.cs') and 'LanTransport.WorldSeed' in read('Game.cs'),'network wire version and deterministic seed')
require('int.TryParse(seedDraft,out seed)' in read('Game.Worlds.cs'),'custom seed field')
require('BakeWater(key)' in read('ChunkMesh.cs') and 'world.Wet(x,z)' in read('ChunkMesh.cs') and 'world.LowestAir' in read('ChunkMesh.cs'),'water and cave mesh paths')
require('valley.NestSite' in read('Game.Dragon.cs') and 'valley.Shrines[index]' in read('Game.Kingdom.cs') and 'valley.MineEntrance' in read('Game.Kingdom.cs'),'procedural dragon and mine integration')
require('journalLeft' in read('Game.CheckQuests.cs'),'previous CS0136 fix retained')
require('-valcraftWorldgenCheck' in read('Game.Check.cs') and 'VALCRAFT WORLDGEN CHECK PASSED' in (ROOT/'TEST-WORLDGEN.ps1').read_text(),'Unity test dispatch and script marker')
# Independent integer model, not verification of the engine, C# or floating noise.
def encode(x,y,z): return ((x+928)*2048+z+928)*160+y
def decode(n): return n//160//2048-928,n%160,n//160%2048-928
r=random.Random(22)
for _ in range(50000):
    x,z=r.randrange(-928,1120),r.randrange(-928,1120)
    y=r.randrange(1,160)
    assert decode(encode(x,y,z))==(x,y,z)
    assert 0<=encode(x,y,z)<2**31
    for size in (96,112):
        tx=x//size
        assert tx*size<=x<(tx+1)*size
        lo,hi=(24,72) if size==96 else (24,88)
        radius=4 if size==96 else 10
        assert lo-radius>=0 and hi+radius<size
require(encode(1119,159,1119)==671088639,'50000 model coordinate roundtrips and tile margin checks')
def hash2(x,z):
    h=(x*374761393+z*668265263)&0xffffffff
    h=((h^(h>>13))*1274126177)&0xffffffff
    return (h^(h>>16))&0x7fffffff
def detail(seed,x,z,salt): return hash2(x^hash2(seed,salt),z^hash2(salt,seed))
starts=set()
for seed in range(1,10001):
    x=96+detail(seed,0,0,1)%73-36; z=48+detail(seed,0,0,2)%73-36
    assert 60<=x<=132 and 12<=z<=84
    starts.add((x,z))
require(len(starts)>3000,f'independent seed model: {len(starts)} different starts among 10000 seeds')
print('NOT RUN: Unity compilation, C# tests, Perlin terrain, shaders, rendering, Windows scripts, performance or LAN transport.')
