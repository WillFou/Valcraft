"""Depuis le dossier du projet : python Tests/run.py (SDK .NET 8 et Python 3)."""
import re, subprocess, tempfile
from pathlib import Path
src=Path(__file__).resolve().parents[1]/'Assets'/'Valcraft'
with tempfile.TemporaryDirectory() as folder:
    tmp=Path(folder)
    enums=[]
    for name,file in [('Block','Valley.cs'),('Tool','Workshop.cs')]:
        enums.append(re.search(r'public enum '+name+r'[^}]+}',(src/file).read_text(encoding='utf-8-sig'))[0])
    (tmp/'Enums.cs').write_text('namespace Valcraft {\n'+'\n'.join(enums)+'\n}',encoding='utf-8')
    for f in [src/'Winter.cs',Path(__file__).with_name('WinterTests.cs'),src/'Mining.cs',Path(__file__).with_name('MiningTests.cs')]:
        (tmp/f.name).write_bytes(f.read_bytes())
    (tmp/'Tests.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType></PropertyGroup></Project>')
    subprocess.run(['dotnet','run','--configuration','Release'],cwd=tmp,check=True)
