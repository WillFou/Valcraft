"""Offline source checks and independent bond rule model; not C# or Unity execution."""
from pathlib import Path
from dataclasses import dataclass, asdict
import hashlib
import json
import math
import random
import re
import sys
import zipfile

ROOT=Path(__file__).resolve().parent
SRC=ROOT/'Assets/Valcraft'

def check(ok,label):
    if not ok: raise AssertionError(label)
    print('PASS:',label)

def compare_base(path):
    with zipfile.ZipFile(path) as z:
        base={n.split('/',1)[1]:z.read(n) for n in z.namelist() if '/' in n and not n.endswith('/')}
    now={p.relative_to(ROOT).as_posix():p.read_bytes() for p in ROOT.rglob('*') if p.is_file()}
    allowed={'Assets/Valcraft/'+n for n in ('Game.Dragon.cs','Game.DragonBook.cs','Explorer.cs','Game.Refuge.cs','Game.Kingdom.cs','Game.cs','Game.UI.cs','Game.Check.cs')}|{'README.md'}
    check(not (base.keys()-now.keys()),'All 0.13 files retained')
    changed={n for n in base.keys()&now.keys() if base[n]!=now[n]}
    check(changed==allowed,'Exactly 9 changed files; terrain, assets, shaders, weather, recipes, tools, original save IO, build and packages byte-identical')
    dispatch=b'            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftDragonsCheck")>=0)\n            {\n                yield return CheckDragonBondGame();\n                yield break;\n            }\n'
    file='Assets/Valcraft/Game.Check.cs'
    check(now[file].replace(dispatch,b'',1)==base[file],'Historical full game test preserved, except new test dispatch')
    print('0.13 SHA-256:',hashlib.sha256(Path(path).read_bytes()).hexdigest())

def sources():
    model=(SRC/'DragonBond.cs').read_text()
    check(all(token in model for token in ('Maximum=100','InteractionDelay=18','DistanceLimit=5000','points>=80?3:points>=50?2:points>=20?1:0','?7:5','?8:6','?10:7','Reward(d,3)','?3:2','Reward(d,2*earned)','d.bondMeters/100')),'Oracle parameters agree with authored C# constants')
    dragon=(SRC/'Game.Dragon.cs').read_text()
    check('public int bond, bondActions, bondPowers, bondAccessory;' in dragon and 'public float bondCooldown, bondMeters;' in dragon,'Six public additive fields per Dragon')
    check('DragonBond.Normalize(dragon);' in (SRC/'Explorer.cs').read_text() and 'DragonBond.Fly(State.Active,traveled);' in (SRC/'Explorer.cs').read_text(),'Per-dragon normalization and actual displacement hook')
    check('DragonBond.Advance(Drake,dt);' in dragon and 'DragonBond.Advance(d,dt);' in (SRC/'Game.Refuge.cs').read_text(),'Active and inactive cooldown hooks')
    kingdom=(SRC/'Game.Kingdom.cs').read_text()
    check(kingdom.index('Drake.recharge=(player.State.breed')<kingdom.index('DragonBond.Power(Drake,player.State.breed);')<kingdom.index('SaveNow();',kingdom.index('DragonBond.Power(Drake,player.State.breed);')),'Power reward after successful original power logic')
    check('DragonBond.Meal(Drake);' in dragon and 'BuildBondAccessories();' in dragon,'Meal and cosmetic lifecycle integration')
    ui=(SRC/'Game.DragonBond.cs').read_text(); routes=(SRC/'Game.UI.cs').read_text()
    check(ui.index('DragonBond.CanInteract(Drake,action')<ui.index('player.Workshop.TakeForPlacement(food)')<ui.index('DragonBond.Interact(Drake') and ui.count('player.Workshop.TakeForPlacement(food)')==1,'Treat consumes one item only after guard; no alternate food mutation')
    check('MenuAction.DragonBond' in (SRC/'Game.DragonBook.cs').read_text() and 'DrawDragonBond();' in routes and all('case MenuAction.'+a+':' in routes for a in ('DragonBond','DragonBondBack','DragonPet','DragonPlay','DragonTreat','DragonAccessory')),'New menu entry, drawing and action routes')
    check('if (mode==ScreenMode.DragonBond) { DragonBondInput(); return; }' in (SRC/'Game.cs').read_text(),'Dedicated menu input route')
    check('VALCRAFT DRAGONS CHECK PASSED' in (SRC/'Game.CheckDragonBond.cs').read_text() and '-valcraftDragonsCheck' in (ROOT/'TEST-DRAGONS.ps1').read_text(),'Unity test dispatch and launcher')

TEMPER=('gentle','brave','gentle','curious','playful','gentle','curious','brave','brave','curious','playful')
FOODS=('apple','tomato','carrot','wheat','apple','carrot','wheat','tomato','tomato','carrot','apple')

@dataclass
class Dragon:
    bond:int=0
    cooldown:float=0
    meters:float=0
    actions:int=0
    powers:int=0
    accessory:int=0
    hatched:bool=True
    adult:bool=True

def level(d): return sum(d.bond>=v for v in (20,50,80))
def add(d,v): d.bond=min(100,d.bond+v)
def interact(d,breed,action,food,riding):
    if not d.hatched or riding or d.cooldown>0: return False
    if action=='treat' and (not d.adult or food not in FOODS): return False
    if action=='pet': gain=7 if TEMPER[breed]=='gentle' else 5
    elif action=='play': gain=8 if TEMPER[breed] in ('playful','curious') else 6
    elif action=='treat': gain=10 if food==FOODS[breed] else 7
    else: return False
    add(d,gain);d.cooldown=18;d.actions=min(999,d.actions+1);return True

def fly(d,dist):
    if not d.adult or not math.isfinite(dist) or dist<=0: return
    old=int(d.meters//100);d.meters=min(5000,d.meters+dist)
    add(d,2*(int(d.meters//100)-old))

def random_model():
    rng=random.Random(1414);count=0
    for breed in range(11):
        d=Dragon();other=Dragon();stock=20
        assert not interact(Dragon(hatched=False,adult=False),breed,'pet','',False)
        assert not interact(Dragon(adult=False),breed,'treat',FOODS[breed],False)
        assert interact(d,breed,'treat',FOODS[breed],False) and d.bond==10 and d.cooldown==18
        assert not interact(d,breed,'pet','',False)
        d.cooldown=0
        fly(d,99);assert d.bond==10
        fly(d,1);assert d.bond==12
        for i in range(1000):
            prev=asdict(d);prev_stock=stock
            action=rng.choice(('pet','play','treat','wait','fly','power','equip','save'))
            if action in ('pet','play','treat'):
                food=rng.choice(tuple(FOODS)+('none',)) if stock>0 else 'none'
                riding=rng.choice((True,False))
                ok=interact(d,breed,action,food,riding)
                if ok and action=='treat':stock-=1
                if not ok:assert asdict(d)==prev
                assert prev_stock-stock in (0,1)
            elif action=='wait':d.cooldown=max(0,d.cooldown-rng.choice((0,1,17,18,30)))
            elif action=='fly':fly(d,rng.choice((0,1,99,100,300,-1,float('nan'),float('inf'))))
            elif action=='power':d.powers=min(999,d.powers+1);add(d,3 if TEMPER[breed]=='brave' else 2)
            elif action=='equip':
                n=rng.randrange(-1,5)
                if 0<=n<=level(d):d.accessory=n
                else:assert d.accessory==prev['accessory']
            elif action=='save':d=Dragon(**json.loads(json.dumps(asdict(d))))
            assert prev['bond']<=d.bond<=100 and 0<=d.cooldown<=18 and 0<=d.meters<=5000 and 0<=d.accessory<=level(d)
            assert stock>=0 and other==Dragon()
            count+=1
    check(count==11000,'11,000 synthetic transitions: cooldown, caps, food, no decay, accessory thresholds, persistence and independence (Python model)')

if __name__=='__main__':
    if len(sys.argv)>1:compare_base(sys.argv[1])
    sources();random_model()
    print('LIMITATION: source and Python model checks only; C# and Unity were not executed.')
