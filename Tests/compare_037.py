"""Run python Tests/compare_037.py path-to-0.37 for an old/new layout comparison."""
from pathlib import Path
import shutil, subprocess, sys, tempfile
prog=r'''using System;
using UnityEngine;
using Valcraft;
using System.Collections.Generic;
class Program {
static void Main(){
var a=new Valley(seed:1683533928);var cells=new HashSet<(int x,int z)>();
for(int i=-928;i<1120;i+=16){cells.Add((i,-928));cells.Add((i,1104));cells.Add((-928,i));cells.Add((1104,i));}
for(int i=-208;i<320;i+=16) for(int j=-192;j<=256;j+=16)cells.Add((i,j));
for(int i=0;i<350;i++)cells.Add((-928+16*(Valley.Hash(i,0)%128),-928+16*(Valley.Hash(i,1)%128)));
cells.Add((-32,496));
for(int i=0;i<384;i++) cells.Add((-32768+16*(Valley.Hash(i,134)%4096),-32768+16*(Valley.Hash(i,235)%4096)));
foreach (int x in new[]{-32768,32752,-944,1120}) foreach(int z in new[]{-32768,32752,-944,1120})cells.Add((x,z));
foreach(var (a0,b0) in cells){
ulong value=14695981039346656037;
for(int x=a0;x<a0+16;x++)
for(int z=b0;z<b0+16;z++)
for(int y=0;y<160;y++)value=unchecked((value^(byte)a.Get(x,y,z))*1099511628211);
Console.WriteLine($"{a0} {b0} {value}");
}

}
}'''

def run(project):
    src=project/'Assets/Valcraft'
    with tempfile.TemporaryDirectory() as work:
        out=Path(work)
        for f in [*src.glob('Valley*.cs'),src/'Labyrinth.cs',src/'Winter.cs',src/'LanTransport.cs',
                  Path(__file__).parent/'Relief/Compatibility.cs']:
            shutil.copy(f,out/f.name)
        (out/'a.csproj').write_text("""<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
        <TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType>
        <NuGetAudit>false</NuGetAudit></PropertyGroup></Project>""")
        (out/'Program.cs').write_text(prog)
        raw=subprocess.check_output(['dotnet','run','-c','Release'],cwd=out,text=True)
        return {tuple(row[:2]):row[2] for line in raw.splitlines() if len(row:=line.split())==3 and row[2].isdigit()}

if __name__=='__main__':
    if len(sys.argv)!=2:
        raise SystemExit('Pass the folder of the previous Unity project as the only argument')
    a=run(Path(sys.argv[1]).resolve())
    b=run(Path(__file__).resolve().parents[1])
    mismatch=[k for k in a.keys()|b.keys() if a.get(k)!=b.get(k)]
    if len(a)<2150 or mismatch:
        raise SystemExit(f'FAIL {len(a)} sectors, {len(mismatch)} differences, first entries {mismatch[:10]}')
    print(f'PASS {len(a)} sectors, 0 differences, simulated Perlin noise')
