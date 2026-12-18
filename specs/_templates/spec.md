---
id: SPEC-<feature>
type: spec
status: draft
tier: 0
summary: One line: the behaviour this spec pins down.
design: DES-<feature>
code: []
tests: []
related: []
---

# Spec: Feature name

## Scope

What this spec covers and what it does not.

## Terms

- **Term**: definition used by the rules below.

## Rules

- **R-1** When ..., the system ... .
- **R-2** ...

## Invariants

Statements that must hold at every tick, whatever the order of events.

- **INV-1** ...

## Examples

- **R-1**: Given ..., when ..., then ... .

## Model (tier 2 only)

| Code | Model |
|---|---|
| `World.FixedUpdate` | action `FixedUpdateTick` |
| `INV-1` | invariant `INV_1_<Name>` |

Abstractions made, and what the model leaves out.

## Verification

| Date | Constants | Distinct states | Result |
|---|---|---|---|

## Open questions
