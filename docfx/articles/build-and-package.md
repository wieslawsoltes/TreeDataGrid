# Build and Package

Applications use `TreeDataGrid.A`, which contains `TreeDataGrid.A.dll` (root namespace
`TreeDataGrid.Controls.A`) and depends directly on the matching `TreeDataGrid.Core` version.

## Build and Test

```bash
dotnet restore TreeDataGrid.slnx
dotnet build TreeDataGrid.slnx -c Release --no-restore
dotnet test tests/TreeDataGrid.A.Tests/TreeDataGrid.A.Tests.csproj -c Release
```

## Create NuGet Packages

```bash
dotnet pack TreeDataGrid.slnx -c Release -o artifacts/packages
python3 build/verify-package-layout.py artifacts/packages
```

Output includes:

- `TreeDataGrid.A.<version>.nupkg`
- `TreeDataGrid.A.<version>.snupkg`
- `TreeDataGrid.Core.<version>.nupkg`
- `TreeDataGrid.Core.<version>.snupkg`

`TreeDataGrid.A` uses the `avares://TreeDataGrid.A/Themes/Fluent.axaml` theme root.
