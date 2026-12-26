"""Build docs/INDEX.md from the headers of every doc and spec, and check for drift.

Usage:
    python tools/build_index.py           # rewrite docs/INDEX.md
    python tools/build_index.py --check   # fail if the index is stale or any link is broken

Checks (errors fail --check; the index is still written without it):
  - every doc/spec has a header with id, type, status, summary; ids are unique
  - paths in `code:` / `tests:` exist; ids in `related:` exist; no superseded or deprecated documents
  - every `// Spec: SPEC-x R-n` citation in Assets/ names a real spec and rule
  - specs with status implemented/tested have a test named after every live rule (R1_..., INV1_...)
"""
from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
INDEX = ROOT / "docs" / "INDEX.md"
SCAN_DIRS = [ROOT / "docs", ROOT / "specs"]
CODE_DIRS = [ROOT / "Assets" / "Scripts", ROOT / "Assets" / "Tests"]
SKIP_NAMES = {"README.md", "INDEX.md"}
REQUIRED = ("id", "type", "status", "summary")
TYPE_ORDER = ["architecture", "decision", "design", "spec", "convention"]
TESTED_STATUSES = {"implemented", "tested"}
RETIRED_STATUSES = {"superseded", "deprecated", "obsolete"}

RULE_DEF = re.compile(r"^\s*[-*]\s+\**((?:R|INV)-\d+)\**(.*)$")
CITATION = re.compile(r"Spec:\s*(SPEC-[A-Za-z0-9_-]+)((?:[\s,]+(?:R|INV)-\d+)+)")
RULE_ID = re.compile(r"(?:R|INV)-\d+")


def parse_header(path: Path) -> dict | None:
    lines = path.read_text(encoding="utf-8-sig").splitlines()
    if not lines or lines[0].strip() != "---":
        return None
    header: dict = {}
    i = 1
    while i < len(lines):
        line = lines[i]
        i += 1
        if line.strip() == "---":
            return header
        if ":" not in line or line.lstrip().startswith("#"):
            continue
        key, _, value = line.partition(":")
        value = value.strip()
        # A list may start on the next line and span several lines, up to the closing bracket.
        if not value and i < len(lines) and lines[i].strip().startswith("["):
            value = lines[i].strip()
            i += 1
        while value.startswith("[") and "]" not in value and i < len(lines) and lines[i].strip() != "---":
            value += " " + lines[i].strip()
            i += 1
        if value.startswith("[") and value.endswith("]"):
            header[key.strip()] = [v.strip().strip("'\"") for v in value[1:-1].split(",") if v.strip()]
        else:
            header[key.strip()] = value.strip("'\"")
    return None  # no closing ---


def spec_rules(path: Path) -> dict[str, bool]:
    """Rule id -> True if live, False if marked (removed)."""
    rules: dict[str, bool] = {}
    for line in path.read_text(encoding="utf-8-sig").splitlines():
        match = RULE_DEF.match(line)
        if match:
            rules[match.group(1)] = "(removed)" not in match.group(2)
    return rules


def rel(path: Path) -> str:
    return path.relative_to(ROOT).as_posix()


def collect_docs(errors: list[str]) -> list[dict]:
    docs = []
    for base in SCAN_DIRS:
        for path in sorted(base.rglob("*.md")):
            if path.name in SKIP_NAMES or "_templates" in path.parts:
                continue
            header = parse_header(path)
            if header is None:
                errors.append(f"{rel(path)}: missing or unterminated --- header")
                continue
            missing = [k for k in REQUIRED if not header.get(k)]
            if missing:
                errors.append(f"{rel(path)}: header missing {', '.join(missing)}")
                continue
            header["_path"] = path
            docs.append(header)
    return docs


def as_list(value) -> list[str]:
    if isinstance(value, list):
        return value
    return [value] if value else []


def check_links(docs: list[dict], errors: list[str], warnings: list[str]) -> None:
    ids: dict[str, Path] = {}
    for doc in docs:
        if doc["id"] in ids:
            errors.append(f"duplicate id {doc['id']}: {rel(ids[doc['id']])} and {rel(doc['_path'])}")
        ids[doc["id"]] = doc["_path"]

    for doc in docs:
        where = rel(doc["_path"])
        for key in ("code", "tests"):
            for item in as_list(doc.get(key)):
                if not (ROOT / item).exists():
                    errors.append(f"{where}: {key}: path not found: {item}")
        if doc["status"] in RETIRED_STATUSES:
            errors.append(f"{where}: status '{doc['status']}': delete replaced documents instead (git keeps history)")
        for item in as_list(doc.get("related")):
            if item not in ids:
                errors.append(f"{where}: unknown id in related: {item}")
        design = doc.get("design")
        if design and design not in ids:
            warnings.append(f"{where}: design doc {design} not written yet")


def check_specs(docs: list[dict], errors: list[str]) -> None:
    specs = {d["id"]: d for d in docs if d["type"] == "spec"}
    rules = {sid: spec_rules(d["_path"]) for sid, d in specs.items()}

    for base in CODE_DIRS:
        if not base.exists():
            continue
        for path in base.rglob("*.cs"):
            text = path.read_text(encoding="utf-8-sig", errors="replace")
            for match in CITATION.finditer(text):
                sid = match.group(1)
                line = text.count("\n", 0, match.start()) + 1
                if sid not in specs:
                    errors.append(f"{rel(path)}:{line}: cites unknown spec {sid}")
                    continue
                for rid in RULE_ID.findall(match.group(2)):
                    if rid not in rules[sid]:
                        errors.append(f"{rel(path)}:{line}: cites {sid} {rid}, which the spec does not define")
                    elif not rules[sid][rid]:
                        errors.append(f"{rel(path)}:{line}: cites {sid} {rid}, which is marked (removed)")

    for sid, doc in specs.items():
        if doc["status"] not in TESTED_STATUSES:
            continue
        test_text = "".join(
            (ROOT / t).read_text(encoding="utf-8-sig", errors="replace")
            for t in as_list(doc.get("tests")) if (ROOT / t).exists()
        )
        for rid, live in rules[sid].items():
            name = rid.replace("-", "")  # INV-2 -> INV2
            if live and not re.search(rf"\b{name}_", test_text):
                errors.append(f"{rel(doc['_path'])}: status {doc['status']} but no test named {name}_* for {rid}")


def render(docs: list[dict]) -> str:
    out = [
        "# Index",
        "",
        "Generated by `python tools/build_index.py` from document headers. Do not edit by hand.",
        "Read this first; open only the files listed here.",
        "",
    ]
    order = {t: i for i, t in enumerate(TYPE_ORDER)}
    by_type: dict[str, list[dict]] = {}
    for doc in docs:
        by_type.setdefault(doc["type"], []).append(doc)

    for doc_type in sorted(by_type, key=lambda t: (order.get(t, len(order)), t)):
        out += [f"## {doc_type.capitalize()}", ""]
        is_spec = doc_type == "spec"
        out.append("| ID | Status | " + ("Tier | " if is_spec else "") + "Path | Summary |")
        out.append("|---|---|" + ("---|" if is_spec else "") + "---|---|")
        for doc in sorted(by_type[doc_type], key=lambda d: d["id"]):
            tier = f"{doc.get('tier', '')} | " if is_spec else ""
            path = rel(doc["_path"]).replace("|", "\\|")
            out.append(f"| {doc['id']} | {doc['status']} | {tier}{path} | {doc['summary']} |")
        out.append("")

    owners: dict[str, list[str]] = {}
    for doc in docs:
        for item in as_list(doc.get("code")) + as_list(doc.get("tests")):
            owners.setdefault(item, []).append(doc["id"])
    if owners:
        out += ["## Code -> documents", "", "| File | Documents |", "|---|---|"]
        for item in sorted(owners):
            out.append(f"| {item} | {', '.join(sorted(set(owners[item])))} |")
        out.append("")
    return "\n".join(out)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--check", action="store_true", help="do not write; fail on stale index or broken links")
    args = parser.parse_args()

    errors: list[str] = []
    warnings: list[str] = []
    docs = collect_docs(errors)
    check_links(docs, errors, warnings)
    check_specs(docs, errors)
    content = render(docs)

    if args.check:
        current = INDEX.read_text(encoding="utf-8").replace("\r\n", "\n") if INDEX.exists() else ""
        if current != content:
            errors.append("docs/INDEX.md is stale: run python tools/build_index.py")
    else:
        INDEX.write_text(content, encoding="utf-8", newline="\n")

    for warning in warnings:
        print(f"warning: {warning}")
    for error in errors:
        print(f"error: {error}")
    status = "check" if args.check else "wrote docs/INDEX.md"
    print(f"{status}: {len(docs)} documents, {len(errors)} errors, {len(warnings)} warnings")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
