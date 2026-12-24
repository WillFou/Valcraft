"""Compile the inventory, workshop, catalog and progression rules with .NET 8."""
from pathlib import Path
import re, subprocess, tempfile
tests=Path(__file__).resolve().parent
src=tests.parent/'Assets'/'Valcraft'
def fragment(source,pattern):
    return re.search(pattern,(src/(source+'.cs')).read_text(encoding="utf-8-sig"),re.S)[0]
with tempfile.TemporaryDirectory() as folder:
    tmp=Path(folder)
    for f in [src/(name+'.cs') for name in ('Workshop','Game.Inventory','Game.Shortcuts','QuickSlots','Game.Workshop','QuestJournal','SourceTrail')]+[tests/'CreativeTests.cs']:
        (tmp/f.name).write_bytes(f.read_bytes())
    block=fragment('Valley',r'public enum Block[^}]+\}')
    validate=fragment('Explorer',r'public void CheckSelection\(\).*?\n        \}')
    slots=fragment('Explorer',r'public const int Slots=[^;]+;')
    sea=fragment('Game.Ocean',r'public sealed class Logbook.*?\n    \}')
    pieces=[fragment(a,b) for a,b in (
        ('Game.Hud',r'static int PressedSlotKey\(\).*?\n        \}'),
        ('Game.Hud',r'static string ShortcutTitle.*?;'),
        ('Game.Dragon',r'static readonly Block\[\] Treats=[^;]+;'),
        ('Game.Dragon',r'Block NextTreat\(\).*?\n        \}'),
        ('Game.Kingdom',r'Block Jewel\(int index\)[^;]+;'),
        ('Game.Kingdom',r'Block Offering\(\).*?\n        \}'),
        ('Game.UI',r'enum MenuAction[^}]+\}'),('Game',r'enum ScreenMode[^}]+\}'))]
    (tmp/'Items.cs').write_text('using System; using UnityEngine; using static Valcraft.Palette; using static UnityEngine.Mathf; namespace Valcraft { '+block+sea+
        ' public partial class Explorer { '+slots+' '+validate+' } public sealed partial class Game {'+'\n'.join(pieces)+'} }',encoding='utf-8')
    (tmp/'Tests.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType>
    <LangVersion>9</LangVersion><NuGetAudit>false</NuGetAudit><NoWarn>CS0649</NoWarn>
  </PropertyGroup>
</Project>''')
    subprocess.run(['dotnet','run','--configuration','Release'],cwd=tmp,check=True)
