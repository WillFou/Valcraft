"""Static checks. No Unity or C# execution. Optional argument: original 0.22 ZIP."""
import json,re,sys,zipfile
from pathlib import Path
root=Path(__file__).resolve().parent
assets=root/'Assets'
src=assets/'Valcraft'
def read(p): return p.read_text(encoding="utf-8-sig")
def cs(n): return read(src/(n+'.cs'))
def check(test,label):
    if not test: raise AssertionError(label)
    print("PASS static:",label)
def contains(f,*args): return all(x in cs(f) for x in args)
def field(t,k):
    return re.search(r'\b'+k+r'\s*=\s*\{(.*?)\};',cs(t),re.S)[1]
def metadata(p): return p.with_name(p.name+'.meta')
scripts=list(assets.rglob("*.cs"))
all_cs="\n".join(map(read,scripts))
check('6000.6.3f1' in read(root/'ProjectSettings/ProjectVersion.txt') and
    'bundleVersion: 0.26' in read(root/'ProjectSettings/ProjectSettings.asset'),'Editor 6000.6.3f1 and bundle 0.26')
check(json.loads(read(root/'Packages/manifest.json'))['dependencies']['com.unity.render-pipelines.universal']=='17.6.0' and
      'ValcraftUrpSetup.Configure();' in read(assets/'Editor/ValcraftBuild.cs'),'URP 17.6.0 and prebuild configuration')
check(all(metadata(p).exists() for p in scripts),f'{len(scripts)} C# scripts with metadata')
metas=list(assets.rglob('*.meta'))
ids=[re.search(r'^guid: ([0-9a-f]{32})\s*$',read(p),re.M)[1] for p in metas]
check(len(set(ids))==len(ids),f'{len(ids)} unique asset identifiers')
check(read(metadata(src/'Game.cs')).split('guid: ')[1].splitlines()[0] in read(assets/'Valcraft.unity'),'Game component linked to scene')
pattern=re.compile(r'//[^\n]*|/\*[\s\S]*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\'')
files=scripts+list(assets.rglob('*.shader'))+list(assets.rglob('*.hlsl'))
for p in files:
    stack=[]
    for c in pattern.sub('',read(p)):
        if c in '([{': stack.append(c)
        elif c in ')]}':
            if not stack or stack.pop()!='([{'[')]}'.index(c)]: raise AssertionError(p)
    if stack: raise AssertionError(p)
check(True,f'lexical delimiters in {len(files)} C# and shader files')
for name in ['Block','ScreenMode','MenuAction','Tool']:
    members=set(re.findall(r'\w+',re.search(r'enum '+name+r'[^{]*\{([^}]+)\}',all_cs)[1]))
    refs=set(re.findall(r'\b'+name+r'\.(\w+)',pattern.sub('',all_cs)))
    check(not refs-members,f'{name} member names resolved; unknown {sorted(refs-members)}')
check(contains('Game.CheckQuests','journalLeft') and 'natural' not in re.findall(r'\b\w+\b',pattern.sub('',cs('ChunkMesh'))) and
    'BakeLight(mesh,cx,cz);' in cs('ChunkMesh'),'scope regression and lighting call')
check(contains('Valley.Generation','GenerationVersion=26','StampRoute(x,z,h,blocks,start);','RouteHeight(x,z,land)') and
    contains('Valley','PlanRoute();','if (IsLocked(p)) return false;') and 'world.GenerateColumn(' in cs('Valley.World'),'route generation and world edit guards')
check(contains('Explorer','State.route.Restore(valley)','world.IsLocked(p)') and contains('Game.Tools','valley.IsLocked(cell)') and
    contains('Game.Kingdom','valley.IsLocked(p)') and contains('Game.Inventory','CheckVault(chest)','DiscoverRelic(chest)'),'progress restoration, edit guards and chest wiring')
check('Mondes-026' in cs('Game.Worlds') and 'progress.version!=Valley.GenerationVersion' in cs('LocalSave'),'save version and isolated folder')
check(contains('LanTransport','Protocol=26001, WorldSeed=26021','hello.x!=Protocol','accept.x!=Protocol') and
      contains('Game.Lan','!valley.IsLocked(cell)','if (valley.IsLocked(cell)) return false;') and
      contains('Game','LanTransport.WorldSeed','if (lanOptions!=null) return;'),'LAN seed, protocol, locks and save guard')
check('Species=14' in cs('Game.Dragon') and
    all(len(re.findall(r'"[^"]+"',field('Game.Kingdom',a)))==14 for a in ('Races','Powers','Effects','DefaultNames')) and
    field('Game.Kingdom','Scales').count('{')==14 and field('DragonBond','Favorites').count('Block.')==14 and
    field('DragonBond','Temperaments').count('DragonTemperament.')==14,'14 dragon profile entries in each table')
check(contains('Game.Refuge','resident==13','!Nearby(Breed(11))','!Nearby(Breed(12))','Trail.Total<3') and
      contains('Game.WildPowers','DragonBond.Level(Drake.bond)','ChangePlumage()'),'crossing, power levels and customization wiring')
check(contains('Game','KeyCode.F2','KeyCode.Tab','AnimateRoute();') and all('case MenuAction.'+a+':' in cs('Game.UI')
    for a in ('Atlas','Waypoint','RouteTrip','RouteDeal','TrailHelp','Plumage')),'input and menu dispatch')
check('i.world.x<78' not in read(assets/'Resources/Valley.shader')+read(assets/'Resources/Lake.shader') and
      'world.Vistas' in cs('ChunkMesh') and 'float3 fall=' in read(assets/'Resources/Lake.shader'),'waterfall mesh and shader, obsolete mine mask removed')
for suite in ['WORLDGEN','TRAIL','LAN']:
    flag='valcraft'+suite.title()+'Check'
    check('-'+flag in cs('Game.Check') and 'VALCRAFT '+suite+' CHECK PASSED' in all_cs and
          flag+' '+suite in read(root/'TEST-026.cmd'),suite+' test marker and command')
check('VALCRAFT WINDOWS BUILD 026 PASSED' in read(assets/'Editor/ValcraftBuild.cs') and
      'VALCRAFT WINDOWS BUILD 026 PASSED' in read(root/'BUILD-AND-TEST-026.cmd'),'Windows build marker and launcher')
if len(sys.argv)>1:
    with zipfile.ZipFile(sys.argv[1]) as z:
        old={n.split('/',1)[1]:z.read(n) for n in z.namelist() if '/' in n and not n.endswith('/')}
    new={p.relative_to(root).as_posix():p.read_bytes() for p in root.rglob('*') if p.is_file()}
    check(not old.keys()-new.keys(),'all original 0.22 paths retained')
    check(all(old[k]==new[k] for k in old if k.endswith('.meta') or k.startswith('Packages/')),'existing metadata and packages preserved')
    print("Inventory:",sum(old[k]!=new[k] for k in old),"original files changed,",len(new.keys()-old.keys()),"files added")
print('NOT RUN by this script: C# build, Unity, Windows, shader compilation, play tests, LAN and performance.')
