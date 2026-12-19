---
id: SPEC-world-loop
type: spec
status: verified
tier: 0
summary: The World's update loop: which phases run on which clock, when commands and events are read, and that each is read in exactly one frame.
code: [Assets/Scripts/WorldState/World.cs, Assets/Scripts/WorldState/WorldPhase.cs, Assets/Scripts/WorldState/CommandBuffer.cs, Assets/Scripts/WorldState/EventBuffer.cs, Assets/Scripts/WorldState/GameBootstrap.cs]
tests: [Assets/Tests/WorldLoop/WorldLoopTests.cs]
related: [ADR-003, ARCH-ecs-world, ARCH-commands-events]
---

# Spec: World update loop

## Scope

Covers `World.Update`, `World.FixedUpdate`, the four phases and the swaps of the command and event
buffers. Does not cover what any single system does, how systems are created (ADR-005), or outcomes
(ADR-009).

## Terms

- **Frame N**: starts when the World's Nth `Update` starts and lasts until the next one starts.
- **Physics tick**: one call to `World.FixedUpdate`. Unity runs zero, one or several per frame.
- **Arrives**: is added by anyone, whether player input, UI or a system.
- **Processed**: returned to the systems that ask for commands or events of its type.

## Rules

- **R-1** Each frame runs three phases in this order: Command processing, Event processing,
  Presentation. Each system in them gets `Update` with the frame's delta time.
- **R-2** A physics tick runs only the Simulation phase, with the fixed delta time.
- **R-3** Every frame runs all its phases, whether or not a physics tick happened during the frame before.
- **R-4** There are exactly four phases. The grid map system runs in Command processing.

## Invariants

The core guarantees. They hold for any mix of frames and physics ticks.

- **INV-1** Every command and every event is processed exactly once.
- **INV-2** A command or event that arrives in frame N is processed no later than frame N+1.

## Examples

- **R-1**: Given systems A (Command processing), B (Event processing), C (Presentation), when a frame
  runs, they are called A, B, C.
- **R-2**: Given a system in Event processing, when a physics tick runs, it is not called.
- **R-3**: Given no physics tick during frame 1, every system in the three frame phases is called in
  both frame 1 and frame 2.
- **INV-1, INV-2**: Given a move order that arrives in frame 1, it is processed once, in frame 1 or 2,
  and never again.
- **INV-1, INV-2**: Given a Command-processing system that sends an event in frame 1, a Presentation
  system processes it once, in frame 1 or 2, and never again.
- **INV-1, INV-2**: Given a command that arrives in frame 1 and three physics ticks during frame 1, it is
  processed once, in frame 1 or 2.
- **INV-1, INV-2**: Given a command that arrives in frame 1 and no physics tick at all, it is processed
  once, in frame 1 or 2.

## Open questions

None. Tier 0: with commands and events handled on one clock in a fixed order, there is no cross-clock
race left for a TLA+ model to check (ADR-003).
