---
id: CONV-workflow
type: convention
status: accepted
summary: The feature loop from design to human gate, with what "done" means at each step.
related: [ADR-001]
---

# Workflow

| # | Step | Output | Done when |
|---|---|---|---|
| 1 | Design | `docs/design/<feature>.md` | The human agrees on the player-facing behaviour. |
| 2 | Decide | `docs/decisions/ADR-nnn-*.md` | Each architecture choice has an accepted ADR. |
| 3 | Spec | `specs/<feature>/spec.md` | Rules (R-n) and invariants (INV-n) are written; tier chosen; status `reviewed` by the human. |
| 4 | Verify the design (tier 2) | `specs/<feature>/<Module>.tla` | TLC passes (tla-verify skill); status `verified`. |
| 5 | Tests | Tests in `Assets/Tests/` | One failing test per rule, named after its ID. Commit tests before code. |
| 6 | Code | Changes in `Assets/Scripts/` | Tests pass; code cites the rules it implements. |
| 7 | Agent verify | | Compiles, zero console errors, tests green, lint clean, doc-sync done, `build_index.py --check` passes. |
| 8 | AI review | Review notes | A review (ideally by a different model) found no unresolved issue, in the design or the code (see Design checks). |
| 9 | Human gate | PR | The human approves and merges. |

Loop back to the earliest step whose output is wrong. A spec change after step 6 returns the spec to
`reviewed` and repeats steps 4-7.

## Design checks

These catch an overcomplicated design before it costs a rewrite.

- **Before code (step 6), agree on the approach.** If a change adds a component field, a helper file, or
  something new for a system to know about, first show the human the approach in five lines or less: what
  each system decides, what it needs to know, and one simpler option with what it would cost.
- **Ask before accepting a costly limit.** If one requirement causes most of the complexity, ask the
  human whether it matters before building around it.
- **In review (step 8), question the design too.** Every review also answers: is there a simpler design,
  and does each system know only what its job needs?
- **Stop patching.** If fixing review findings adds a special case or a new helper, go back to the design
  instead of patching again.

## Tiers

| Tier | Adds | Use for |
|---|---|---|
| 0 | Rules + example tests | Most features |
| 1 | + property-based tests (FsCheck) | Logic with many input combinations |
| 2 | + TLA+ model checked by TLC | Ordering and concurrency: buffers, phases, state machines, reservations |
