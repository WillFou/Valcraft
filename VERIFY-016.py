"""Source-derived catalog checks and independent quest reference model.
Does not execute or compile C# or Unity."""
from pathlib import Path
import hashlib
import json
import random
import re
import sys
import zipfile

ROOT=Path(__file__).resolve().parent
SRC=ROOT/'Assets/Valcraft'

def check(ok,label):
    if not ok:
        raise AssertionError(label)
    print('PASS:',label)

def src(name):
    return (SRC/name).read_text(encoding='utf-8-sig')

def compare_base(path):
    with zipfile.ZipFile(path) as z:
        base={n.split('/',1)[1]:z.read(n) for n in z.namelist() if '/' in n and not n.endswith('/')}
    now={p.relative_to(ROOT).as_posix():p.read_bytes() for p in ROOT.rglob('*') if p.is_file()}
    expected={'Assets/Valcraft/'+n for n in ('Explorer.cs','Workshop.cs','Game.cs','Game.Tools.cs','Game.Workshop.cs','Game.Building.cs','Game.UI.cs','Game.Check.cs')}|{'README.md'}
    check(not base.keys()-now.keys(),'All 0.15 project files retained')
    changed={n for n in base.keys()&now.keys() if base[n]!=now[n]}
    check(changed==expected,'Only nine existing files modified; terrain, block IDs, shaders, dragon, expedition and weather implementations retained')
    check(base['Assets/Valcraft/LocalSave.cs']==now['Assets/Valcraft/LocalSave.cs'],'Original save writer unchanged')
    old=base['Assets/Valcraft/Workshop.cs']; new=now['Assets/Valcraft/Workshop.cs']
    begin=b'        // The entire reward fits or nothing changes.'
    end=b'        public bool TakeForPlacement(Block block)'
    check(new[:new.index(begin)]+new[new.index(end):]==old,'Workshop differs only by reward grant method; recipe and existing stock rules byte-identical')
    dispatch=b'            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftQuestsCheck")>=0)\n            {\n                yield return CheckQuestsGame();\n                yield break;\n            }\n'
    check(now['Assets/Valcraft/Game.Check.cs'].replace(dispatch,b'',1)==base['Assets/Valcraft/Game.Check.cs'],'Historical tests unchanged except new dispatch')
    print('0.15 SHA-256:',hashlib.sha256(Path(path).read_bytes()).hexdigest())

def ordered(source,*tokens):
    pos=-1
    for token in tokens:
        pos=source.find(token,pos+1)
        assert pos>=0,token

def static_checks():
    source=src('QuestJournal.cs')
    enum=re.search(r'public enum QuestId \{([^}]+)\}',source).group(1)
    ids=[n.strip() for n in enum.split(',')]
    catalog=re.findall(r'new\(QuestId\.(\w+),(\d+),"([^"\n]+)","([^"\n]+)",(\d+),Block\.(\w+),(\d+)\)',source)
    catalog=[(name,int(tab),title,hint,int(target),reward,int(amount)) for name,tab,title,hint,target,reward,amount in catalog]
    check(len(catalog)==13 and [d[0] for d in catalog]==ids and 'const int Count=13;' in source,'13 stable quest IDs from C# catalog')
    check([sum(d[1]==tab for d in catalog) for tab in range(3)]==[5,4,4],'Three quest categories, 5/4/4 cards')
    block_enum=re.search(r'public enum Block\s*:\s*byte\s*\{([^}]+)\}',src('Valley.cs')).group(1)
    blocks=[n.strip() for n in block_enum.split(',')]
    check(all(d[4]>0 and d[6]>0 and blocks.index(d[5])>blocks.index('Brick') for d in catalog),'All targets positive; every reward a finite existing block in both modes')
    check(len({d[2] for d in catalog})==13,'Unique quest names')
    for id_,cap in {'Harvest':20,'Place':20,'Craft':3,'Plan':1}.items():
        d=next(d for d in catalog if d[0]==id_)
        check(d[4]==cap and re.search(r'case QuestEvent\.'+id_+r':[^\n]*,'+str(cap)+r'\);',source) is not None,'Catalog matches counter cap '+id_)
    ordered(source,'public static bool TryClaim','if (!ValidId(id)) return false','if (!Ready(s,d) || !bag.TryGrantQuestReward','q.completed|=d.Bit; q.claimed|=d.Bit;','if (q.tracked==id+1) q.tracked=0;')
    ordered(src('Workshop.cs'),'internal bool TryGrantQuestReward','!ReferenceEquals(owner,progress)','!CanCollect(block,amount)) return false;','stock[(int)block]+=amount;')
    ordered(src('Game.cs'),'bool Edit(bool breaking)','collected=player.Workshop.Collect(block)','valley.Set(p,breaking ? Block.Air : block,style);','if (collected) QuestJournal.Record','if (!breaking) QuestJournal.Record')
    ordered(src('Game.Tools.cs'),'bool ApplyArea()','if (error!=null) { Notify(error); return false; }','valley.Set(p,harvesting ? Block.Air : material);','QuestJournal.Record(player.State,QuestEvent.Harvest,workArea.Count)','QuestJournal.Record(player.State,QuestEvent.Place,workArea.Count)')
    ordered(src('Game.Workshop.cs'),'void MakeRecipe()','if (!owned && !player.Workshop.Craft(r,batches)) return;','if (!owned) QuestJournal.Record')
    ordered(src('Game.Building.cs'),'bool BuildSelectedPlan','if (!player.Workshop.TryTakePlanMaterials','foreach (var c in plan.Cells) valley.Set','QuestJournal.Record(player.State,QuestEvent.Plan);','SaveNow();')
    ordered(src('Game.cs'),'player.State.expeditions=ExpeditionSite.Normalize','QuestJournal.Normalize(player.State);','QuestJournal.Observe(player.State);','questTab=0;')
    ordered(src('Game.Quests.cs'),'void ClaimQuest(int id)','if (!QuestJournal.Ready(s,d)) return;','if (!QuestJournal.TryClaim','dirty=true;','SaveNow();')
    check('QuestProgress quests;' in src('Explorer.cs') and 'public int version=1;' in src('Explorer.cs') and '[Serializable]\n    public sealed class QuestProgress' in source,'Additive JSON-compatible quest state; save version retained')
    check('DrawQuests();' in src('Game.UI.cs') and 'DrawQuestHud();' in src('Game.UI.cs') and 'KeyCode.Y' in src('Game.cs') and 'QuestsInput();' in src('Game.cs'),'Input, journal screen and HUD statically connected')
    check('CheckQuestsGame()' in src('Game.Check.cs') and '-valcraftQuestsCheck' in (ROOT/'TEST-QUESTS.ps1').read_text() and 'VALCRAFT QUESTS CHECK PASSED' in src('Game.CheckQuests.cs'),'Dedicated Unity test entry and runner present (not executed)')
    for name in ('QuestJournal.cs','Game.Quests.cs','Game.CheckQuests.cs'):
        check(re.fullmatch(r'fileFormatVersion: 2\nguid: [0-9a-f]{32}\n', (SRC/(name+'.meta')).read_text()) is not None,'Unity metadata '+name)
    guids=[]
    for p in (ROOT/'Assets').rglob('*.meta'):
        match=re.search(r'^guid: ([0-9a-f]{32})$',p.read_text(encoding='utf-8-sig'),re.M)
        if match: guids.append(match.group(1))
    check(len(guids)==len(set(guids)),'No duplicate Unity asset GUIDs')
    return catalog

# Independent small oracle; catalog targets and rewards are parsed from actual C#.
# No claim is made that the C# itself executes here.
class Model:
    def __init__(self,adventure,seed,sites,catalog):
        self.adventure=adventure; self.seed=seed; self.sites=sites; self.catalog=catalog
        self.metrics={d[0]:0 for d in catalog}; self.completed=set(); self.claimed=set(); self.tracked=None
        self.stock={d[5]:0 for d in catalog}
    def available(self,name):
        if name=='Treasure': return self.adventure
        if name in ('TwoBiomes','AllBiomes'): return self.seed!=0
        if name=='FirstSeal': return self.sites>=1
        if name=='ThreeSeals': return self.sites>=3
        return True
    def value(self,d):
        name,_,_,_,target,_,_=d
        if not self.available(name): return 0
        if name in self.completed: return target
        return min(target,max(0,self.metrics[name]))
    def observe(self):
        for d in self.catalog:
            if self.available(d[0]) and self.value(d)==d[4]: self.completed.add(d[0])
    def event(self,d,delta):
        if delta>0: self.metrics[d[0]]=min(d[4],max(0,self.metrics[d[0]])+delta)
    def track(self,d):
        if not self.available(d[0]) or d[0] in self.claimed: return False
        self.tracked=None if self.tracked==d[0] else d[0]
        return True
    def claim(self,d):
        name,_,_,_,target,reward,amount=d
        if not self.available(name) or name in self.claimed or self.value(d)<target or self.stock[reward]+amount>9999: return False
        self.stock[reward]+=amount; self.completed.add(name); self.claimed.add(name)
        if self.tracked==name: self.tracked=None
        return True
    def snapshot(self):
        return (dict(self.stock),set(self.completed),set(self.claimed),self.tracked,dict(self.metrics))
    def roundtrip(self):
        data=json.loads(json.dumps(dict(metrics=self.metrics,completed=sorted(self.completed),claimed=sorted(self.claimed),stock=self.stock,tracked=self.tracked)))
        result=Model(self.adventure,self.seed,self.sites,self.catalog)
        result.metrics=data['metrics']; result.completed=set(data['completed']); result.claimed=set(data['claimed']); result.stock=data['stock']; result.tracked=data['tracked']
        return result

def simulations(catalog):
    availability_cases=0
    for adventure in (False,True):
        for seed in (0,1):
            for sites in range(7):
                model=Model(adventure,seed,sites,catalog)
                expected=8+int(adventure)+2*int(seed!=0)+int(sites>=1)+int(sites>=3)
                assert sum(model.available(d[0]) for d in catalog)==expected
                for d in catalog:
                    if not model.available(d[0]):
                        model.metrics[d[0]]=d[4]; old=model.snapshot()
                        assert not model.track(d) and not model.claim(d) and model.snapshot()==old
                availability_cases+=1
    check(availability_cases==28,'28 independent availability configurations and unavailable claim/track refusals')
    boundaries=0
    for d in catalog:
        name,_,_,_,target,reward,amount=d
        for stock in (0,9999-amount,10000-amount,9999):
            m=Model(True,1,6,catalog)
            m.stock[reward]=stock; m.event(d,target-1); old=m.snapshot()
            assert not m.claim(d) and m.snapshot()==old
            m.event(d,2**31-1); m.observe(); assert m.value(d)==target and m.track(d)
            old=m.snapshot(); success=m.claim(d)
            assert success==(stock+amount<=9999)
            if success:
                assert m.stock[reward]==stock+amount and m.tracked is None
                for _ in range(3):
                    old=m.snapshot(); assert not m.claim(d) and m.snapshot()==old
                m=m.roundtrip(); m.stock[reward]=0; assert not m.claim(d)
            else: assert old==m.snapshot() and m.tracked==name
            boundaries+=1
    check(boundaries==52,'52 independent exact reward-capacity/duplicate/round-trip boundary cases')
    rnd=random.Random(16013)
    worlds=[Model(False,0,0,catalog),Model(True,1,6,catalog),Model(False,42,2,catalog),Model(True,0,0,catalog)]
    claims=refusals=0
    for _ in range(10000):
        idx=rnd.randrange(len(worlds)); m=worlds[idx]; d=rnd.choice(catalog); op=rnd.randrange(7)
        other=[(i,x.snapshot()) for i,x in enumerate(worlds) if i!=idx]
        if op==0:
            old=m.value(d); m.event(d,rnd.choice([-1,0,1,2,20,2**31-1])); assert m.value(d)>=old
        elif op==1: m.observe()
        elif op==2: m.track(d)
        elif op==3:
            old=m.snapshot(); ok=m.claim(d)
            if ok:
                claims+=1; assert m.stock[d[5]]==old[0][d[5]]+d[6] and len(m.claimed)==len(old[2])+1
            else:
                refusals+=1; assert old==m.snapshot()
        elif op==4: m.stock[d[5]]=rnd.choice([0,9999-d[6],10000-d[6],9999])
        elif op==5:
            new=m.roundtrip(); assert new.snapshot()==m.snapshot(); worlds[idx]=m=new
        else:
            if d[0] in m.completed:
                m.metrics[d[0]]=0; assert m.value(d)==d[4]
        assert m.claimed<=m.completed and all(0<=n<=9999 for n in m.stock.values())
        assert all(worlds[i].snapshot()==snapshot for i,snapshot in other)
    check(claims>0 and refusals>0,'10,000 independent randomized transitions, including claim refusals and isolation')
    print('Model successful unique claims:',claims,'; refused claim attempts:',refusals)

if __name__=='__main__':
    if len(sys.argv)!=2: raise SystemExit('Usage: python VERIFY-016.py <0.15.zip>')
    compare_base(sys.argv[1])
    catalog=static_checks()
    simulations(catalog)
    print('OFFLINE CHECKS PASSED. Unity/C# compilation and gameplay not executed.')
