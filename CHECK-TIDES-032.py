"""Portable probes for the Unity sources. Python 3 and a C++17 compiler.
Only the named methods are transposed. Noise is a bounded test input, not PerlinNoise.
No Unity objects, shaders or real transport are run here.
"""
import re, shutil, subprocess, tempfile
from pathlib import Path
src=Path(__file__).resolve().parent/'Assets'/'Valcraft'
def read(n):return (src/(n+'.cs')).read_text(encoding="utf-8-sig")
def between(n,begin,end):
    s=read(n)
    start=s.index(begin)
    return s[start:s.index(end,start)]
def subst(s,fixes):
    for a,b in fixes:
        if a not in s: raise AssertionError(a)
        s=s.replace(a,b)
    return s
compiler=shutil.which("g++") or shutil.which("clang++")
if not compiler: raise SystemExit("Install g++ or clang++ for the optional probe.")
block=between('Valley','public enum Block','[Serializable]').replace('public enum Block : byte','enum class Block : uint8_t')
regions=between('Valley.Biomes','void PlaceRegions()','public int Region(')
mix=between('Valley','public static int Hash','public Valley(').replace('public static','static').replace('unchecked','').replace('uint','uint32_t')
detail=between('Valley.Generation','public int Detail','float N(').replace('public ','')
ocean=between('Valley.Ocean','void PlanOcean()','public int WreckAt')
ocean=subst(regions+ocean,[
    ('new Vector2Int(','Vector2Int('),('new Vector3Int(','Vector3Int('),('int.MaxValue','INT_MAX'),
    ('var p=','auto p='),('var wreck=','auto wreck='),('foreach (var center in Centers)','for (auto center : Centers)'),
    ('foreach (var wreck in Wrecks)','for (auto wreck : Wrecks)'),('Centers.Length','5'),('Wrecks.Length','3'),
    ('(p-center).sqrMagnitude','sqr(p,center)'),('Block[] data','Col& data'),('Block.','Block::'),
    ('bool OceanZone(int x,int z) =>','bool OceanZone(int x,int z) { return'),('Abs(z-Bay.y)<=117;','Abs(z-Bay.y)<=117; }')])
mech=between('MachineGrid','public void Resolve()','\n    }\n}')
mech=subst(mech,[('public ',''),('var pending=new Queue<Device>();','std::queue<Device*> pending;'),
    ('foreach (var d in pieces)','for (auto d : pieces)'),('pending.Enqueue','pending.push'),('pending.Count','pending.size()'),
    ('var source=pending.Dequeue();','auto source=pending.front(); pending.pop();'),('var next=','auto next='),
    ('Valley.Facing','Facing'),('Mechanism.','Mechanism::'),('Vector3.Dot','Dot'),('Vector3 view','Vector3Int view'),
    ('Device Track(Device from,Device previous','Device* Track(Device* from,Device* previous'),('Device best','Device* best'),
    ('null','nullptr'),('d.','d->'),('next.','next->'),('source.','source->'),('from.','from->')])
trade=between('Workshop','public int Transfer(','public bool Owns(')
trade=subst(trade,[('public ',''),('Chest chest','Chest* chest'),('chest==null','chest==nullptr'),('Block.','Block::'),
    ('int[] source','auto& source'),('int[] destination','auto& destination'),('chest.stock','chest->stock'),('Math.Min','Min')])
program=r'''
#include <algorithm>
#include <array>
#include <cassert>
#include <cmath>
#include <climits>
#include <cstdint>
#include <iostream>
#include <map>
#include <queue>
#include <set>
#include <vector>
#include <random>
using std::cout;
struct Vector2Int { int x,y; Vector2Int(int a=0,int b=0):x(a),y(b){} };
struct Vector3Int {
 int x,y,z;
 Vector3Int(int a=0,int b=0,int c=0):x(a),y(b),z(c){}
 Vector3Int operator+(Vector3Int r) const {return {x+r.x,y+r.y,z+r.z};}
};
int sqr(Vector2Int p,Vector2Int q){int a=p.x-q.x,b=p.y-q.y;return a*a+b*b;}
int Abs(int n){return std::abs(n);}
int Min(int a,int b){return std::min(a,b);}
int Max(int a,int b){return std::max(a,b);}
float Sin(float a){return std::sin(a);}
float Cos(float a){return std::cos(a);}
float Sqrt(float a){return std::sqrt(a);}
int RoundToInt(float a){return int(std::nearbyint(a));}
float Lerp(float a,float b,float t){return a+(b-a)*t;}
float SmoothStep(float a,float b,float t){t=std::clamp(t,0.f,1.f);return Lerp(a,b,t*t*(3-2*t));}
int Radius(int x,int z,Vector3Int p){return Max(Abs(x-p.x),Abs(z-p.z));}
const float PI=3.14159265f;
''' + block + ';\n' +mix+r'''
using Col=std::array<Block,160>;
int Seed,shiftX,shiftZ,saltX[100],saltZ[100];
Vector2Int Centers[5],Bay;
Vector3Int Wrecks[3];
float phase,testNoise;
float N(int,int,float,int){return testNoise;}
''' + detail + ocean +r'''
enum class Mechanism {None,Lever,Gear,Gate,Lift,Rail};
struct Device {Vector3Int cell;Mechanism kind;bool on=false,open=false,powered=false;};
Vector3Int Facing(int i){static Vector3Int dirs[]={{0,0,1},{1,0,0},{0,0,-1},{-1,0,0}};return dirs[i];}
float Dot(Vector3Int a,Vector3Int b){return a.x*b.x+a.z*b.z;}
std::vector<Device*> pieces;
Device* At(Vector3Int p){if(p.x<0||p.x>=16||p.z<0||p.z>=8)return nullptr;return pieces.at(p.x+16*p.z);}
''' +mech+r'''
constexpr int Capacity=9999;
using Stock=std::array<int,50>;
struct Chest {Stock stock{};};
Stock stock{};
''' +trade+r'''
int main(){
 std::set<std::pair<int,int>> ports;
 std::set<std::array<int,6>> fleets;
 int reef=0;
 for(int k=0;k<10004;k++){
   Seed=k==0?INT_MIN:k==1?INT_MAX:k==2?-1:k==3?32021:k-3;
   for(int i=0;i<100;i++){saltX[i]=Hash(Seed,i);saltZ[i]=Hash(i,Seed);}
   PlaceRegions();PlanOcean();
   ports.insert({Bay.x,Bay.y});
   fleets.insert({Wrecks[0].x,Wrecks[0].z,Wrecks[1].x,Wrecks[1].z,Wrecks[2].x,Wrecks[2].z});
   assert(Bay.x-117>=-928 && Bay.x+117<1120 && Bay.y-117>=-928 && Bay.y+117<1120);
   for(auto center:Centers)assert(sqr(center,Bay)>260*260);
   testNoise=k%2==0?-.6f:.6f;
   for(int dx=-74;dx<=-65;dx++){
     int x=Bay.x+dx,z=Bay.y,h=RoundToInt(OceanHeight(x,z,24));
     Col col{};StampOcean(x,z,h,col,0);
     assert(h<16 && col[18]==Block::Air && col[19]==Block::Air);
     if(dx<=-72)assert(col[17]==Block::Planks);
     else assert(col[16]==Block::Air && col[17]==Block::Air);
   }
   for(int i=0;i<3;i++){
     auto p=Wrecks[i];assert(p.y==9);
     for(int j=0;j<i;j++)assert(sqr({p.x,p.z},{Wrecks[j].x,Wrecks[j].z})>2500);
     Col col{};int h=RoundToInt(OceanHeight(p.x,p.z,24));
     StampOcean(p.x,p.z,h,col,0);
     assert(h==6 && col[8]==Block::Planks && col[9]==Block::Chest);
     for(int y=10;y<=19;y++)assert(col[y]==Block::Air);
     if(k<80){
       int chests=0;
       for(int x=p.x-10;x<=p.x+10;x++)for(int z=p.z-10;z<=p.z+10;z++){
         Col side{};StampOcean(x,z,6,side,0);
         for(int y=6;y<160;y++){chests+=side[y]==Block::Chest;if(y>=16)assert(side[y]==Block::Air);}
       }
       assert(chests==1);
     }
   }
   if(k<16){
    testNoise=.13f;
    for(int x=Bay.x-78;x<=Bay.x+78;x++)for(int z=Bay.y-78;z<=Bay.y+78;z++){
      int h=RoundToInt(OceanHeight(x,z,24));
      Col column{};StampOcean(x,z,h,column,0);
      for(int y=0;y<160;y++)if(column[y]==Block::CoralStone || column[y]==Block::GlowCap){assert(y>h&&y<15);reef++;}
    }
   }
 }
 assert(ports.size()>=30 && fleets.size()>9000 && reef>100);
 cout<<"PASS model: 10004 seeds, 30012 wrecks, "<<ports.size()<<" pier positions, "<<fleets.size()<<" distinct ship arrangements.\\n";
 cout<<"PASS model: 240 full hulls, 16 synthetic reef passes, waterline and clearance.\\n";
 std::mt19937 rand(32);Device nodes[128];
 for(int i=0;i<128;i++){nodes[i].cell={i%16,0,i/16};pieces.push_back(&nodes[i]);}
 for(int trial=0;trial<10000;trial++){
  bool expected[128]={};
  for(int j=0;j<128;j++){
    auto& d=nodes[j]; d.kind=Mechanism(1+rand()%5);d.on=rand()%2;d.powered=rand()%2;
    if(trial==0){d.kind=j==0?Mechanism::Lever:Mechanism::Gear;d.on=true;}
    expected[j]=d.kind==Mechanism::Lever && d.on;
  }
  Resolve();
  bool changed=true;
  while(changed){
   changed=false;
   for(int j=0;j<128;j++)if(!expected[j] && nodes[j].kind!=Mechanism::Lever){
    for(int i=0;i<4;i++){
     auto q=At(nodes[j].cell+Facing(i));
     if(q && expected[q-nodes] && (q->kind==Mechanism::Lever || q->kind==Mechanism::Gear)){
      expected[j]=true;changed=true;break;
     }
    }
   }
  }
  for(int j=0;j<128;j++)assert(expected[j]==nodes[j].powered);
 }
 for(auto d:pieces)d->kind=Mechanism::Rail;
 assert(Track(&nodes[17],&nodes[16],{1,0,0})==&nodes[18]);
 nodes[18].kind=Mechanism::None;nodes[1].kind=Mechanism::None;
 assert(Track(&nodes[17],&nodes[16],{-1,0,0})==&nodes[33]);
 nodes[33].kind=Mechanism::Gear;assert(!Track(&nodes[17],&nodes[16],{0,0,1}));
 cout<<"PASS model: 10000 circuits x 128 cells vs independent fixed point, rail junction, turn and terminus.\\n";
 Chest box;int slot=int(Block::Diamond);int host=0,guest=0;box.stock[slot]=1;
 for(int k=0;k<100000;k++){
   int& bag=(rand()%2?host:guest);
   stock[slot]=bag;
   Transfer(&box,Block::Diamond,rand()%2,false);
   bag=stock[slot];
   assert(host+guest+box.stock[slot]==1 && host>=0 && guest>=0 && box.stock[slot]>=0);
 }
 stock[slot]=9999;box.stock[slot]=1;
 assert(!Transfer(&box,Block::Diamond,false,false) && box.stock[slot]==1);
 cout<<"PASS model: 100000 serialized transfers, one shared gem conserved; full bag refused.\\n";
}
'''
with tempfile.TemporaryDirectory() as d:
    code=Path(d)/'probe.cpp'
    code.write_text(program.replace('\\\\n','\\n'))
    exe=Path(d)/'probe.exe'
    subprocess.run([compiler,'-std=c++17','-O2','-fwrapv','-D_GLIBCXX_ASSERTIONS',str(code),'-o',str(exe)],check=True)
    subprocess.run([str(exe)],check=True)
