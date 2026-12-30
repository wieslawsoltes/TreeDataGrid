#!/usr/bin/env sh

set -eu

repo_dir=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
project="$repo_dir/benchmarks/TreeDataGrid.A.Benchmarks/TreeDataGrid.A.Benchmarks.csproj"
dll="$repo_dir/benchmarks/TreeDataGrid.A.Benchmarks/bin/Release/net8.0/TreeDataGrid.A.Benchmarks.dll"

package_root=${NUGET_PACKAGES:-$(dotnet nuget locals global-packages --list | sed 's/^[^:]*: *//')}
NUGET_PACKAGES="${package_root%/}/"
export NUGET_PACKAGES

dotnet build "$project" -c Release -p:DisableSourceLink=true
# BenchmarkDotNet locates its project relative to the working directory. This is
# essential when comparing different worktrees from one shell.
cd "$repo_dir"
dotnet "$dll" "$@"
