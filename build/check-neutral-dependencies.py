#!/usr/bin/env python3
"""Check the restored graph and prove that the Abstractions reference gate rejects UI DLLs."""
import json
from pathlib import Path
import subprocess
import tempfile
import xml.sax.saxutils

root = Path(__file__).resolve().parents[1]
for relative in ('src/TreeDataGrid.Abstractions', 'tests/TreeDataGrid.Abstractions.Tests'):
    assets = json.loads((root / relative / 'obj/project.assets.json').read_text())
    ui = [
        name for name in assets['libraries']
        if 'avalonia' in name.lower() or name.lower().startswith('treedatagrid.a/') or name.lower() == 'treedatagrid.a'
    ]
    if ui:
        raise SystemExit(f'{relative} has UI dependencies: {ui}')

ui_assemblies = sorted((root / 'src/TreeDataGrid.A/bin/Release').glob('*/TreeDataGrid.A.dll'))
if not ui_assemblies:
    raise SystemExit('Build the TreeDataGrid.A project in Release before running this check.')

avalonia_assemblies = sorted((root / 'src/TreeDataGrid.A/bin/Release').glob('*/Avalonia.Base.dll'))
if not avalonia_assemblies:
    # Fall back to the NuGet package graph resolved for TreeDataGrid.A
    a_assets = json.loads((root / 'src/TreeDataGrid.A/obj/project.assets.json').read_text())
    pkg_folders = [Path(folder) for folder in a_assets.get('packageFolders', {}).keys()]
    for pkg_folder in pkg_folders:
        found = sorted(pkg_folder.glob('avalonia/*/lib/net8.0/Avalonia.Base.dll'))
        if found:
            avalonia_assemblies = found
            break
if not avalonia_assemblies:
    raise SystemExit('Could not locate Avalonia.Base.dll to exercise the neutral reference gate.')

escape = xml.sax.saxutils.escape
for ref_name, dll_path in (('TreeDataGrid.A', ui_assemblies[-1]), ('Avalonia.Base', avalonia_assemblies[-1])):
    with tempfile.TemporaryDirectory(prefix='tdg-neutral-guard-') as directory:
        project = Path(directory) / 'Guard.csproj'
        project.write_text(f'''<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><TargetFramework>net8.0</TargetFramework></PropertyGroup>
<ItemGroup><Reference Include="{escape(ref_name)}"><HintPath>{escape(str(dll_path))}</HintPath></Reference></ItemGroup>
<Import Project="{escape(str(root / 'build/FrameworkNeutral.targets'))}" />
</Project>''')
        result = subprocess.run(['dotnet', 'build', str(project), '--nologo', '-v:q'], capture_output=True, text=True)
        if result.returncode == 0 or 'TreeDataGrid.Abstractions must not reference UI assemblies' not in result.stdout + result.stderr:
            raise SystemExit(f'Reference gate did not reject {ref_name} ({dll_path}):\n{result.stdout}\n{result.stderr}')

print('Abstractions and Abstractions.Tests have no UI/Avalonia dependencies; the reference gate rejects TreeDataGrid.A.dll and Avalonia.Base.dll.')
