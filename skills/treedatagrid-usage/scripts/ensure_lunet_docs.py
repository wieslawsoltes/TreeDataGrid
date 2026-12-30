#!/usr/bin/env python3
"""Ensure TreeDataGrid Lunet docs are available locally."""

from __future__ import annotations

import argparse
import os
import pathlib
import subprocess
import sys

REQUIRED_MARKERS = (
    "site/config.scriban",
    "site/articles/readme.md",
    "src/TreeDataGrid.A/TreeDataGrid.A.csproj",
    "src/TreeDataGrid.Abstractions/TreeDataGrid.Abstractions.csproj",
)

PREFERRED_API_JSONS = (
    (
        "TreeDataGrid.A",
        "src/TreeDataGrid.A/obj/Release/net8.0/TreeDataGrid.A.api.json",
        "src/TreeDataGrid.A/obj/Release",
        "*/TreeDataGrid.A.api.json",
    ),
    (
        "TreeDataGrid.Abstractions",
        "src/TreeDataGrid.Abstractions/obj/Release/net8.0/TreeDataGrid.Abstractions.api.json",
        "src/TreeDataGrid.Abstractions/obj/Release",
        "*/TreeDataGrid.Abstractions.api.json",
    ),
)


def _normalize_docs_root(path: pathlib.Path) -> pathlib.Path:
    resolved = path.expanduser().resolve()

    if (resolved / "site" / "config.scriban").exists():
        return resolved

    if (resolved / "config.scriban").exists() and (resolved / "articles").is_dir():
        return resolved.parent

    if resolved.name == "site" and (resolved / "config.scriban").exists():
        return resolved.parent

    return resolved


def _missing_markers(docs_root: pathlib.Path) -> list[str]:
    return [marker for marker in REQUIRED_MARKERS if not (docs_root / marker).exists()]


def _is_valid_docs_root(docs_root: pathlib.Path) -> bool:
    return not _missing_markers(docs_root)


def _find_api_jsons(
    docs_root: pathlib.Path,
    explicit_api_json: str | None,
) -> list[pathlib.Path]:
    if explicit_api_json:
        return [pathlib.Path(explicit_api_json).expanduser().resolve()]

    results: list[pathlib.Path] = []
    for _, preferred_rel, release_rel, glob_pattern in PREFERRED_API_JSONS:
        preferred = docs_root / preferred_rel
        if preferred.exists():
            results.append(preferred)
            continue

        release_dir = docs_root / release_rel
        candidates = list(release_dir.glob(glob_pattern))
        candidates.sort(
            key=lambda path: (path.stat().st_mtime if path.exists() else 0, str(path)),
            reverse=True,
        )
        results.append(candidates[0] if candidates else preferred)

    return results


def _candidate_roots() -> list[pathlib.Path]:
    candidates: list[pathlib.Path] = []

    env_docs_root = os.environ.get("TREE_DATAGRID_DOCS_ROOT")
    if env_docs_root:
        candidates.append(pathlib.Path(env_docs_root))

    cwd = pathlib.Path.cwd().resolve()
    candidates.extend([cwd, *cwd.parents])

    script_dir = pathlib.Path(__file__).resolve().parent
    candidates.extend([script_dir, *script_dir.parents])

    unique: list[pathlib.Path] = []
    seen: set[pathlib.Path] = set()
    for candidate in candidates:
        normalized = _normalize_docs_root(candidate)
        if normalized in seen:
            continue
        seen.add(normalized)
        unique.append(normalized)

    return unique


def _find_docs_root(explicit_docs_root: str | None) -> pathlib.Path | None:
    if explicit_docs_root:
        root = _normalize_docs_root(pathlib.Path(explicit_docs_root))
        return root if _is_valid_docs_root(root) else None

    for candidate in _candidate_roots():
        if _is_valid_docs_root(candidate):
            return candidate

    return None


def _shell_export(path: pathlib.Path) -> str:
    escaped = str(path).replace("'", "'\"'\"'")
    return f"export TREE_DATAGRID_DOCS_ROOT='{escaped}'"


def _run_command(cmd: list[str], cwd: pathlib.Path) -> None:
    completed = subprocess.run(
        cmd,
        cwd=str(cwd),
        capture_output=True,
        text=True,
        check=False,
    )
    if completed.returncode != 0:
        stderr = completed.stderr.strip()
        stdout = completed.stdout.strip()
        details = stderr or stdout or f"exit code {completed.returncode}"
        raise RuntimeError(f"{' '.join(cmd)} failed: {details}")


def _build_api_docs(docs_root: pathlib.Path) -> None:
    _run_command(["dotnet", "tool", "restore"], cwd=docs_root)
    _run_command(
        ["dotnet", "tool", "run", "lunet", "--stacktrace", "build"],
        cwd=docs_root / "site",
    )


def _build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        description=(
            "Ensure TreeDataGrid Lunet docs are available locally. "
            "Validates repository-local site files and can build API artifacts on demand."
        )
    )
    parser.add_argument(
        "--docs-root",
        help="Path to repository root (or site directory) that should contain Lunet docs.",
    )
    parser.add_argument(
        "--api-json",
        help=(
            "Path to a specific generated API JSON file. Defaults to both "
            "src/TreeDataGrid.A/obj/Release/*/TreeDataGrid.A.api.json and "
            "src/TreeDataGrid.Abstractions/obj/Release/*/TreeDataGrid.Abstractions.api.json."
        ),
    )
    parser.add_argument(
        "--build-api",
        action="store_true",
        help="Run Lunet build when any required API JSON file is missing.",
    )
    parser.add_argument(
        "--print-export",
        action="store_true",
        help="Print an export command for TREE_DATAGRID_DOCS_ROOT (for eval).",
    )
    return parser


def main() -> int:
    parser = _build_parser()
    args = parser.parse_args()

    docs_root = _find_docs_root(args.docs_root)
    if docs_root is None:
        print("TreeDataGrid Lunet docs root not found.", file=sys.stderr)
        print(
            "Expected markers: " + ", ".join(REQUIRED_MARKERS),
            file=sys.stderr,
        )
        return 2

    api_jsons = _find_api_jsons(docs_root, args.api_json)
    missing = [path for path in api_jsons if not path.exists()]

    if args.build_api and missing:
        try:
            _build_api_docs(docs_root)
        except Exception as exc:  # pragma: no cover - process wrapper
            print(f"Failed to build Lunet API docs: {exc}", file=sys.stderr)
            return 2
        api_jsons = _find_api_jsons(docs_root, args.api_json)
        missing = [path for path in api_jsons if not path.exists()]

    if args.build_api and missing:
        print(
            "Lunet API JSON was not generated. Missing: "
            + ", ".join(str(path) for path in missing),
            file=sys.stderr,
        )
        return 2

    if args.print_export:
        print(_shell_export(docs_root))
    else:
        print(docs_root)

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
