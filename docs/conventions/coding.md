---
id: CONV-coding
type: convention
status: draft
summary: C# and Unity coding rules beyond what .editorconfig and dotnet format enforce.
---

# Coding conventions

Formatting and naming are enforced by `.editorconfig` and `dotnet format`; this page lists only what
tools cannot check. Add rules through the capture-rule skill.

1. Use Unity 6 APIs: `linearVelocity`, `linearDamping`, `FindFirstObjectByType`, `Awaitable`.
2. Systems own gameplay logic. MonoBehaviours only read input, drive views, and sync physics.
3. Systems communicate through the `CommandBuffer` and `EventBuffer`. The only direct call between
   systems is to a component's owning system when the change must happen in the same frame (ADR-004).
   Use `EventBus` only for immediate, presentation-level notifications.
4. Simulation must be deterministic: no `UnityEngine.Random`, `Time.time` or frame-rate-dependent values
   inside simulation systems. Take time from the tick argument and randomness from a seeded source.
5. `TryGetComponentFromEntity` returns a copy: use `GetComponentFromEntity` (ref) to modify a component.
6. Cite the spec rule a block implements: `// Spec: SPEC-<feature> INV-2`.
7. Use `[SerializeField] private` fields over public fields in MonoBehaviours.
   Name a MonoBehaviour that bridges to Unity `<Name>Service` (for example `NavMeshService`). "System"
   means an ECS system only: never put `System` or `SystemManager` in a MonoBehaviour's name.
8. Avoid allocations (LINQ, closures, `new List`) in per-tick paths of systems.
9. Keep each method's cyclomatic complexity at 10 or less; split a method that goes over. Measure with
   `python -m lizard Assets/Scripts -l csharp -C 10 -w` (the code-quality analyzers do not run on
   Unity's generated project, so `dotnet format` cannot check this). CI runs the same command.

## Comments

- Write code that does not need a comment: clear names, small methods, and types that say what they mean.
  Before adding a comment, try renaming or extracting a method instead.
- Use as few comments as possible. A comment states **why**, never what the code does.
- A comment **never** holds history: no "changed from", "used to", "fixed bug", "previously", "new
  version", dates, issue numbers or author names. Git and the decision records keep history.
- The spec citation (`// Spec: SPEC-<feature> INV-2`, rule 6) is the one required comment.

Example. Bad: `// Was a List before, changed to HashSet for #42` or `// Loop over entities`.
Good: `// Iterate backwards: removal swaps the last entity into this slot.`

## Design preferences

- Prefer simple, understandable designs. No speculative abstractions or extra layers without a real
  problem to solve (for example no `WorldBridge`-style wrapper, no `SpawnableDefinition` class hierarchy yet).
- **Build small, then combine.** Write small components and utilities that do one thing, then build
  bigger utilities by combining them, so the small pieces can be reused. Prefer composition to inheritance.
- Keep ownership and lifecycle explicit. The World is not a service locator.
- The system that sets a value also decides its limits; the system that applies it only follows them.
  For example, path following decides which point a unit must not pass, and physics sync only stops there.
- Do not force pure ECS where a Unity facility fits better.
- No registry or bootstrap scanning every tick.
- State is represented by adding and removing components (ADR-004, components represent state).
  Each state component has one system that adds and removes it. When several components track one
  process, the spec lists their allowed combinations.
- Systems receive services, and any other system they call, when they are created; they never read
  them from static fields or look them up by type (ADR-005, services are passed to systems).
- Systems hold no gameplay state. Anything that decides outcomes, is read by another system, or must
  survive a save lives in components. A system keeps only what it is given at creation, caches it can
  rebuild from components, and per-frame scratch data.
- Only movement requests paths. Other features issue a `MoveCommand` and wait for the move's outcome.
- Only physics runs on `FixedUpdate` (ADR-003). Movement logic on `Update` must not assume the frame's
  delta time matches how far physics moves a unit: physics moves it only on physics ticks. Decide
  "reached" from the unit's actual position (for example, it now moves away from the waypoint), not from
  a prediction based on delta time. When moving code between `Update` and `FixedUpdate`, look for any
  logic that depends on the time step.
- Movement and distances are 2D: use x and y only (`Vector2`). Navigation mesh path points sit at a small
  depth (z) and 2D physics never moves a unit in z, so a 3D distance or direction never converges.

References: [Unity C# style guide](https://unity.com/how-to/naming-and-code-style-tips-c-scripting-unity),
[PaulNonatomic/CodingStandards](https://github.com/PaulNonatomic/CodingStandards),
[scoyoc5/unity-ai-agent-rules](https://github.com/scoyoc5/unity-ai-agent-rules).
