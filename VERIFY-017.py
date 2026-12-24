"""0.17 source audit and independent mathematical checks, not a Unity/HLSL compiler.
Usage: python VERIFY-017.py /path/to/ValCraft-0.16-quetes.zip
"""
from pathlib import Path
import hashlib
import math
import random
import re
import sys
import zipfile

ROOT=Path(__file__).resolve().parent
V=ROOT/'Assets/Valcraft'
R=ROOT/'Assets/Resources'

def check(ok,label):
    if not ok: raise AssertionError(label)
    print('PASS:',label)

def compare_base(path):
    with zipfile.ZipFile(path) as z:
        base={n.split('/',1)[1]:z.read(n) for n in z.namelist() if '/' in n and not n.endswith('/')}
    now={p.relative_to(ROOT).as_posix():p.read_bytes() for p in ROOT.rglob('*') if p.is_file()}
    expected={
        'Assets/Editor/ValcraftUrpSetup.cs','Assets/Resources/Creature.shader','Assets/Resources/Dawn.shader',
        'Assets/Resources/Lake.shader','Assets/Resources/ValcraftAtmosphere.hlsl','Assets/Resources/ValcraftShadow.hlsl',
        'Assets/Resources/Valley.shader','Assets/Valcraft/Game.CheckGraphics.cs','Assets/Valcraft/Game.Graphics.cs',
        'Assets/Valcraft/Game.Life.cs','Assets/Valcraft/Game.UI.cs','Assets/Valcraft/Game.cs','Assets/Valcraft/Palette.cs',
        'README.md','TEST-GRAPHICS.ps1'}
    check(not base.keys()-now.keys(),'All 0.16 files retained')
    check({n for n in base.keys()&now.keys() if base[n]!=now[n]}==expected,'Only 15 existing files changed')
    immutable=[n for n in base if n.startswith(('Packages/','ProjectSettings/','Assets/Valcraft/Valley','Assets/Valcraft/ChunkMesh')) or n.endswith(('LocalSave.cs','Explorer.cs','Workshop.cs','BuildingPlans.cs','QuestJournal.cs','DragonBond.cs','Game.Dragon.cs','Game.Quests.cs','Game.Expeditions.cs','Game.Building.cs','Game.Weather.cs','Game.Check.cs'))]
    check(all(base[n]==now[n] for n in immutable),'World generation, chunk geometry, inventory, saves, progression, historical main test, packages and project settings byte-identical')
    print('0.16 SHA-256:',hashlib.sha256(Path(path).read_bytes()).hexdigest())

def source_checks():
    assets=ROOT/'Assets'
    guids=[]
    for meta in assets.rglob('*.meta'):
        match=re.search(r'^guid: ([a-f0-9]{32})$',meta.read_text(),re.M)
        if match: guids.append(match.group(1))
    check(len(guids)==len(set(guids)),'Unique asset GUIDs')
    check(all(p.with_name(p.name+'.meta').is_file() for p in R.iterdir() if p.suffix in ('.hlsl','.shader')),'Shader and include metadata present')
    for source in list(R.glob('*.shader'))+list(R.glob('*.hlsl')):
        s=source.read_text()
        for include in re.findall(r'#include\s+"([^"\n]+)"',s):
            if not include.startswith('Packages/'): assert (R/include).is_file(),(source,include)
        assert s.count('HLSLPROGRAM')==s.count('ENDHLSL'),source
        # Balanced conditional preprocessor nesting.
        depth=0
        for line in s.splitlines():
            if re.match(r'^\s*#\s*if(?:n?def)?\b',line): depth+=1
            if re.match(r'^\s*#\s*endif\b',line): depth-=1
            assert depth>=0,source
        assert depth==0,source
    check(True,'Local includes resolve; shader program delimiters and conditional directives balanced')
    valley=(R/'Valley.shader').read_text(); shadow=(R/'ValcraftShadow.hlsl').read_text(); depth=(R/'ValcraftDepth.hlsl').read_text()
    check(all('ValcraftWindPosition(' in x for x in (valley,shadow,depth)),'One wind function used by visible, shadow and depth passes')
    check(all('-.45' in x and 'clip(' in x for x in (valley,shadow,depth)),'Matching cutout threshold in three passes')
    check('"DepthOnly"' in valley and '"DepthOnly"' in (R/'Creature.shader').read_text(),'Depth-only passes on opaque world and creature shaders')
    g=(V/'Game.Graphics.cs').read_text(); ui=(V/'Game.UI.cs').read_text(); lake=(R/'Lake.shader').read_text(); setup=(ROOT/'Assets/Editor/ValcraftUrpSetup.cs').read_text()
    check('shore=detail && waterEnabled' in g and 'bool detail=enhanced && detailEnabled' in g and 'enhanced && vegetationWind' in g and 'CameraOverrideOption.On : originalDepthOption' in g and 'CopyDepthMode.AfterOpaques' in setup,'Depth request gated by profile, detail and water; original override restored')
    check('SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos))' in lake and 'if (_ValVisuals.z>.5 && range<48)' in lake and 'sceneZ>waterZ' in lake,'Water samples depth only in advanced nearby path')
    for action,handler in [('GraphicsDetail','ToggleDetail'),('GraphicsWind','ToggleVegetationWind')]:
        assert f'MenuAction.{action}' in g and f'case MenuAction.{action}: {handler}(); break;' in ui
    check(True,'Two new menu buttons wired to real toggles')
    check('if (testing) return;' in g and 'GraphicsPrefs+"Detail017"' in g and 'GraphicsPrefs+"Wind017"' in g,'Visual options use PlayerPrefs; tests do not persist settings')
    check('CheckDetailAtlasAndDragon();' in (V/'Game.CheckGraphics.cs').read_text() and 'Lac-017-effets-off' in (V/'Game.CheckGraphics.cs').read_text(),'Unity recipe extends actual graphics check and captures comparison')

def tile_checks():
    # Reference implementation of the new subpixel patterns, independent of Unity texture creation.
    stone={1,2,5,8,10,12,14,17,18,20,53}; wood={3,4,19,48}; cloth={25,54,55,56,57,58}; other={6,7,11,59,61,63}
    protect={9,13,16,33,34,35,36,49,50,51,60,62}
    def amount(tile): return .16 if tile in stone else .15 if tile in wood else .12 if tile in cloth else .10 if tile in other else 0
    def pattern(tile,h,dx,dy):
        if tile in wood: return 1 if (dy if tile==19 else dx)==h%2 else -1
        if tile in cloth: return 1 if (dx+dy+h%2)%2==0 else -1
        return ((dx+2*dy+h%4)%4-1.5)/1.5
    check(not protect & (stone|wood|cloth|other),'Protected emissive and vegetation tile sets excluded')
    n=0
    for t in range(64):
        for h in range(4):
            vals=[pattern(t,h,x,y) for y in range(2) for x in range(2)]
            assert abs(sum(vals))<1e-8
            assert all(.84-1e-9<=1+amount(t)*v<=1.16+1e-9 for v in vals)
            n+=1
    check(n==256,'256 tile/pattern combinations have bounded modulation and zero mean before clipping')
    rng=random.Random(17)
    count=0
    for i in range(16384):
        t=rng.randrange(64); h=rng.randrange(4); c=tuple(rng.randrange(256) for _ in range(4))
        for y in range(2):
            for x in range(2):
                f=1+amount(t)*pattern(t,h,x,y)
                b=c if c[3]==0 or amount(t)==0 else tuple(min(255,max(0,round(v*f))) for v in c[:3])+(c[3],)
                assert b[3]==c[3] and all(0<=q<=255 for q in b)
                if t in protect or c[3]==0: assert b==c
                count+=1
    check(count==65536,'65536 synthetic subpixels preserve alpha and protected colors (independent model)')

def geometry_checks():
    rng=random.Random(17017)
    def smooth(a,b,v):
        t=min(1,max(0,(v-a)/(b-a))); return t*t*(3-2*t)
    wind=0
    for i in range(10000):
        cx=rng.randrange(-928,1120); cz=rng.randrange(-928,1120); time=rng.uniform(0,600)
        size=.64+rng.randrange(5)*.08; strength=rng.choice([0,.065,.11]); weather=rng.random()
        phase=cx*.71+cz*.39
        gust=math.sin(time*1.7+phase)*.7+math.sin(time*.83+phase*.47)*.3
        cross=math.cos(time*1.2+phase*.73)*.55
        for top in (False,True):
            uv=.992 if top else .008; h=smooth(.04,.96,uv)
            w=strength*h*h*(.65+.35*weather)
            dx=gust*w; dz=cross*w
            assert abs(dx)<=.11+1e-12 and abs(dz)<=.0605+1e-12
            if not top or strength==0: assert dx==0 and dz==0
            for side in (-1,1):
                for xx in (-1,1):
                    px=cx+.5+xx*.38*size+dx; pz=cz+.5+xx*side*.38*size+dz
                    assert cx<px<cx+1 and cz<pz<cz+1
            wind+=1
    check(wind==20000,'20000 wind cases: rooted, bounded and inside original voxel footprint (independent model)')
    for i in range(10000):
        # Perspective ray: true vertical depth d and camera-water height h.
        # eye depth scales linearly along the ray, so sceneZ-waterZ = waterZ*d/h.
        water_z=rng.uniform(.04,120); h=rng.uniform(.1,50); d=rng.uniform(.001,20)
        scene_z=water_z*(1+d/h)
        recovered=(scene_z-water_z)*h/water_z
        assert math.isclose(recovered,d,abs_tol=1e-9)
        range_=rng.uniform(0,48); incidence=rng.uniform(0,1)
        fade=(1-smooth(24,48,range_))*smooth(.06,.18,incidence)
        shallow=(1-smooth(.35,2.1,d))*fade
        foam=(1-smooth(.75,1.45,d+rng.uniform(-.16,.16)))*shallow
        fresnel=rng.random(); opacity=.55+fresnel*.39
        opacity=opacity+(.34-opacity)*shallow*(1-fresnel)*.65
        assert 0<=foam<=shallow<=1 and .34<=opacity<=.94+1e-9
        if d>=2.1: assert shallow==foam==0
    check(True,'10000 perspective-depth and shoreline bounds (independent model)')

if __name__=='__main__':
    print('Valcraft 0.17 - offline verification; no Unity compilation, rendering or performance measurement.')
    if len(sys.argv)>1: compare_base(sys.argv[1])
    else: print('SKIP: pass 0.16 ZIP to verify exact file preservation')
    source_checks(); tile_checks(); geometry_checks()
    print('OFFLINE CHECKS PASSED')
