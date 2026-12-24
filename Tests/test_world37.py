"""With .NET 8, test a 0.37 file using one argument or migrate a 0.36 file to an empty folder using two."""
import re, subprocess, sys, tempfile
from pathlib import Path
tests=Path(__file__).resolve().parent
src=tests.parent/'Assets'/'Valcraft'
args=[str(Path(f).resolve()) for f in sys.argv[1:]]
with tempfile.TemporaryDirectory() as folder:
    tmp=Path(folder)
    for f in [*src.glob('Valley*.cs'),*(src/(n+'.cs') for n in ('Workshop','LocalSave','WorldAtlas','Waypoint','QuickSlots','Labyrinth','Winter')), tests/'GrandMonde/Test.cs']:
        (tmp/f.name).write_bytes(f.read_bytes())
    math=(tests/'Relief/Compatibility.cs').read_text(encoding="utf-8-sig")
    math=re.sub(r'    static class Workshop.*?\n','',math)
    math=math.replace('public readonly struct Vector3','public struct Vector3').replace('public readonly int x,y,z;', 'public int x,y,z;').replace('public readonly float x,y,z;','public float x,y,z;')
    # Use the actual movement and collision methods at cruise height.
    math=math.replace('public static readonly Vector3 one=', 'public static readonly Vector3 up=new(0,1,0),one=')
    math=math.replace('sealed class NoMachines {','sealed class NoMachines { public bool Blocks(UnityEngine.Vector3Int p)=>false;')
    math=math.replace('static class Explorer {', 'partial class Explorer {')
    math=math.replace('sealed class NoMachines','internal sealed class NoMachines').replace('NoMachines Devices =>','internal NoMachines Devices =>')
    math=math.replace('public float sqrMagnitude','public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z; public float sqrMagnitude')
    explorer=(src/'Explorer.cs').read_text(encoding="utf-8-sig")
    parts=[re.search(pattern,explorer,re.S)[0] for pattern in
           (r'public const float Eye=.*?;',r'public bool Blocked\(.*?\n        \}',r'bool Move\(.*?\n        \}')]
    (tmp/'Pilot.cs').write_text("""using UnityEngine; using static UnityEngine.Mathf;
namespace Valcraft {
  partial class Explorer {
    Valley world;
    float fall=0;
    internal Progress State=new();
    public Explorer(Valley valley){world=valley;}
    public bool Glide(Vector3 delta)=>Move(delta);
""" + '\n'.join(parts)+'}}')
    (tmp/'Math.cs').write_text(math)
    (tmp/'Checks.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
      <TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType><LangVersion>9</LangVersion>
      <NuGetAudit>false</NuGetAudit><NoWarn>CS0649</NoWarn></PropertyGroup></Project>''')
    subprocess.run(['dotnet','run','--configuration','Release','--',*args],cwd=tmp,check=True)
