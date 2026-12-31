#!/usr/bin/env sh

set -eu

repo_dir=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
project="$repo_dir/benchmarks/TreeDataGrid.Uno.Benchmarks/TreeDataGrid.Uno.Benchmarks.csproj"
dll="$repo_dir/benchmarks/TreeDataGrid.Uno.Benchmarks/bin/Release/net10.0-desktop/TreeDataGrid.Uno.Benchmarks.dll"

package_root=${NUGET_PACKAGES:-$(dotnet nuget locals global-packages --list | sed 's/^[^:]*: *//')}
NUGET_PACKAGES="${package_root%/}/"
export NUGET_PACKAGES

dotnet build "$project" -c Release -f net10.0-desktop -p:DisableSourceLink=true
cd "$repo_dir"
dotnet "$dll" "$@"
