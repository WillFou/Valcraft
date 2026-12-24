"""Portable geometry probe. Requires Python 3 and g++/clang++.
Transposes the integer maze and stamping functions to C++17 in a temporary directory.
This is a model, not a Unity or C# build. No project files are modified.
"""
import re, shutil, subprocess, tempfile
from pathlib import Path
src=Path(__file__).resolve().parent/'Assets'/'Valcraft'
def read(file): return (src/file).read_text(encoding="utf-8-sig")
def between(text,start,end):
    begin=text.index(start)
    return text[begin:text.index(end,begin)]
compiler=shutil.which("g++") or shutil.which("clang++")
if not compiler: raise SystemExit("Install g++ or clang++ for this optional model.")
maze=between(read("Labyrinth.cs"),"public const int Side=","\n    }")
maze=maze.replace("public const int","static constexpr int").replace("public ","").replace("readonly ","")
maze=re.sub(r"(?:int\[\]|var) (\w+)=new (int|bool)\[(\w+)\];",r"std::array<\2,\3> \1{};",maze)
maze=re.sub(r"=> ([^;]+);",r"{return \1;}",maze)
maze=maze.replace("uint ","uint32_t ").replace("(uint)","(uint32_t)").replace("unchecked(","(")
route=read("Valley.Route.cs")
stamp=between(route,"void StampTown(","public bool IsLocked")
stamp=stamp.replace("public static Block Rune(int i) =>","static Block Rune(int i) {return").replace("Block.Amethyst;","Block.Amethyst;}")
stamp=stamp.replace("Block.","Block::").replace("Block[] blocks","std::array<Block,12>& blocks").replace("var maze=","auto& maze=").replace("Labyrinth.","Labyrinth::")
enum=between(read("Valley.cs"),"public enum Block : byte","[Serializable]").replace("public enum Block : byte","enum class Block : uint8_t").strip()
door=between(route,"            for (int j=1;j<=3;j++)\n            for (int i=-1","        }\n        void Unseal")
door=door.replace("Unseal(t+new Vector3Int(","unseal(").replace("));",");")
cpp=r'''
#include <algorithm>
#include <array>
#include <cstdlib>
#include <cstdint>
#include <iostream>
#include <set>
#include <string>
#include <queue>
#include <limits>
#include <cassert>
using std::cout;
int Abs(int n){return std::abs(n);}
int Max(int x,int y){return std::max(x,y);}
''' + enum + ';\nstruct Labyrinth {\n'+maze+r'''
};
struct Haven {Labyrinth maze{1}; int style=0;};
Haven Havens[3];
''' + stamp + r'''
uint32_t hash2(uint32_t x, uint32_t z) {
    uint32_t h=x*374761393u+z*668265263u;
    h=(h^(h>>13))*1274126177u;
    return (h^(h>>16))&0x7fffffffu;
}
int detail(int s,int x,int z,int salt) {
    return int(hash2(uint32_t(x)^hash2(s,salt),uint32_t(z)^hash2(salt,s)));
}
using Column=std::array<Block,12>;
Column grid[26][27];
Column& cell(int x,int z){ assert(x>=-10&&x<=15&&z>=-11&&z<=15); return grid[x+10][z+11];}
void unseal(int x,int y,int z){cell(x,z).at(y)=Block::Air;}
void explore(bool solved) {
    bool seen[26][27]={};
    std::queue<std::pair<int,int>> q;
    q.push({0,-11});
    while (!q.empty()) {
        auto [x,z]=q.front(); q.pop();
        if(x< -10||x>15||z< -11||z>15||seen[x+10][z+11]) continue;
        auto& c=cell(x,z);
        if(c[1]!=Block::Air||c[2]!=Block::Air)continue;
        seen[x+10][z+11]=true;
        q.push({x+1,z});q.push({x-1,z});q.push({x,z+1});q.push({x,z-1});
    }
    for(int k=0;k<25;k++) assert(seen[11+Labyrinth::X(k)][11+Labyrinth::Z(k)]);
    assert(seen[10][23]==solved && seen[22][11]==solved);
}
int main() {
    std::set<std::string> designs,permutations;
    std::set<int> styles;
    int total=0;
    for(int n=-4;n<10000;n++) {
        int seed=n==-4?std::numeric_limits<int>::min():n==-3?std::numeric_limits<int>::max():n==-2?26021:n==-1?-1:n+1;
        int sx=96+detail(seed,0,0,1)%73-36,sz=48+detail(seed,0,0,2)%73-36;
        for(int id=0;id<3;id++) {
            int sign=id==1?-1:1;
            int x=sx+(id==0?detail(seed,id,0,86)%31-15:sign*135+detail(seed,id,0,86)%13-6);
            int z=sz+(id==0?56:-70)+detail(seed,id,1,86)%15-7;
            auto& v=Havens[id];
            int key=detail(seed,x,z,87);
            v.maze=Labyrinth(key);
            v.style=detail(seed,x,z,88)%12;
            styles.insert(v.style);
            auto& m=v.maze;
            auto replay=Labyrinth(key);
            assert(replay.edges==m.edges&&replay.Stones==m.Stones&&replay.Order==m.Order);
            std::string signature,order;
            int paths=0;
            for(int e:m.edges) {
                signature+=std::to_string(e)+",";
                for(int j=0;j<25;j++) if(e&(1<<j))paths++;
            }
            assert(paths==48);
            designs.insert(signature);
            for(int i=0;i<3;i++) {
                int r=m.Order[i];
                assert(r>=0&&r<3&&order.find(char('0'+r))==std::string::npos);
                order+=char('0'+r);
                assert(m.Advance(i,r)==i+1);
                assert(m.Advance(i,(r+1)%3)==0);
            }
            assert(m.Advance(3,0)==3);
            permutations.insert(order);
            for(int a=-10;a<=15;a++) for(int b=-11;b<=15;b++) {
                auto& c=cell(a,b); c.fill(Block::Air); c[0]=Block::Meadow; StampMaze(id,a,b,c,0);
            }
            for(int i=0;i<3;i++) {
                int r=m.Stones[i];
                assert(cell(Labyrinth::X(r),Labyrinth::Z(r))[1]==Rune(i));
            }
            assert(cell(0,13)[1]==Block::Chest&&cell(13,0)[1]==Block::Chest);
            explore(false);
''' + door + r'''
            explore(true);
            for(int sign2: {-1,1}) {
                Column town{};
                StampTown(id,sign2*3,-2,town,0);
                assert(town[0]==Block::Pavers && town[1]==Block::Air && town[2]==Block::Air);
            }
            for(int j=0;j<4;j++) {
                Column home{};
                StampTown(id,j%2==0?5:-5,(j<2?-1:1)*(6+(v.style+j)%3),home,0);
                assert(home[0]==Block::Parquet&&home[1]==Block::Air&&home[2]==Block::Air);
            }
            total++;
        }
    }
    assert(permutations.size()==6 && styles.size()==12);
    cout<<"PASS model: 10004 seeds, "<<total<<" temples, "<<designs.size()<<" distinct maze layouts, "
        <<permutations.size()<<" rune orders, "<<styles.size()<<" village plan values.\n";
    cout<<"PASS model: 25 rooms connected, 24 links, doors sealed then reachable, repeatability, wrong input reset, 2 NPC spots and 4 building doors per test.\n";
}
'''
with tempfile.TemporaryDirectory() as d:
    code=Path(d)/'probe.cpp'
    code.write_text(cpp,encoding='utf-8')
    exe=Path(d)/'probe.exe'
    subprocess.run([compiler,'-std=c++17','-O2','-Wall','-Wextra',str(code),'-o',str(exe)],check=True)
    subprocess.run([str(exe)],check=True)
