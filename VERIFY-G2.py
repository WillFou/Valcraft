"""Independent, offline mathematical/source checks. Does NOT compile or execute C#/Unity."""
from pathlib import Path
from collections import Counter
from math import floor, isfinite
import hashlib
import json
import random
import re
import sys
import zipfile

ROOT = Path(__file__).resolve().parent


def require(ok, message):
    if not ok:
        raise AssertionError(message)
    print('PASS:', message)


def band(y):
    return max(0, min(21, floor(y / 8)))


def light(v, sources):
    result = (0., 0., 0.)
    for p, color, warm in sources:
        f = 1 - sum((a - b) ** 2 for a, b in zip(v, p)) / (25 if warm else 18)
        if f > 0:
            gain = f * f * (.72 if warm else .38)
            result = tuple(max(x, c * gain) for x, c in zip(result, color))
    return result


def check_light():
    rng = random.Random(271)
    sources = [((rng.randrange(-5, 21) + .5, rng.randrange(1, 160) + .5,
                 rng.randrange(-5, 21) + .5), tuple(rng.random() for _ in range(3)), i % 2 == 0)
               for i in range(240)]
    sources += [((0., 7.5, 0.), (1., 1., 1.), True), ((0., 159.5, 0.), (1., 1., 1.), False)]
    bands = [[] for _ in range(22)]
    for source in sources:
        for b in range(band(source[0][1] - 5), band(source[0][1] + 5) + 1):
            bands[b].append(source)
    vertices = [(0., i * .5 - 2, 0.) for i in range(328)]
    vertices += [(rng.uniform(-6, 22), rng.uniform(-3, 163), rng.uniform(-6, 22)) for _ in range(5000-len(vertices))]
    pairs = 0
    for v in vertices:
        subset = bands[band(v[1])]
        pairs += len(subset)
        assert light(v, sources) == light(v, subset), f'light mismatch at {v}'
    total = len(vertices)*len(sources)
    require(True, f'5000 independent Python oracle comparisons: exact equality ({total} -> {pairs} candidate pairs; {100*(1-pairs/total):.2f}% fewer on this synthetic input)')
    require(all(band(v) in range(22) for v in [-1000, -1, 0, 7.999, 8, 159.5, 160, 1000]), 'band clamping and boundaries')


def climate(seed, region, seconds):
    if not isfinite(seconds) or seconds < 0:
        seconds = 0
    cycle = floor(seconds/120) % 1000000
    phase = seconds % 120
    u = lambda v: v & 0xFFFFFFFF
    h = u(seed) ^ u((region+2)*0x9E3779B9) ^ u((cycle+1)*0x85EBCA6B)
    h ^= h >> 16
    h = u(h*0x7FEB352D)
    h ^= h >> 15
    h = u(h*0x846CA68B)
    h ^= h >> 16
    if phase < 28 or phase >= 82 or (cycle and h % 5 == 0):
        return 0
    if region in (0,1,2):
        return {0:4,1:5,2:3}[region]
    return 2 if h % (2 if region == 4 else 4) == 0 else 1


def check_climate():
    checks = 0
    for seed in range(-100,101):
        for region in range(-1,5):
            for t in (0,27.9999,82,119.9999,120,147.9999,-1,float('nan'),float('inf')):
                assert climate(seed,region,t)==0
                checks += 1
            for t in (28,60,81.9999):
                k = climate(seed,region,t)
                assert k in ({0:{4},1:{5},2:{3}}.get(region,{1,2}))
                checks += 1
            first=climate(seed,region,163)
            climate(seed+1,region,280)
            assert first==climate(seed,region,163)
            checks+=1
    require(True, f'{checks} independent Python climate assertions (seeds, regions, clear boundaries and determinism)')


def check_assets():
    assets = ROOT / 'Assets'
    for p in (ROOT/'Packages').glob('*.json'):
        json.loads(p.read_text(encoding='utf-8-sig'))
    require(True, 'Package JSON parses')
    guids = []
    for p in assets.rglob('*'):
        if p.name.endswith('.meta'):
            m = re.search(r'^guid: ([0-9a-f]{32})\s*$', p.read_text(encoding='utf-8-sig'), re.M)
            assert m, p
            guids.append(m.group(1))
        elif p.is_file():
            assert Path(str(p)+'.meta').is_file(), f'missing metadata {p}'
    require(len(guids)==len(set(guids)), f'{len(guids)} unique Unity asset GUIDs, asset metadata present')
    # Delimiter scan on changed source files, ignoring strings and comments; not a syntax parser.
    names = ['Game.Weather.cs','WeatherClimate.cs','LightBands.cs','Game.CheckWeather.cs','Game.Graphics.cs','Game.cs','Game.UI.cs','Game.Check.cs','ChunkMesh.cs']
    paths = [assets/'Valcraft'/n for n in names] + [assets/'Resources'/n for n in ['WeatherParticles.shader','ValcraftAtmosphere.hlsl','Creature.shader','Dawn.shader','Lake.shader','Valley.shader']]
    for p in paths:
        text = p.read_text(encoding='utf-8-sig')
        clean = re.sub(r'//[^\n]*|/\*[\s\S]*?\*/|@?"(?:\\.|""|[^"\\])*"|\'(?:\\.|[^\'\\])*\'', '', text)
        stack = []
        pairs = {')':'(',']':'[','}':'{'}
        for c in clean:
            if c in '([{': stack.append(c)
            elif c in ')]}': assert stack and stack.pop()==pairs[c], f'unbalanced delimiter in {p}'
        assert not stack, f'unbalanced delimiter in {p}'
    require(True, f'balanced delimiters in {len(paths)} changed/new source files (lexical check only)')
    model = (assets/'Valcraft'/'WeatherClimate.cs').read_text()
    require(all(t in model for t in ['Period=120','phase<28','phase>=82','0x9E3779B9u','0x85EBCA6Bu','0x7FEB352Du','0x846CA68Bu']), 'Python climate reference constants match C#')
    index = (assets/'Valcraft'/'LightBands.cs').read_text()
    require(all(t in index for t in ['BandHeight=8','Band(y-5)','Band(y+5)','source.warm ? 25 : 18','source.warm ? .72f : .38f']), 'Python light oracle constants match C#')


def compare_base(path):
    with zipfile.ZipFile(path) as z:
        base = {n.split('/',1)[1]: z.read(n) for n in z.namelist() if not n.endswith('/') and '/' in n}
    now = {str(p.relative_to(ROOT)).replace('\\','/'): p.read_bytes() for p in ROOT.rglob('*') if p.is_file()}
    removed = sorted(base.keys()-now.keys())
    changed = sorted(k for k in base.keys() & now.keys() if base[k]!=now[k])
    allowed = {'Assets/Valcraft/'+n for n in ['Game.Graphics.cs','Game.cs','Game.UI.cs','Game.Check.cs','ChunkMesh.cs']}
    allowed |= {'Assets/Resources/'+n for n in ['Creature.shader','Dawn.shader','Lake.shader','Valley.shader','ValcraftAtmosphere.hlsl']}
    allowed.add('README.md')
    require(not removed, 'all G1 files retained')
    require(set(changed)==allowed, 'G1 diff limited to approved 11 existing files (no save/world/gameplay model changes)')
    require(now['Assets/Valcraft/Game.Check.cs'].replace(b'            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftWeatherCheck")>=0)\n            {\n                yield return CheckWeatherAndLighting();\n                yield break;\n            }\n',b'',1)==base['Assets/Valcraft/Game.Check.cs'], 'historical test suite byte-identical except new dispatch')
    print('Changed existing files:', ', '.join(changed))
    print('G1 SHA-256:', hashlib.sha256(Path(path).read_bytes()).hexdigest())


if __name__ == '__main__':
    check_assets()
    check_climate()
    check_light()
    if len(sys.argv)>1:
        compare_base(sys.argv[1])
    print('LIMITATION: Python reproductions and static checks only. Unity compilation, C# runtime tests, graphics/audio and performance not run.')
