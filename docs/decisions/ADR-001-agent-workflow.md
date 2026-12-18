---
id: ADR-001
type: decision
status: accepted
summary: Spec-first workflow shared by all AI agents, with AGENTS.md and .agents/skills as the single source.
related: [ADR-002]
---

# ADR-001: Spec-first, multi-agent workflow

Date: 2026-12-15

## Context

Several AI models (Claude, Codex/ChatGPT, Gemini) work on this repo. Each tool has its own
instruction file and skill directory. Gameplay behaviour must be decided before code is written, and
documentation must not drift from the code.

## Decision

- Work follows design -> decision -> spec -> tests -> code -> agent verify -> AI review -> human gate
  (`docs/conventions/workflow.md`).
- `AGENTS.md` is the one instruction file. `CLAUDE.md` imports it.
- Skills follow the Agent Skills standard and live once in `.agents/skills/`. Claude Code reads them
  through links in `.claude/skills/` made by `tools/link_skills.py`.
- Every doc and spec carries a header; `tools/build_index.py` generates `docs/INDEX.md`, which agents
  read instead of scanning folders.
- Specs are tiered: 0 (rules + example tests), 1 (+ property tests), 2 (+ TLA+ model).

## Consequences

- One copy of every rule and skill; each teammate runs `tools/link_skills.py` once after cloning.
- Every task ends with the doc-sync skill; `build_index.py --check` catches broken links mechanically.
