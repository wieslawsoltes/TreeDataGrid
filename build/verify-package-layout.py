#!/usr/bin/env python3
"""Verify the Abstractions and TreeDataGrid.A package graph, payloads, and trademark hygiene."""

from __future__ import annotations

import sys
import xml.etree.ElementTree as ET
import zipfile
from pathlib import Path


EXPECTED_ASSEMBLIES = {
    "TreeDataGrid.Abstractions": "TreeDataGrid.Abstractions.dll",
    "TreeDataGrid.A": "TreeDataGrid.A.dll",
}

REQUIRED_ASSETS = {"README.md", "NOTICE.md", "licence.md", "LICENSE-AVALONIA"}


def fail(message: str) -> None:
    raise SystemExit(f"Package verification failed: {message}")


def local_name(tag: str) -> str:
    return tag.rsplit("}", 1)[-1]


def read_package(path: Path) -> tuple[str, str, dict[str, str], dict[str, str], set[str]]:
    with zipfile.ZipFile(path) as archive:
        names = set(archive.namelist())
        nuspecs = [name for name in names if name.endswith(".nuspec")]
        if len(nuspecs) != 1:
            fail(f"{path.name} contains {len(nuspecs)} nuspec files")
        root = ET.fromstring(archive.read(nuspecs[0]))

    metadata = next((item for item in root.iter() if local_name(item.tag) == "metadata"), None)
    if metadata is None:
        fail(f"{path.name} has no metadata")

    values = {
        local_name(item.tag): (item.text or "").strip()
        for item in metadata
        if local_name(item.tag) in {"id", "version", "authors", "projectUrl", "readme", "description"}
    }
    repo = next((item for item in metadata if local_name(item.tag) == "repository"), None)
    if repo is not None:
        values["repositoryUrl"] = repo.attrib.get("url", "").strip()

    dependencies = {
        item.attrib["id"]: item.attrib.get("version", "")
        for item in metadata.iter()
        if local_name(item.tag) == "dependency" and "id" in item.attrib
    }
    return values.get("id", ""), values.get("version", ""), values, dependencies, names


def main() -> None:
    if len(sys.argv) not in {2, 3}:
        fail("usage: verify-package-layout.py <package-directory> [version]")

    package_dir = Path(sys.argv[1])
    requested_version = sys.argv[2] if len(sys.argv) == 3 else None
    package_files = [
        path for path in package_dir.glob("*.nupkg") if not path.name.endswith(".snupkg")
    ]
    packages: dict[str, tuple[Path, str, dict[str, str], dict[str, str], set[str]]] = {}

    for path in package_files:
        package_id, version, values, dependencies, payload = read_package(path)
        if "avalonia" in package_id.lower():
            fail(f"package ID '{package_id}' contains restricted mark 'Avalonia'")
        if "avalonia" in values.get("authors", "").lower():
            fail(f"{path.name} authors field contains 'Avalonia': {values.get('authors')}")
        for url_key in ("projectUrl", "repositoryUrl"):
            if "avaloniaui" in values.get(url_key, "").lower():
                fail(f"{path.name} {url_key} points to AvaloniaUI: {values.get(url_key)}")

        if package_id not in EXPECTED_ASSEMBLIES:
            fail(f"unexpected package produced: {package_id} ({path.name})")
        if package_id in packages:
            fail(f"duplicate {package_id} packages")
        packages[package_id] = (path, version, values, dependencies, payload)

    missing = set(EXPECTED_ASSEMBLIES) - set(packages)
    if missing:
        fail(f"missing packages: {', '.join(sorted(missing))}")

    versions = {details[1] for details in packages.values()}
    if len(versions) != 1:
        fail(f"package versions differ: {', '.join(sorted(versions))}")
    version = versions.pop()
    if requested_version is not None and version != requested_version:
        fail(f"expected version {requested_version}, found {version}")

    for package_id, assembly in EXPECTED_ASSEMBLIES.items():
        path, _, values, dependencies, payload = packages[package_id]
        if values.get("readme") != "README.md":
            fail(f"{path.name} nuspec readme is '{values.get('readme')}', expected 'README.md'")
        if "readme.md" in payload:
            fail(f"{path.name} packed root lowercase readme.md instead of package README.md")
        with zipfile.ZipFile(path) as archive:
            readme_text = archive.read("README.md").decode("utf-8")
        if not readme_text.startswith(f"# `{package_id}`"):
            fail(f"{path.name} README.md does not start with '# `{package_id}`'")
        matching_assemblies = {
            name for name in payload if name.startswith("lib/") and name.endswith(".dll")
        }
        if not any(name.endswith(f"/{assembly}") for name in matching_assemblies):
            fail(f"{path.name} does not contain {assembly}")
        for entry in payload:
            if (entry.endswith(".dll") or entry.endswith(".pdb")) and "avalonia" in Path(entry).name.lower():
                fail(f"{path.name} contains restricted binary/symbol name: {entry}")

        missing_assets = REQUIRED_ASSETS - payload
        if missing_assets:
            fail(f"{path.name} is missing required legal/notice assets: {', '.join(sorted(missing_assets))}")

        symbol_path = package_dir / f"{package_id}.{version}.snupkg"
        if not symbol_path.is_file():
            fail(f"missing symbol package {symbol_path.name}")
        with zipfile.ZipFile(symbol_path) as sym_archive:
            for entry in sym_archive.namelist():
                if (entry.endswith(".dll") or entry.endswith(".pdb")) and "avalonia" in Path(entry).name.lower():
                    fail(f"{symbol_path.name} contains restricted symbol name: {entry}")

        if package_id == "TreeDataGrid.Abstractions":
            if "Avalonia" in dependencies:
                fail("TreeDataGrid.Abstractions depends on Avalonia")
        else:
            if "TreeDataGrid.Abstractions" not in dependencies:
                fail(f"{package_id} does not depend on TreeDataGrid.Abstractions")
            if dependencies.get("TreeDataGrid.Abstractions") != version:
                fail(f"{package_id} does not require TreeDataGrid.Abstractions {version}")
            if "Avalonia" not in dependencies:
                fail(f"{package_id} does not depend on Avalonia")
            if "buildTransitive/TreeDataGrid.A.targets" not in payload:
                fail(f"{path.name} is missing buildTransitive/TreeDataGrid.A.targets")

    print(
        f"Verified TreeDataGrid.Abstractions and TreeDataGrid.A {version}: "
        "clean package IDs, assemblies, symbol packages, dependencies, and legal notice assets."
    )


if __name__ == "__main__":
    main()
