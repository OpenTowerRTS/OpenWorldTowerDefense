"""Run the TLC model checker on a TLA+ spec and print only what matters.

Usage:
    python tools/tlc.py specs/<feature>/<Module>.tla [--config X.cfg] [--timeout 300]

Prints a short summary on success, or the error and counterexample trace (capped) on failure.
Downloads tla2tools.jar to tools/.cache/ on first use. Needs Java 11+ on PATH.
Exit code: 0 when TLC finds no error, otherwise non-zero.
"""
from __future__ import annotations

import argparse
import re
import shutil
import subprocess
import sys
import time
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
CACHE = ROOT / "tools" / ".cache"
JAR = CACHE / "tla2tools.jar"
JAR_URL = "https://github.com/tlaplus/tlaplus/releases/latest/download/tla2tools.jar"

SUMMARY = re.compile(r"(states generated|depth of the complete state graph|Finished in|No error has been found)")
TRACE_END = re.compile(r"^\d+ states generated")


def ensure_jar(jar: Path) -> Path:
    if jar.exists():
        return jar
    jar.parent.mkdir(parents=True, exist_ok=True)
    print(f"Downloading tla2tools.jar to {jar.relative_to(ROOT).as_posix()} ...")
    tmp = jar.with_suffix(".part")
    urllib.request.urlretrieve(JAR_URL, tmp)
    tmp.replace(jar)
    return jar


def filter_output(lines: list[str], max_lines: int) -> list[str]:
    if any("No error has been found" in line for line in lines):
        return [line for line in lines if SUMMARY.search(line) and not line.startswith("Progress")]

    # Parse or semantic errors come from SANY before model checking starts: show that block only.
    parse = next((i for i, line in enumerate(lines)
                  if "***Parse Error***" in line or "Semantic error" in line or "*** Errors:" in line), None)
    if parse is not None:
        block = []
        for line in lines[parse:]:
            if line.startswith("Starting..."):
                break
            if line.strip() or (block and block[-1].strip()):
                block.append(line)
        return block[:max_lines]

    start = next((i for i, line in enumerate(lines) if line.startswith("Error:")), None)
    if start is None:
        start = max(0, len(lines) - 40)  # crash or unknown failure: show the tail

    shown: list[str] = []
    for line in lines[start:]:
        if TRACE_END.match(line):
            shown.append(line)
            break
        shown.append(line)
    if len(shown) > max_lines:
        cut = len(shown) - max_lines
        shown = shown[: max_lines // 2] + [f"... ({cut} lines omitted; rerun with --max-lines) ..."] + shown[-max_lines // 2:]
    return shown


def main() -> int:
    parser = argparse.ArgumentParser(description="Run TLC with trimmed output.")
    parser.add_argument("spec", type=Path, help="path to the .tla file")
    parser.add_argument("--config", type=Path, help="TLC config (default: same name, .cfg)")
    parser.add_argument("--timeout", type=int, default=300, help="seconds before giving up (default 300)")
    parser.add_argument("--workers", default="auto", help="TLC worker threads (default auto)")
    parser.add_argument("--max-lines", type=int, default=150, help="cap on printed trace lines")
    parser.add_argument("--no-deadlock", action="store_true", help="do not report deadlocks")
    parser.add_argument("--jar", type=Path, default=JAR, help="path to tla2tools.jar")
    parser.add_argument("--raw", action="store_true", help="print TLC's full output")
    args = parser.parse_args()

    spec = args.spec.resolve()
    config = (args.config or spec.with_suffix(".cfg")).resolve()
    if not spec.exists():
        print(f"error: {args.spec} not found")
        return 2
    if not config.exists():
        print(f"error: config {config.name} not found next to the spec (or pass --config)")
        return 2
    if shutil.which("java") is None:
        print("error: java not found on PATH (TLC needs Java 11+)")
        return 2

    jar = ensure_jar(args.jar.resolve())
    metadir = CACHE / "tlc-states" / f"{spec.stem}-{int(time.time())}"
    cmd = ["java", "-XX:+UseParallelGC", "-cp", str(jar), "tlc2.TLC",
           "-workers", args.workers, "-metadir", str(metadir), "-noGenerateSpecTE",
           "-config", str(config), spec.name]
    if args.no_deadlock:
        cmd.insert(cmd.index("-config"), "-deadlock")

    try:
        proc = subprocess.run(cmd, cwd=spec.parent, capture_output=True, text=True, timeout=args.timeout)
    except subprocess.TimeoutExpired:
        print(f"TLC timed out after {args.timeout}s. Shrink the constants or add a CONSTRAINT before raising --timeout.")
        return 124
    finally:
        shutil.rmtree(metadir, ignore_errors=True)

    lines = (proc.stdout + proc.stderr).splitlines()
    shown = lines if args.raw else filter_output(lines, args.max_lines)
    print(f"TLC {spec.relative_to(ROOT).as_posix() if spec.is_relative_to(ROOT) else spec} (exit {proc.returncode})")
    print("\n".join(shown))
    return proc.returncode


if __name__ == "__main__":
    sys.exit(main())
