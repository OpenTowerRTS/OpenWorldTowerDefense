---
id: CONV-testing
type: convention
status: draft
summary: How tests are named, organised and run, and how they trace back to spec rules.
---

# Testing conventions

1. Write tests from the spec before the code, and commit them first. Never edit a test to make code pass.
2. Name each test after the rule it checks: `INV2_CommandIsConsumedExactlyOnce`. One rule can have several tests.
3. EditMode tests for systems and logic: build a `World`, register only the systems under test, tick it,
   assert on components, commands and events. PlayMode only for integration, physics and UI.
4. Test assemblies are Editor-only asmdefs under `Assets/Tests/`, referencing `Game.Runtime`.
5. Drive multi-clock behaviour explicitly: call `World.Update` and `World.FixedUpdate` in the order the
   case needs (for example two fixed ticks in one frame) instead of waiting for real frames.
6. For a tier 2 spec, turn every TLC counterexample that revealed a real bug into a regression test that
   replays the same tick order.
7. UI automation: PlayMode tests with the Input System `InputTestFixture` to simulate input.
8. Tier 1 property tests use FsCheck 3.x (netstandard2.0) with FSharp.Core, both Editor-only DLLs in the
   test assembly. Not installed yet.
9. Before handing off: tests for the touched area pass; the full suite passes before a PR.
   Run with `unity test . --mode EditMode` (or `--mode PlayMode`).
10. Allow a one-tick delay: removing a component during iteration can push another entity to the next
    tick (ADR-004, components represent state). Tick until the expected state, with a small upper bound,
    instead of asserting that every entity finishes in the same tick.

11. Cover timing in EditMode first. For movement or anything else driven by both clocks, tick frames and
    physics by hand at several frame rates (at least 30, 60, 144, 350 and 1000 frames per second),
    standing in for physics by moving the transform by velocity times the physics step. It is
    deterministic and needs no window.
12. Play-tests are as faithful as possible: drive the game through its real input path (simulated clicks
    and keys through the Input System), at real frame rates. Run each scenario at 60 frames per second
    and uncapped (`unity command runtime set_target_frame_rate`) and check the measured frame rate.
    Record state every frame with a runtime hook, not CLI polling, and watch the motion, not only the
    end: flag oscillation (velocity flipping direction), no progress for 0.5 s, and arrival taking more
    than twice distance divided by speed. Arriving is not a pass by itself.
13. Measure, don't assume. When the game misbehaves and a test does not, record the real runtime values
    (positions including z, components, physics settings) before guessing at a cause.

References: [Unity Test Framework](https://docs.unity3d.com/Manual/test-framework/edit-mode-vs-play-mode-tests.html),
[Anthropic: Claude Code best practices](https://www.anthropic.com/engineering/claude-code-best-practices).
