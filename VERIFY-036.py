"""Static checks. No Unity or C# execution. Optional argument: baseline ZIP."""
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
    '  bundleVersion: 0.36.3' in read(root/'ProjectSettings/ProjectSettings.asset').splitlines(),'Editor 6000.6.3f1 and bundle 0.36.3')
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
for name in ['Block','ScreenMode','MenuAction','Tool','Mechanism','LanOp','Order']:
    members=set(re.findall(r'\w+',re.search(r'enum '+name+r'[^{]*\{([^}]+)\}',all_cs)[1]))
    refs=set(re.findall(r'\b'+name+r'\.(\w+)',pattern.sub('',all_cs)))
    check(not refs-members,f'{name} member names resolved; unknown {sorted(refs-members)}')
check(contains('Game.CheckQuests','journalLeft') and 'natural' not in re.findall(r'\b\w+\b',pattern.sub('',cs('ChunkMesh'))) and
    'BakeLight(mesh,cx,cz);' in cs('ChunkMesh'),'scope regression and lighting call')
check(contains('Valley.Generation','GenerationVersion=36','StampRoute(x,z,h,blocks,start);','RouteHeight(x,z,land)') and
    contains('Valley','PlanRoute();','if (IsLocked(p)) return false;') and 'world.GenerateColumn(' in cs('Valley.World'),'route generation and world edit guards')
check(contains('Explorer','State.route.Restore(valley)','world.IsLocked(p)') and contains('Game.Tools','valley.IsLocked(cell)') and
    contains('Game.Kingdom','valley.IsLocked(p)') and contains('Game.Inventory','CheckVault(chest)','DiscoverRelic(chest)'),'progress restoration, edit guards and chest wiring')
check('Mondes-036' in cs('Game.Worlds') and 'progress.version!=Valley.GenerationVersion' in cs('LocalSave'),'save version and isolated folder')
check(contains('LanTransport','Protocol=36001, WorldSeed=32021','CreativeProtocol=36003','hello.x!=SessionProtocol','accept.x!=SessionProtocol') and
      contains('Game.Lan','!LanCell(p) || valley.IsLocked(p)','if (valley.IsLocked(cell)) return false;') and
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
for suite in ['WORLDGEN','TRAIL','LAN','TIDES','COOP']:
    flag='valcraft'+suite.title()+'Check'
    check('-'+flag in cs('Game.Check') and 'VALCRAFT '+suite+' CHECK PASSED' in all_cs and
          flag+' '+suite in read(root/'TEST-036.cmd'),suite+' test marker and command')
check('VALCRAFT WINDOWS BUILD 036 PASSED' in read(assets/'Editor/ValcraftBuild.cs') and
      'VALCRAFT WINDOWS BUILD 036 PASSED' in read(root/'BUILD-AND-TEST-036.cmd'),'Windows build marker and launcher')
check(contains('Valley','PlanOcean();') and contains('Valley.Generation','OceanHeight(','StampOcean(','WreckAt(chest.position)') and
      contains('Game.Inventory','DiscoverWreck(chest);'),'ocean generation and loot wiring')
check(contains('Game','DockKeys()','OceanTick(dt);','MachineTick(dt);','RideTick(dt);','PlaceDeviceInput();') and
      contains('Game.UI','DrawDockHud();','DrawDock();','SelectDevice(button.index);','GoToSea(button.index);'),'dock and machine inputs')
check(contains('Explorer','State.machines.Attach(world);','world.Devices.Blocks(cell)','State.sea.Normalize();') and
      contains('Valley.Route','Devices.Guards(p)') and contains('MachineGrid','pending.Dequeue()','next.powered','owner.Workshop.TakeForPlacement'),
      'device reservations, collision, supply and signal path')
check(contains('Game.Coop','if (!coopStarted || !Coop || !lanOptions.host || testing) return;','save.Write(player.State,valley)',
      'coop-036-','player.Cast(','bag.Transfer(','SurveyAt(lanPeerFeet','PetPacket(','PlotPacket(')
      and contains('Game.Lan','PublishCoop()','ReceiveCoop(p)','CoopAction(p,true)','UpdateCoop()'),'host save and shared game dispatch')
check(contains('LanTransport','hello.z!=mode','hello.a!=seed','accept.z!=mode','accept.y!=seed') and
      cs('LanTransport').count('mode==0?9:(int)LanOp.Line')==3,'peer version, mode and seed and both receive paths')
check(contains('Game.Coop','(uint)request.b>Explorer.Slots','(uint)p.b>9999','(uint)p.x>=s.explored.Length',
     'plots.Count>=SharedFields','valley.ChestCount>=SharedStores') and 'LanTransport.MaxEdits' in cs('Game.Coop'),'packet and world limits')
for p in files:
    if p.suffix not in ('.hlsl','.shader'): continue
    for inc in re.findall(r'#include\s+"([^"]+)"',read(p)):
        if not inc.startswith('Packages/'): assert (p.parent/inc).exists(),inc
check(metadata(assets/'Resources/ValcraftVolume.hlsl').exists(),'local shader includes resolve, volume metadata present')
check(contains('Game.DepthLight','StoneCover(','graphicsQuality>=2 && shaftsEnabled','graphicsQuality==3?6:4') and
    'ValcraftMedium(' in read(assets/'Resources/Valley.shader') and
    'TransformWorldToShadowCoord(probe)' in read(assets/'Resources/ValcraftVolume.hlsl') and
    'SampleSceneColor(bentUV)' in read(assets/'Resources/Lake.shader') and 'Tuft(basePoint+offset' in cs('ChunkMesh'),
    'quality bounds, volume lighting, water and plant hooks')
check(all(b'\r\n' in (root/k).read_bytes() and b'\n' not in (root/k).read_bytes().replace(b'\r\n',b'') for k in
    ('TEST-036.cmd','BUILD-AND-TEST-036.cmd','LAN-036.cmd')),'Windows CRLF command files')
args=re.findall(r'arg.StartsWith\("(-valcraft\w+=)",StringComparison.Ordinal\).*?arg.Substring\((\d+)\)',cs("Game.Lan"),re.S)
check(len(args)==5 and all(len(arg)==int(width) for arg,width in args) and
      all(name in read(root/'LAN-036.cmd') for name in ('-valcraftSeed','-valcraftAdventure','-valcraftCode','Host','Join')),
      'LAN flags and substring lengths')
def constval(file,key): return int(re.search(r'\b'+key+r'=(\d+)',cs(file))[1])
slots=len(re.findall(r'\w+',re.search(r'enum Block : byte\s*\{([^}]+)\}',cs('Valley'))[1]))-1
packets=constval('LanTransport','MaxEdits')+constval('Game.Coop','SharedStores')*(slots+1)+constval('Game.Coop','SharedFields')+slots*2+512+8
check(packets<=constval('LanTransport','QueueLimit'),f'upper bound on initial adventure snapshot: {packets} packets')
check(contains('Game.Coop','FileShare.None','return LanSend(BeaconPacket())','SharedFishing(action,guest,bag,owner)') and
     contains('Game.CoopSea','line.strike=0;','bag.TryGrantQuestReward','LanOp.Line') and
     contains('Game.CheckCoop','CheckGuestReplay(packets,path);','CheckCoopRules(path);'),'world lock, shared waypoint, host fishing and guest replay')
check(all((root/t).exists() for f in ('README.md','LAN-036.md','PLAN-TEST-036.md') for t in re.findall(r'\]\(([^)]+)\)',read(root/f)) if '://' not in t),
    'local links in current guides')
check(contains('Game','HandleBlockInput(sprint);') and
      contains('Game.Mining','Input.GetMouseButtonDown(0)','Input.GetMouseButtonDown(1)','mining.Track(','mining.Hit(') and
      contains('Game.CheckTides','CheckMiningClicks();','valley.Get(cell)==Block.Air && bag.Count(Block.Shale)==before,') and
      'MineHeld(' not in all_cs and 'Mining.Seconds(' not in all_cs,'click mining, idle tracking and Player test')
check(all(hint not in all_cs for hint in ('Maintiens le clic gauche','Maintenir pour casser','Maintiens le clic droit')),
      'removed obsolete hold prompts')
check(contains('Game.Hud','HudMode.Compact','HudMode.Discreet','HudMode.Full','KeyCode.LeftAlt',
      'Time.time-selectionTime<2f','DrawBreakProgress();','VC.HudMode')
      and 'mining.Cancel()' not in cs('Game.Hud')
      and contains('Game.UI','MenuAction.ChangeHud','DrawCompactHud();','DrawReticle();')
      and contains('Game','LoadHud();','Input.GetKeyDown(KeyCode.Backspace)) CycleHud();')
      and contains('Game.Lan','DrawLanStatus(status);','DrawQuickBar();')
      and contains('Game.CoopPlay','DrawLanStatus(status);','DrawQuickBar();'),'HUD choices, shortcut, mining gauge and LAN display')
keys,actions=[re.findall(r'"[^"]+"',field('Game.UI',name)) for name in ('keys','actions')]
check(len(keys)==len(actions) and any('Alt gauche' in key for key in keys),'matching control descriptions')
check(contains('Valley.Lowlands','void PlanStartingSites()','float Country(','float HomeValley(','float LakeHeight(')
      and contains('Valley.Generation','PlanStartingSites();','out Landscape form','HomeValley(')
      and contains('Valley','PlanLowlands();'),'lowlands, lakes and starting valley')
check(contains('Game.Map','KeyCode.G','KeyCode.E','GuideLowland(valley.MeadowCentre)','GuideLowland(valley.FishingBank)')
      and contains('Game.UI','case MenuAction.MeadowGuide:', 'case MenuAction.PondGuide:', 'v0.36.3'),
      'meadow and pond shortcuts and title version')
check(contains('Game.CheckWorldgen','ValleySurvey.CheckHome(', 'ValleySurvey.Measure(')
      and contains('ValleySurvey','land.Top(x,z)==25','land.Navigable(','LOWLANDS '),
      'Player checks for the open meadow, bank and landscape')
check(all(legacy not in all_cs for legacy in ('Mondes-035','aventure-035.json','val-035.json','coop-035-','Protocol=35001')),
      'no old world or network version in active sources')
check(all((root/'Tests'/'Relief'/name).is_file() for name in
      ('Relief.csproj','TerrainTests.cs','Program.cs','Compatibility.cs','mesures-036.csv','mesures-0352.csv')),
      'standalone terrain tests and comparative measurements')
check(contains('Game.Hud','const int FullBarSize=10;', 'int PrepareFullBar()', 'fullBarFirst+key',
    'KeyCode.Keypad0', 'KeyCode.Alpha0', 'player.Workshop.NextSlot(current,direction)', 'j<FullBarSize')
    and contains('Game','fullBarFirst=0;', 'int slot=ReadBlockSlot();')
    and contains('Game.UI','DrawFullBar();') and '/visible' not in cs('Game.UI'),
    'fixed full HUD and shared wheel and shortcut mapping')
quick=cs('Game.Hud').split('void DrawQuickBar()',1)[1].split('string CompactHint()',1)[0]
check('DrawFullBar();' in quick and 'FillHudSlots' not in quick and 'Min(5,count)' not in cs('Game.Hud')
    and 'if (key>=0 && !shortcutsHidden)' not in cs('Game.Hud')
    and 'if (showKeys)' in cs('Game.Hud') and 'Tool.Balloon' in read(root/'Tests/HotbarTests.cs'),
    'same ten cells in all profiles, separate gear and matching key mapping')
check(all(contains(f,'SelectLanBlock();','DrawFullBar();') for f in ('Game.Lan','Game.CoopPlay'))
    and contains('Game.CheckTides','CheckFullBar();','Capture("0363-Complete")','Capture("0363-Compacte")',
        'Capture("0363-Ballon")','Capture("0363-Discrete")')
    and (root/'Tests/test_hotbar.py').exists(),'LAN hotbar wiring, player check and .NET test')
check(contains('Workshop','block!=Block.OpenGate','CreativeStack=64','bool Has(Block block,int amount)','!Adventure && IsItem(block)')
      and contains('Game.Inventory','DrawCreativeCatalog();','MenuAction.Gear','MenuAction.Item')
      and 'current+12' not in cs('Game.Hud')
      and contains('Game.CheckTides','Capture("0363-Sac")')
      and all((root/'Tests'/f).exists() for f in ('test_creative.py','test_creative_lan.py')),
      'creative catalog, chest transfers and tests')
if len(sys.argv)>1:
    with zipfile.ZipFile(sys.argv[1]) as z:
        old={n.split('/',1)[1]:z.read(n) for n in z.namelist() if '/' in n and not n.endswith('/')}
    new={p.relative_to(root).as_posix():p.read_bytes() for p in root.rglob('*') if p.is_file()}
    check(not old.keys()-new.keys(),'all baseline paths retained')
    check(all(old[k]==new[k] for k in old if k.endswith('.meta') or k.startswith('Packages/')),'existing metadata and packages preserved')
    print("Inventory:",sum(old[k]!=new[k] for k in old),"original files changed,",len(new.keys()-old.keys()),"files added")
print('NOT RUN by this script: C# build, Unity, Windows, shader compilation, play tests, LAN and performance.')
