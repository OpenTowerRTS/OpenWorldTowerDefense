---
id: ARCH-unity-integration
type: architecture
status: draft
summary: The boundary between ECS gameplay data and Unity: entity views, authoring, physics authority, UI and presentation assets, assemblies.
code: [Assets/Scripts/Monobehaviour/EntityView.cs, Assets/Scripts/Interface/Component/IComponentAuthor.cs, Assets/Scripts/System/PhysicSyncSystem.cs, Assets/Scripts/System/HealthUISystem.cs, Assets/Scripts/Game.Runtime.asmdef]
related: [ARCH-ecs-world, ARCH-navigation]
---

# Unity integration

## Intended

- **ECS components own gameplay state.** Unity objects are the interface to the engine.
- **`EntityView`** is a narrow bridge between an entity and its Unity object. It must not collect
  gameplay responsibilities.
- **Component authors** turn data set up in the Editor into ECS components.
- **Unity owns position** (ADR-008, the World holds gameplay data only). There is no `TransformComponent`.
- **UI and presentation assets stay outside ECS data** (ADR-008): components hold asset IDs at most.
  For example, a selected unit's portrait is resolved by the UI layer from the unit's data. Keep these
  apart: presentation-only references, gameplay data the simulation needs, and asset IDs used to look up
  presentation resources.
- Gameplay rules stay independent from presentation where practical.
- Keep the `Game.Runtime` and test assembly definitions; add more only when needed
  (ADR-006, keep assembly definitions).
- **Systems report results; Unity-side bridges react.** A system does not change input modes or create
  Unity objects for its caller; it reports an outcome, and a bridge acts on it.

## Today

- `EntityView` registers its object with the World; `Author/*Author.cs` scripts add components.
- **Movement authority:** ECS systems compute velocity; `PhysicSyncSystem` writes it to
  `Rigidbody2D.linearVelocity`, limited so the unit does not pass the point set with it; Unity physics
  moves the object; systems read `transform.position` back for distance checks. So Unity holds position, and ECS holds velocity and targets.
- `HealthUISystem` reads health components and updates each object's health bar: presentation reads ECS,
  never the other way round.
- `PlayerInputHandler` and `BuildingService` are `MonoBehaviour`s; `BuildingSystem` switches the
  input mode on `PlayerInputHandler` directly.
- Assemblies: `Game.Runtime` for game code and an Editor-only test assembly.

## Gaps

- `BuildingSystem` instantiates building prefabs and changes the input mode directly, because the input
  handler sends a command and cannot learn whether it worked. Planned: `BuildingSystem` reports
  "placed" or "rejected" as an outcome, and a bridge creates the view and leaves placement mode. A good
  first user of the outcome mechanism, before worker AI depends on it.
