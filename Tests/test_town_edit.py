"""Run settlement edit transactions in both solo modes with .NET 8, outside Unity."""
import re
import subprocess
import tempfile
from pathlib import Path

tests=Path(__file__).resolve().parent
src=tests.parent/'Assets'/'Valcraft'

def fragment(unit,pattern):
    code=(src/(unit+'.cs')).read_text(encoding="utf-8-sig")
    match=re.search(pattern,code,re.S)
    if not match:
        raise ValueError(f"{unit}: missing {pattern}")
    return match[0]

with tempfile.TemporaryDirectory() as folder:
    tmp=Path(folder)
    for f in [*src.glob('Valley*.cs'),src/'Workshop.cs',src/'Labyrinth.cs',src/'Winter.cs',
              src/'MachineGrid.cs',tests/'TownEditing.cs']:
        (tmp/f.name).write_bytes(f.read_bytes())
    # Use the real machine grid. Keep only the vector and terrain math substitutes.
    math=(tests/'Relief/Compatibility.cs').read_text(encoding="utf-8-sig")
    math='using System;\n'+math[math.index('namespace UnityEngine'):]
    math=math.replace('public float sqrMagnitude','public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z; public float sqrMagnitude')
    math=math.replace('public Vector3Int(int x','''public static Vector3Int Min(Vector3Int a,Vector3Int b)=>new(Math.Min(a.x,b.x),Math.Min(a.y,b.y),Math.Min(a.z,b.z));
        public static Vector3Int Max(Vector3Int a,Vector3Int b)=>new(Math.Max(a.x,b.x),Math.Max(a.y,b.y),Math.Max(a.z,b.z));
        public Vector3Int(int x''')
    (tmp/'Math.cs').write_text(math)
    hero=[fragment('Explorer',p) for p in (r'public const float Eye=.*?;',r'public const int Slots=[^;]+;',
          r'public Block Selected.*?;',r'public bool CanPlace\(.*?\n        \}',r'public void CheckSelection\(\).*?\n        \}')]
    methods=[fragment('Game.Towns',r'const string TownProtection=.*?\n        \}'),
             fragment('Game',r'bool Edit\(bool breaking\).*?\n        \}'),
             fragment('Game.Tools',r'static bool Harvestable\(.*?\n        \}'),
             fragment('Game.Tools',r'void PlanArea\(Tool.*?\n        \}'),
             fragment('Game.Tools',r'string AreaError\(\).*?\n        \}'),
             fragment('Game.Tools',r'bool ApplyArea\(\).*?\n        \}')]
    (tmp/'Game.cs').write_text('using UnityEngine; using static UnityEngine.Mathf; namespace Valcraft { public partial class Explorer { '+
        '\n'.join(hero)+' } public sealed partial class Game {'+'\n'.join(methods)+'} }',encoding='utf-8')
    (tmp/'Tests.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
      <TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType><LangVersion>9</LangVersion>
      <NuGetAudit>false</NuGetAudit></PropertyGroup></Project>''')
    subprocess.run(['dotnet','run','--configuration','Release'],cwd=tmp,check=True)
