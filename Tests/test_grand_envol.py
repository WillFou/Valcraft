"""Measure the actual player movement, celestial power and HUD in a collision-free .NET trial."""
import re, subprocess, tempfile
from pathlib import Path
tests=Path(__file__).resolve().parent
src=tests.parent/'Assets'/'Valcraft'

def read(n):return (src/(n+'.cs')).read_text(encoding="utf-8-sig")
def grab(n,pattern):
 m=re.search(pattern,read(n),re.S)
 if not m:raise Exception(n+': '+pattern)
 return m[0]
def extract(n,pattern):return grab(n,pattern+r'.*?\n        \}')
math=(src.parent.parent/'Tests'/'Relief'/'Compatibility.cs').read_text(encoding="utf-8-sig")
math='using System;\nnamespace UnityEngine'+math.split('namespace UnityEngine',1)[1]
math=math.replace('public readonly struct Vector3','public struct Vector3').replace('public readonly float x,y,z;', 'public float x,y,z;').replace('public readonly int x,y,z;', 'public int x,y,z;')
math=math.replace('public static readonly Vector3 one=', '''public static readonly Vector3 zero=new(), up=new(0,1,0), right=new(1,0,0),forward=new(0,0,1);
        public float magnitude=> MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized=>magnitude>0?this*(1/magnitude):zero;
        public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude;
        public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
        public static Vector3 MoveTowards(Vector3 a, Vector3 b,float f)=>throw new Exception("ice");
        public static readonly Vector3 one=''')
math=math.replace('public static int RoundToInt', '''public static int CeilToInt(float n)=>(int)MathF.Ceiling(n);
        public static float MoveTowards(float a,float b,float d)=>a+Math.Clamp(b-a,-d,d);
        public static int RoundToInt''')
math=math.replace('public struct Vector3Int :', '''public struct Quaternion{
 float yaw;
 public static Quaternion Euler(float a,float b,float c)=>new Quaternion{yaw=b*MathF.PI/180};
 public static Vector3 operator*(Quaternion q,Vector3 v)=>new(v.x*MathF.Cos(q.yaw)+v.z*MathF.Sin(q.yaw),v.y,v.z*MathF.Cos(q.yaw)-v.x*MathF.Sin(q.yaw));
 }
 public struct Vector3Int :''')
math=math.replace('public int x,y,z;', 'public int x,y,z; public static Vector3Int FloorToInt(Vector3 v)=>new((int)MathF.Floor(v.x),(int)MathF.Floor(v.y),(int)MathF.Floor(v.z));')

k='Game.Kingdom'
parts=[extract(k,'void UsePower\\('),extract('Game.Celestial','bool CelestialGift\\('),extract(k,'void AdvanceKingdom\\('),
 grab(k,r'static readonly string\[\] Powers=.*?;'),grab('Game.Regions',r'static readonly int\[\] Affinities=.*?;')]
parts.extend([grab(k,r'const int EternalBreed=.*?;'),grab(k,r'bool followingCart;'),grab(k,r'bool GrandFlightActive=>.*?;'),extract(k,r'void GrandFlightHud\('),grab('Game.Escort',r'bool EscortGustInput=>.*?;'),extract('Game.Escort',r'bool EscortBreath\(')])

code='''using UnityEngine;
using static UnityEngine.Mathf; using System;
namespace Valcraft {
'''+grab('Valley',r'public enum Block[^}]+\}')+grab('Game.Dragon',r'public sealed class Dragon\s*\{.*?\n    \}')+grab('Winter',r'internal static class Glide.*?\n    \}')+'''
public class Explorer {
'''+extract('Explorer',r'public void Step\(')+'''
'''+grab('Explorer',r'double windRemaining;.*?public float HorizontalSpeed [^}]*\}')+'''
public float fall;public bool gliding,Grounded; public Vector3 glideVelocity;
public bool OnLadder=>false;public bool Swimming=>false;
public State State=new();public Valley world=new();
public bool Blocked(Vector3 p)=>false;
bool Move(Vector3 p,bool walk=false){State.feet+=p;return true;}
}
public partial class Game {
'''+'\n'.join(parts)+'''
}
public class TrailData{public int relics;'''+grab('SourceTrail',r'public bool Claimed.*?;')+'''}
'''+grab('DragonHabitat',r'internal enum HavenGift.*?\}')+'''
internal class DragonHabitat{'''+grab('DragonHabitat',r'public static float Recharge.*?;')+'''}
}'''
with tempfile.TemporaryDirectory() as folder:
    dst=Path(folder)
    (dst/'Math.cs').write_text(math,encoding='utf-8')
    (dst/'GrandEnvolTests.cs').write_bytes((tests/'GrandEnvolTests.cs').read_bytes())
    (dst/'Simulated.cs').write_text(code,encoding='utf-8')
    (dst/'DragonBond.cs').write_bytes((src/'DragonBond.cs').read_bytes())
    (dst/'Flight.csproj').write_text("""<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType><LangVersion>9</LangVersion><NuGetAudit>false</NuGetAudit><NoWarn>CS0649;CS0169;CS0414</NoWarn></PropertyGroup></Project>""")
    subprocess.run(['dotnet','run','--configuration','Release'],cwd=dst,check=True)
