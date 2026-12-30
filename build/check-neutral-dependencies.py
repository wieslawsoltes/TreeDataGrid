#!/usr/bin/env python3
"""Check the restored graph and prove that the Core reference gate rejects a UI DLL."""
import json
from pathlib import Path
import subprocess
import tempfile
import xml.sax.saxutils

root = Path(__file__).resolve().parents[1]
for relative in ('src/TreeDataGrid.Abstractions', 'tests/TreeDataGrid.Abstractions.Tests'):
    assets = json.loads((root / relative / 'obj/project.assets.json').read_text())
    ui = [name for name in assets['libraries'] if 'avalonia' in name.lower()]
    if ui:
        raise SystemExit(f'{relative} has UI dependencies: {ui}')
assemblies = sorted((root / 'src/TreeDataGrid.A/bin/Release').glob('*/TreeDataGrid.A.dll'))
if not assemblies:
    raise SystemExit('Build the TreeDataGrid.A project in Release before running this check.')
escape = xml.sax.saxutils.escape
with tempfile.TemporaryDirectory(prefix='tdg-neutral-guard-') as directory:
    project = Path(directory) / 'Guard.csproj'
    project.write_text(f'''<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><TargetFramework>net8.0</TargetFramework></PropertyGroup>
<ItemGroup><Reference Include="TreeDataGrid.A"><HintPath>{escape(str(assemblies[-1]))}</HintPath></Reference></ItemGroup>
<Import Project="{escape(str(root / 'build/FrameworkNeutral.targets'))}" />
</Project>''')
    result = subprocess.run(['dotnet', 'build', str(project), '--nologo', '-v:q'], capture_output=True, text=True)
    if result.returncode == 0 or 'TreeDataGrid.Abstractions must not reference UI assemblies' not in result.stdout + result.stderr:
        raise SystemExit(f'Reference gate did not reject the UI DLL:\n{result.stdout}\n{result.stderr}')
print('Abstractions and Abstractions.Tests have no UI/Avalonia dependencies; the reference gate rejects TreeDataGrid.A.dll.')
