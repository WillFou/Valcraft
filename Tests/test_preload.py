"""Exercise the actual Unity terrain pipeline with CPU-only Unity value/mesh doubles."""
from pathlib import Path
import tempfile, subprocess, sys
tests=Path(__file__).resolve().parent
src=tests.parent/'Assets'/'Valcraft'
with tempfile.TemporaryDirectory() as folder:
    tmp=Path(folder)
    for name in ['Valley*','ChunkMesh*','TerrainGeometry','Horizon*','Palette','Labyrinth','LightBands','Winter']:
        for f in src.glob(name+'.cs'): (tmp/f.name).write_bytes(f.read_bytes())
    for f in (tests/'Preload').glob('*.cs'): (tmp/f.name).write_bytes(f.read_bytes())
    types=(tests/'Relief/Compatibility.cs').read_text()
    for ty in ['Vector2Int','Vector3','Vector3Int']:
        types=types.replace('readonly struct '+ty+'\n','readonly partial struct '+ty+'\n')
    types=types.replace('readonly struct Vector3Int :','readonly partial struct Vector3Int :')
    (tmp/'Math.cs').write_text(types)
    g=(tests/'Horizon/Graphics.cs').read_text()
    g=g.replace('class Mesh : Object','partial class Mesh : Object').replace('struct Color\n','partial struct Color\n')
    g=g.replace('            if (vertices.Count%4','            TestThread.Assert();\n            if (vertices.Count%4')
    (tmp/'Graphics.cs').write_text(g)
    (tmp/'Test.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
      <TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType><LangVersion>9</LangVersion>
      <NuGetAudit>false</NuGetAudit><NoWarn>CS0649</NoWarn></PropertyGroup></Project>''')
    subprocess.run(['dotnet','run','--configuration','Release','--',*sys.argv[1:]],cwd=tmp,check=True)

