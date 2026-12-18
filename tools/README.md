# Tools

Agent and developer scripts. Python 3.10+, standard library only.

| Script | What it does |
|---|---|
| `build_index.py` | Regenerates `docs/INDEX.md` from doc and spec headers. `--check` fails on a stale index, broken paths or ids, unresolved `// Spec:` citations, and implemented specs with untested rules. |
| `tlc.py` | Runs the TLC model checker on a `.tla` spec with trimmed output. Downloads `tla2tools.jar` to `.cache/` on first use; needs Java 11+. |
| `link_skills.py` | Links each skill in `.agents/skills/` into `.claude/skills/` (junctions on Windows). Run once after cloning and after adding a skill. |

`tools/.cache/` holds downloads and TLC state files and is git-ignored.
