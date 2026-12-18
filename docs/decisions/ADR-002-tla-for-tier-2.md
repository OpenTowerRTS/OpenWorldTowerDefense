---
id: ADR-002
type: decision
status: accepted
summary: Use TLA+ (TLC) for tier 2 specs only; do not use Lean.
related: [ADR-001, ARCH-overview]
---

# ADR-002: TLA+ for tier 2 specs, no Lean

Date: 2026-12-15

## Context

The game loop uses double-buffered commands and events swapped across two Unity clocks (`Update` and
`FixedUpdate`), gated by version counters. Bugs here depend on the order of ticks and inputs, which
example tests rarely cover. Lean was also considered for proving properties.

## Decision

- Model tier 2 specs in TLA+ and check them with TLC (`tools/tlc.py`). Tier 2 is for systems where a bug
  can be described as "it breaks only when X and Y happen in the same frame or in an unlucky order":
  command/event buffers, system ordering, AI state machines, reservations, save/load, networking.
- Do not use Lean. Numeric properties (damage, economy) use property-based tests (tier 1) instead.

## Consequences

- Java 11+ is required to run TLC; `tools/tlc.py` downloads `tla2tools.jar` on first use.
- Models stay small and are kept in step with the spec by the tla-verify and doc-sync skills.
