"""Lancer python Tests/test_hotbar.py avec le SDK .NET 8. Aucun fichier dans Assets n'est modifié."""
from pathlib import Path
import re, subprocess, tempfile
tests = Path(__file__).resolve().parent
src = tests.parent/'Assets'/'Valcraft'
def fragment(source, pattern):
    text = (src/source).read_text(encoding="utf-8-sig")
    return re.search(pattern, text, re.S)[0]

with tempfile.TemporaryDirectory() as folder:
    tmp = Path(folder)
    for f in [src/'Game.Hud.cs',src/'Game.Shortcuts.cs',src/'QuickSlots.cs',src/'Workshop.cs',tests/'HotbarTests.cs',tests/'HudDoubles.cs']:
        (tmp/f.name).write_bytes(f.read_bytes())
    block = fragment('Valley.cs',r'public enum Block[^}]+\}')
    validate = fragment('Explorer.cs',r'public void CheckSelection\(\).*?\n        \}')
    slots = fragment('Explorer.cs',r'public const int Slots=[^;]+;')
    check = fragment('Game.CheckTides.cs',r'void CheckFullBar\(\).*?\n        \}')
    (tmp/'PlayerCheck.cs').write_text('using System; using UnityEngine; namespace Valcraft { public sealed partial class Game {'+
        check+'} }',encoding='utf-8')
    (tmp/'Items.cs').write_text('namespace Valcraft { '+block+
        ' public partial class Explorer { '+slots+' '+validate+' } }',encoding='utf-8')
    (tmp/'Tests.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <LangVersion>9</LangVersion>
    <NuGetAudit>false</NuGetAudit>
  </PropertyGroup>
</Project>''',encoding='utf-8')
    subprocess.run(['dotnet','run','--configuration','Release'],cwd=tmp,check=True)
