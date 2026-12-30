#!/usr/bin/env python3
"""Find API UIDs in Lunet-generated .api.json files."""

from __future__ import annotations

import argparse
import json
import os
import pathlib
import sys
from dataclasses import dataclass

API_JSON_SPECS = (
    (
        "src/TreeDataGrid.A/obj/Release/net8.0/TreeDataGrid.A.api.json",
        "src/TreeDataGrid.A/obj/Release",
        "*/TreeDataGrid.A.api.json",
    ),
    (
        "src/TreeDataGrid.Abstractions/obj/Release/net8.0/TreeDataGrid.Abstractions.api.json",
        "src/TreeDataGrid.Abstractions/obj/Release",
        "*/TreeDataGrid.Abstractions.api.json",
    ),
)


@dataclass(frozen=True)
class ApiEntry:
    uid: str
    name: str
    full_name: str
    kind: str
    source_file: pathlib.Path


def _discover_for_root(root: pathlib.Path) -> list[pathlib.Path]:
    discovered: list[pathlib.Path] = []
    for preferred_rel, release_rel, glob_pattern in API_JSON_SPECS:
        preferred = root / preferred_rel
        if preferred.exists():
            discovered.append(preferred)
            continue

        release_dir = root / release_rel
        candidates = list(release_dir.glob(glob_pattern))
        candidates.sort(
            key=lambda path: (path.stat().st_mtime if path.exists() else 0, str(path)),
            reverse=True,
        )
        discovered.append(candidates[0] if candidates else preferred)

    return discovered


def _default_api_jsons() -> list[pathlib.Path]:
    roots: list[pathlib.Path] = []

    env_docs_root = os.environ.get("TREE_DATAGRID_DOCS_ROOT")
    if env_docs_root:
        roots.append(pathlib.Path(env_docs_root).expanduser().resolve())

    script_path = pathlib.Path(__file__).resolve()
    if len(script_path.parents) >= 4:
        roots.append(script_path.parents[3])

    cwd = pathlib.Path.cwd().resolve()
    roots.extend([cwd, *cwd.parents])

    for root in roots:
        candidates = _discover_for_root(root)
        if any(path.exists() for path in candidates):
            return candidates

    if len(script_path.parents) >= 4:
        return _discover_for_root(script_path.parents[3])

    return _discover_for_root(cwd)


def _resolve_api_jsons(api_json_arg: str | None) -> list[pathlib.Path]:
    if api_json_arg:
        return [pathlib.Path(api_json_arg).expanduser().resolve()]
    return _default_api_jsons()


def _walk_entries(node: object, source_file: pathlib.Path, entries: list[ApiEntry]) -> None:
    if isinstance(node, dict):
        uid = node.get("uid")
        if isinstance(uid, str) and uid:
            name = node.get("name")
            full_name = node.get("fullName")
            kind = node.get("type")
            entries.append(
                ApiEntry(
                    uid=uid,
                    name=name if isinstance(name, str) else "",
                    full_name=full_name if isinstance(full_name, str) else "",
                    kind=kind if isinstance(kind, str) else "",
                    source_file=source_file,
                )
            )

        for value in node.values():
            _walk_entries(value, source_file, entries)
        return

    if isinstance(node, list):
        for item in node:
            _walk_entries(item, source_file, entries)


def _load_entries(api_json_path: pathlib.Path) -> list[ApiEntry]:
    with api_json_path.open("r", encoding="utf-8") as f:
        payload = json.load(f)

    entries: list[ApiEntry] = []
    _walk_entries(payload, api_json_path, entries)
    return entries


def _score(entry: ApiEntry, query_cf: str) -> int:
    uid_cf = entry.uid.casefold()
    name_cf = entry.name.casefold()
    full_name_cf = entry.full_name.casefold()

    if uid_cf == query_cf:
        return 0
    if full_name_cf == query_cf or name_cf == query_cf:
        return 1
    if uid_cf.endswith(query_cf):
        return 2
    if query_cf in uid_cf:
        return 3
    if query_cf in full_name_cf:
        return 4
    if query_cf in name_cf:
        return 5
    return 999


def _to_display_path(path: pathlib.Path) -> str:
    try:
        return str(path.relative_to(pathlib.Path.cwd()))
    except ValueError:
        return str(path)


def _build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        description="Find API UIDs in Lunet-generated .api.json files (exact or fuzzy)."
    )
    parser.add_argument("query", help="UID, type name, or substring to search for.")
    parser.add_argument(
        "--api-json",
        help="Path to a specific generated .api.json file (defaults to both TreeDataGrid.A and TreeDataGrid.Abstractions).",
    )
    parser.add_argument(
        "--limit",
        type=int,
        default=20,
        help="Maximum number of matches to print (default: 20).",
    )
    parser.add_argument(
        "--exact",
        action="store_true",
        help="Match only exact UID values (case-insensitive).",
    )
    return parser


def main() -> int:
    parser = _build_parser()
    args = parser.parse_args()

    api_json_paths = _resolve_api_jsons(args.api_json)
    existing_paths = [path for path in api_json_paths if path.exists()]
    if not existing_paths:
        print(
            "API JSON files not found: " + ", ".join(str(path) for path in api_json_paths),
            file=sys.stderr,
        )
        print(
            "Run `python3 skills/treedatagrid-usage/scripts/ensure_lunet_docs.py --build-api` first.",
            file=sys.stderr,
        )
        return 2

    entries: list[ApiEntry] = []
    for path in existing_paths:
        try:
            entries.extend(_load_entries(path))
        except Exception as exc:
            print(f"Failed to read API JSON {path}: {exc}", file=sys.stderr)
            return 2

    if not entries:
        print(
            "No API entries found in: " + ", ".join(_to_display_path(p) for p in existing_paths),
            file=sys.stderr,
        )
        return 2

    query_cf = args.query.casefold()
    if args.exact:
        matches = [entry for entry in entries if entry.uid.casefold() == query_cf]
    else:
        matches = [entry for entry in entries if _score(entry, query_cf) < 999]

    if not matches:
        print(
            f"No API matches found for '{args.query}' in "
            + ", ".join(_to_display_path(p) for p in existing_paths)
            + ".",
            file=sys.stderr,
        )
        return 1

    best_by_uid: dict[str, ApiEntry] = {}
    for entry in matches:
        existing = best_by_uid.get(entry.uid)
        if existing is None:
            best_by_uid[entry.uid] = entry
            continue

        # Prefer entries with explicit type/name details.
        existing_score = (
            0 if existing.kind else 1,
            0 if existing.full_name else 1,
            0 if existing.name else 1,
        )
        current_score = (
            0 if entry.kind else 1,
            0 if entry.full_name else 1,
            0 if entry.name else 1,
        )
        if current_score < existing_score:
            best_by_uid[entry.uid] = entry

    deduped = sorted(
        best_by_uid.values(),
        key=lambda entry: (
            0 if args.exact else _score(entry, query_cf),
            len(entry.uid),
            entry.uid.casefold(),
        ),
    )

    limit = max(1, args.limit)
    shown = deduped[:limit]

    print(f"Query: {args.query}")
    print("API JSON: " + ", ".join(_to_display_path(p) for p in existing_paths))
    print(f"Matches: {len(deduped)} (showing {len(shown)})")
    print("")

    for index, entry in enumerate(shown, start=1):
        print(f"{index}. uid: {entry.uid}")
        if entry.kind:
            print(f"   type: {entry.kind}")
        if entry.name:
            print(f"   name: {entry.name}")
        if entry.full_name:
            print(f"   fullName: {entry.full_name}")
        print(f"   source: {_to_display_path(entry.source_file)}")
        print("")

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
