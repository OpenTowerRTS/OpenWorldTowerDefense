"""Link every skill in .agents/skills/ into .claude/skills/ so Claude Code finds it.

Usage:
    python tools/link_skills.py           # create missing links, remove links to deleted skills
    python tools/link_skills.py --check   # report only; exit 1 if anything is missing

.agents/skills/ is the single source (read directly by Codex and Gemini). On Windows the links are
directory junctions, which need no admin rights; elsewhere they are relative symlinks.
.claude/skills/ is git-ignored. Start a new Claude Code session after adding a skill.
"""
from __future__ import annotations

import argparse
import os
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / ".agents" / "skills"
TARGET = ROOT / ".claude" / "skills"


def is_link(path: Path) -> bool:
    return path.is_symlink() or getattr(os.path, "isjunction", lambda _: False)(path)


def points_to(path: Path, source: Path) -> bool:
    return os.path.realpath(path) == os.path.realpath(source)


def make_link(link: Path, source: Path) -> None:
    if os.name == "nt":
        subprocess.run(["cmd", "/c", "mklink", "/J", str(link), str(source)],
                       check=True, capture_output=True)
    else:
        link.symlink_to(os.path.relpath(source, link.parent), target_is_directory=True)


def remove_link(link: Path) -> None:
    if link.is_symlink():
        link.unlink()
    else:
        os.rmdir(link)  # removes a junction, never its target


def main() -> int:
    parser = argparse.ArgumentParser(description="Link .agents/skills into .claude/skills.")
    parser.add_argument("--check", action="store_true", help="report only")
    args = parser.parse_args()

    skills = sorted(p for p in SOURCE.iterdir() if (p / "SKILL.md").exists()) if SOURCE.exists() else []
    TARGET.mkdir(parents=True, exist_ok=True)
    problems = 0

    for skill in skills:
        link = TARGET / skill.name
        if is_link(link) and points_to(link, skill):
            print(f"ok       {skill.name}")
        elif link.exists() or is_link(link):
            print(f"conflict {skill.name}: .claude/skills/{skill.name} exists and is not a link to .agents/skills")
            problems += 1
        elif args.check:
            print(f"missing  {skill.name}")
            problems += 1
        else:
            make_link(link, skill)
            print(f"linked   {skill.name}")

    names = {s.name for s in skills}
    for link in TARGET.iterdir():
        if is_link(link) and link.name not in names:
            if args.check:
                print(f"stale    {link.name}")
                problems += 1
            else:
                remove_link(link)
                print(f"removed  {link.name} (no longer in .agents/skills)")

    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
