"""Offline source-derived geometry, reference material/placement model and diff checks.
Not a C# compiler, shader compiler or Unity execution."""
from pathlib import Path
import ast
import collections
import csv
import hashlib
import random
import re
import sys
import zipfile

ROOT=Path(__file__).resolve().parent
SRC=ROOT/'Assets/Valcraft'

def check(ok,label):
    if not ok: raise AssertionError(label)
    print('PASS:',label)

def source(name): return (SRC/name).read_text()

def compare_base(path):
    with zipfile.ZipFile(path) as z:
        base={n.split('/',1)[1]:z.read(n) for n in z.namelist() if '/' in n and not n.endswith('/')}
    now={p.relative_to(ROOT).as_posix():p.read_bytes() for p in ROOT.rglob('*') if p.is_file()}
    allowed={'Assets/Valcraft/'+n for n in ('Game.cs','Game.UI.cs','Game.Tools.cs','Workshop.cs','Game.Home.cs','ChunkMesh.Home.cs','Game.Check.cs')}|{'README.md'}
    check(not base.keys()-now.keys(),'All 0.14 project files retained')
    changed={n for n in base.keys()&now.keys() if base[n]!=now[n]}
    check(changed==allowed,'Exactly 8 existing files changed; world generator, save IO, block IDs, recipes, dragon/expedition/weather code and old shaders preserved')
    check(now['Assets/Valcraft/Workshop.cs'].split(b'        // A plan has already counted')[0]==base['Assets/Valcraft/Workshop.cs'].split(b'        public int MaxBatches')[0],'Original stock and recipe implementation retained before additive batch method')
    dispatch=b'            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftBuildingCheck")>=0)\n            {\n                yield return CheckBuildingGame();\n                yield break;\n            }\n'
    f='Assets/Valcraft/Game.Check.cs'
    check(now[f].replace(dispatch,b'',1)==base[f],'Historical Unity test unchanged except new dispatch')
    print('0.14 SHA-256:',hashlib.sha256(Path(path).read_bytes()).hexdigest())

# Parse the six declarative C# draft methods, including nested bounded loops and the
# sole predicate. Use independent Python geometry implementations for their operations.
# Unsupported syntax fails loudly instead of silently substituting a hand-written plan.
class Parser:
    def __init__(self,text): self.text=text;self.i=0
    def space(self):
        while self.i<len(self.text) and self.text[self.i].isspace(): self.i+=1
    def peek(self): self.space();return self.text[self.i:self.i+1]
    def take(self,word):
        self.space();assert self.text.startswith(word,self.i),(word,self.text[self.i:self.i+80]);self.i+=len(word)
    def balanced(self,op,cl):
        self.take(op);start=self.i;depth=1;quote=False;escape=False
        while self.i<len(self.text):
            c=self.text[self.i];self.i+=1
            if quote:
                if escape:escape=False
                elif c=='\\':escape=True
                elif c=='"':quote=False
                continue
            if c=='"':quote=True;continue
            if c==op:depth+=1
            if c==cl:
                depth-=1
                if depth==0:return self.text[start:self.i-1]
        raise ValueError('Unbalanced draft')
    def statement(self):
        self.space();tail=self.text[self.i:]
        if tail.startswith('{'):
            self.take('{');children=[]
            while self.peek()!='}':children.append(self.statement())
            self.take('}');return ('block',children)
        if tail.startswith('for '):
            self.take('for');header=self.balanced('(',')');m=re.fullmatch(r'int (\w+)\s*=\s*(.+?);\1\s*<=\s*(.+?);\1\+\+',header)
            assert m,header;return ('for',*m.groups(),self.statement())
        if tail.startswith('if '):
            self.take('if');cond=self.balanced('(',')');return ('if',cond,self.statement())
        if tail.startswith('var d=new Draft();'):
            self.take('var d=new Draft();');return ('noop',)
        m=re.match(r'(?:return )?d\.(\w+)\(',tail)
        assert m,tail[:100];self.i+=m.end()-1
        args=self.balanced('(',')');self.take(';')
        return ('call',m.group(1),next(csv.reader([args],skipinitialspace=True)))

def eval_int(expr,env):
    # Only integer arithmetic, comparisons and locals in the authored draft DSL.
    expr=expr.replace('Math.Abs','abs').replace('||',' or ').replace('&&',' and ')
    tree=ast.parse(expr.strip(),mode='eval')
    allowed=(ast.Expression,ast.Constant,ast.Name,ast.Load,ast.UnaryOp,ast.USub,ast.UAdd,ast.BinOp,ast.Add,ast.Sub,ast.Mult,ast.Compare,ast.Eq,ast.Lt,ast.LtE,ast.Gt,ast.GtE,ast.BoolOp,ast.Or,ast.And,ast.Call)
    assert all(isinstance(n,allowed) for n in ast.walk(tree)),expr
    return eval(compile(tree,'<draft>','eval'),{'__builtins__':{},'abs':abs},env)

def rotate(p,r):
    x,y,z=p
    return [(x,y,z),(z,y,-x),(-x,y,-z),(-z,y,x)][r%4]
def add(p,q):return tuple(a+b for a,b in zip(p,q))
def sub(p,q):return tuple(a-b for a,b in zip(p,q))
def offset(block,style): return (0,1,0) if block=='Door' else rotate((0,0,1),style&3) if block=='Bed' else (0,0,0)

class Draft:
    def __init__(self): self.cells={};self.result=None
    def put(self,x,y,z,b,style=0): self.cells[x,y,z]=(b,style)
    def call(self,op,args,env):
        if op=='Finish':
            name,desc,w,d=args;self.result=(name,desc,int(w),int(d),self.cells.copy());return
        vals=[a[6:] if a.startswith('Block.') else eval_int(a,env) for a in args]
        if op=='Put': self.put(*vals)
        elif op=='Pair':
            x,y,z,b,*rest=vals;s=rest[0] if rest else 0;self.put(x,y,z,b,s);self.put(*add((x,y,z),offset(b,s)),b,s|4)
        elif op=='Rect':
            a,b,c,d,y,block=vals
            for x in range(a,b+1):
                for z in range(c,d+1): self.put(x,y,z,block)
        elif op=='Posts':
            half,first,last,high=vals
            for y in range(1,high+1):
                for x in (-half,half):
                    for z in (first,last): self.put(x,y,z,'Cedar')
        else: raise AssertionError(op)

def run(node,draft,env):
    op,*args=node
    if op=='noop':return
    if op=='block':
        for n in args[0]:run(n,draft,env)
    elif op=='for':
        var,lo,hi,body=args
        for i in range(eval_int(lo,env),eval_int(hi,env)+1):run(body,draft,env|{var:i})
    elif op=='if':
        if eval_int(args[0],env):run(args[1],draft,env)
    elif op=='call':draft.call(*args,env)
    else:raise AssertionError(op)

def catalog():
    text=source('BuildingPlans.cs');result=[]
    names=re.search(r'Catalog=\{([^}]+)\}',text).group(1)
    for name in re.findall(r'(\w+)\(\)',names):
        start=text.index('static BuildingPlan '+name+'()')+len('static BuildingPlan '+name+'()')
        p=Parser(text[start:]);node=p.statement();d=Draft();run(node,d,{})
        assert d.result;result.append(d.result)
    assert len(result)==6
    return result

def geometry(plans):
    rows=[];orientations=0
    for name,desc,w,d,cells in plans:
        h=max(y for _,y,_ in cells)+1
        assert 3<=w<=7 and w%2==1 and 3<=d<=7 and 1<=h<=7 and 0<len(cells)<=220
        assert all(-(w//2)<=x<=w//2 and 0<=z<d and 0<=y<h for x,y,z in cells)
        cost=collections.Counter(b for b,s in cells.values() if not s&4)
        assert sum(cost.values())==len(cells)-sum(bool(s&4) for b,s in cells.values())
        for r in range(4):
            rot={rotate(p,r):(b,0 if b=='Roost' else (s&~3)|((s+r)&3)) for p,(b,s) in cells.items()}
            assert len(rot)==len(cells)
            lo=rotate((-(w//2),0,0),r);hi=rotate((w//2,h-1,d-1),r)
            assert all(all(min(a,b)<=v<=max(a,b) for a,b,v in zip(lo,hi,p)) for p in rot)
            for p,(b,s) in rot.items():
                if b not in ('Bed','Door'): assert not s&4;continue
                q=sub(p,offset(b,s)) if s&4 else add(p,offset(b,s))
                assert rot[q]==(b,s^4),(name,r,p,b,s,q)
            orientations+=1
        rows.append((name,w,d,h,len(cells),cost))
        print(f'  {name}: {w}x{d}x{h}, {len(cells)} cells, {sum(cost.values())} objects, '+', '.join(f'{k}={v}' for k,v in sorted(cost.items())))
    check(orientations==24,'Six source-derived templates, 24 rotations, unique cells, bounds, paired furniture and material counts')
    return rows

def simulate(plans,rows):
    rng=random.Random(15015);count=0
    unlimited={'Meadow','Shale','Cedar','Planks','Sand','Pine','Blossom','Snow','Sunstone','Soil','Ice','Brick'}
    for plan,row in zip(plans,rows):
        _,_,w,d,cells=plan;_,_,_,h,_,cost=row
        for r in range(4):
            positions={rotate(p,r) for p in cells}
            footprint={rotate((x,y,z),r) for x in range(-(w//2),w//2+1) for z in range(d) for y in range(h)}
            support={rotate((x,-1,z),r) for x in range(-(w//2),w//2+1) for z in range(d)}
            assert positions<=footprint
            for _ in range(250):
                creative=rng.choice((False,True));stock={b:v+rng.randrange(4) for b,v in cost.items()}
                free=unlimited if creative else set();world={p:'solid' for p in support};actor=set();invalid=False
                fault=rng.choice(('ok','support','occupied','stock','player','animal','crop','bounds','water'))
                if fault=='support':world.pop(rng.choice(sorted(support)))
                elif fault=='occupied':world[rng.choice(sorted(footprint))]='chest'
                elif fault=='stock':
                    finite=list(sorted(set(cost)-free))
                    if finite:
                        b=rng.choice(finite);stock[b]=cost[b]-1
                    else:fault='ok'
                elif fault in ('player','animal','crop'):actor.add(rng.choice(sorted(footprint)))
                elif fault in ('bounds','water'):invalid=True
                original_stock=stock.copy();original_world=world.copy()
                valid=not invalid and support<=world.keys() and not (footprint&world.keys()) and not (footprint&actor) and all(b in free or stock[b]>=n for b,n in cost.items())
                assert valid==(fault=='ok')
                if valid:
                    for b,n in cost.items():
                        if b not in free:stock[b]-=n
                    for p in positions:world[p]='constructed'
                    assert all(stock[b]==original_stock[b]-(0 if b in free else n) for b,n in cost.items())
                    assert len(world)==len(original_world)+len(cells)
                    assert all(world[p]==v for p,v in original_world.items())
                else: assert stock==original_stock and world==original_world
                count+=1
    check(count==6000,'6,000 independent placement/stock scenarios (valid, obstructed, unsafe, unsupported and insufficient)')
    for direction in range(4):
        for second in (0,4):
            s=direction|second
            for color in range(5):
                next_style=(s&~(7<<4))|(color<<4)
                assert next_style&7==s and (next_style>>4)&7==color and 0<=next_style<=255
                assert offset('Bed',next_style)==offset('Bed',s)
    check(True,'40 direction/paired-half/fabric combinations fit original style byte')

def integration():
    s=source('Game.Building.cs');g=source('Game.cs');ui=source('Game.UI.cs');w=source('Workshop.cs');m=source('BuildingPlans.cs')
    build=s[s.index('bool BuildSelectedPlan'):s.index('static readonly string[] FabricNames')]
    check(build.index('BuildingError(')<build.index('TryTakePlanMaterials(')<build.index('valley.Set(')<build.index('terrain.Refresh(')<build.index('SaveNow()'),'Full preflight before debit/write, one terrain refresh and ordinary save')
    err=s[s.index('string BuildingError'):s.index('bool BuildSelectedPlan')]
    check(all(k in err for k in ('Valley.Inside','Valley.LakeAt','BuildingPlans.Support','Block.Air','plots','animals','PlanTouches(bounds,wyrm','guardians','player.CanPlace','valley.CanRemove','HasPlanMaterials')),'World bounds, water, ground, empty volume, actors, plots and material guards')
    check('if (!HasPlanMaterials(costs)) return false;' in w and w.index('if (!HasPlanMaterials(costs)) return false;')<w.index('stock[i]-=costs[i]'),'No material debit before complete batch validation')
    check('if (planPreview)\n            {\n                BuildingInput();' in g and g.index('BuildingInput();')<g.index('if (Edit(Input.GetMouseButton(0)))'),'Preview intercepts ordinary block interactions')
    check(all(t in s for t in ('Input.GetMouseButtonDown(1) && !planLocked','planError==null) { planLocked=true','planLocked && planOrigin.HasValue && !waitForRelease','Input.GetKeyDown(KeyCode.Return)','BuildSelectedPlan(planOrigin.Value,planRotation)')),'Lock, release and explicit confirmation input routes')
    check('CancelBuildingPreview();\n            measureStart=null' in g and 'void Pause()\n        {\n            CancelBuildingPreview();' in g,'World switch and pause clear pending plans')
    check(all(t in ui for t in ('MenuAction.BuildingSelect','MenuAction.BuildingPreview','DrawBuildingCatalog();','DrawBuildingHud();','ReleaseBuilding();')),'Catalog, menu routing, preview HUD and resource cleanup')
    check('if (mode==ScreenMode.Playing && planPreview) { DrawBuildingGuide(); return; }' in source('Game.Tools.cs') and s.count('Graphics.RenderMesh(')==1,'Single ghost mesh draw integrated in existing guide path')
    check('int FabricMask=7<<4' in m and '54+BuildingPlans.Fabric(style)' in source('ChunkMesh.Home.cs') and 'next|Valley.Second' in s,'Color reuses atlas and style byte, both bed halves updated')
    check('VALCRAFT BUILDING CHECK PASSED' in source('Game.CheckBuilding.cs') and '-valcraftBuildingCheck' in (ROOT/'TEST-BUILDING.ps1').read_text(),'Unity recipe and launcher present (not executed)')
    assets=ROOT/'Assets';guids=[]
    for p in assets.rglob('*.meta'):
        match=re.search(r'^guid: ([0-9a-f]{32})$',p.read_text(),re.M)
        assert match,p;guids.append(match.group(1))
    check(len(guids)==len(set(guids)) and all((Path(str(p)+'.meta')).exists() for p in (SRC/'BuildingPlans.cs',SRC/'Game.Building.cs',SRC/'Game.CheckBuilding.cs',assets/'Resources/PlanGuide.shader')),'Unique Unity metadata and new assets paired')

if __name__=='__main__':
    if len(sys.argv)>1:compare_base(sys.argv[1])
    integration();plans=catalog();rows=geometry(plans);simulate(plans,rows)
    print('LIMITATION: source and Python reference checks only. C# and Unity were not executed.')
