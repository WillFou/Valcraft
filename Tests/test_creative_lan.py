"""Compile server edit logic with real terrain and raycast, using an overhead test camera."""
from pathlib import Path
import tempfile, subprocess, re
tests=Path(__file__).resolve().parent
src=tests.parent/'Assets'/'Valcraft'
def read(p): return p.read_text(encoding="utf-8-sig")
def fragment(name,pattern):
    return re.search(pattern,read(src/(name+'.cs')),re.S)[0]
with tempfile.TemporaryDirectory() as folder:
    tmp=Path(folder)
    for f in [*src.glob('Valley*.cs'),src/'Workshop.cs',src/'Labyrinth.cs',src/'Winter.cs',src/'LanTransport.cs',tests/'CreativeLanTests.cs']:
        (tmp/f.name).write_bytes(f.read_bytes())
    math=read(tests/'Relief/Compatibility.cs')
    math=re.sub(r'    static class (Explorer|Workshop).*?\n','',math)
    math=math.replace('public readonly struct Vector3','public struct Vector3').replace('public readonly int x,y,z;', 'public int x,y,z;').replace('public readonly float x,y,z;','public float x,y,z;')
    for struct,typ in [('Vector3','float'),('Vector3Int','int')]:
        key='public struct '+struct+(' ' if struct=='Vector3Int' else '\n')
        pos=math.index('{',math.index(key))+1
        math=math[:pos]+f"""
        public {typ} this[int i] {{
          get=>i==0?x:i==1?y:z;
          set{{if(i==0)x=value;else if(i==1)y=value;else z=value;}}
        }}
        """+math[pos:]
    math=math.replace('public Vector3Int(int x','''public static Vector3Int FloorToInt(Vector3 v)=>new((int)MathF.Floor(v.x),(int)MathF.Floor(v.y),(int)MathF.Floor(v.z));
        public static Vector3Int Min(Vector3Int a,Vector3Int b)=>new(Math.Min(a.x,b.x),Math.Min(a.y,b.y),Math.Min(a.z,b.z));
        public static Vector3Int Max(Vector3Int a,Vector3Int b)=>new(Math.Max(a.x,b.x),Math.Max(a.y,b.y),Math.Max(a.z,b.z));
        public Vector3Int(int x''').replace('public Vector3(float x','''public static readonly Vector3 up=new(0,1,0), forward=new(0,0,1);
        public Vector3(float x''')
    (tmp/'Math.cs').write_text(math)
    parts=[fragment('Explorer',r'public const float Eye=.*?;'),fragment('Explorer',r'public const int Slots=[^;]+;'),
       fragment('Explorer',r'public bool CanPlace\(.*?\n        \}'),fragment('Explorer',r'public bool Cast\(.*?\n        \}')]
    game=[fragment('Game.Coop',r'static bool CoopMaterial\(.*?;'),
          fragment('Game.Tools',r'static bool Harvestable\(.*?\n        \}'),
          fragment('Game.Tools',r'void PlanArea\(Tool.*?\n        \}'),
          fragment('Game.Lan',r'static bool LanMaterial\(.*?(?=        void PublishLanSnapshot\()')]
    (tmp/'Logic.cs').write_text('using UnityEngine; using static UnityEngine.Mathf; namespace Valcraft { public partial class Explorer {'+'\n'.join(parts)+'} public sealed partial class Game {'+'\n'.join(game)+'} }')
    (tmp/'Tests.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
      <TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType><LangVersion>9</LangVersion>
      <NuGetAudit>false</NuGetAudit></PropertyGroup></Project>''')
    subprocess.run(['dotnet','run','--configuration','Release'],cwd=tmp,check=True)
