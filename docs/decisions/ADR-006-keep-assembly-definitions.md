---
id: ADR-006
type: decision
status: accepted
summary: Keep the Game.Runtime assembly definition and the test assemblies, because tests need them.
related: [ARCH-unity-integration]
---

# ADR-006: Keep assembly definitions

Date: 2026-12-17

## Context

The handoff preferred avoiding assembly definitions because they add package-reference friction. The
repo has `Game.Runtime` for game code and Editor-only test assemblies. Unity Test Framework tests need an
assembly definition that references the code under test.

## Options

1. Remove them: no reference friction, but tests cannot reference game code cleanly.
2. Keep them: tests work; each new package the game code uses must be added as a reference.

## Decision

Option 2. Create further assembly definitions only when tests or a real separation need them.

## Consequences

Adding a package used by game code means adding its reference to `Game.Runtime.asmdef` (through the Editor).
