---
id: SPEC-unit-selection
type: spec
status: draft
tier: 0
summary: What happens to the player's selection when an entity is removed from the World.
design: DES-unit-selection
code: [Assets/Scripts/Input/PlayerSelection.cs, Assets/Scripts/System/SelectSystem.cs, Assets/Scripts/WorldState/World.cs]
tests: [Assets/Tests/Selection/SelectionTests.cs]
related: [ADR-008, SPEC-unit-movement]
---

# Spec: Unit selection

## Scope

Covers only how removing an entity affects the selection. Does not cover how clicks select and deselect
(DES-unit-selection), highlighting, or what happens to a removed unit's orders (SPEC-unit-movement).

## Terms

- **Selection**: the entities the player's next order goes to.
- **Removed**: the entity no longer exists in the World.

## Rules

- **R-1** If the clicked entity is removed before the click takes effect, the click does nothing: the
  selection stays as it was.

## Invariants

- **INV-1** The selection never contains a removed entity.

## Examples

- **INV-1**: Given unit A selected, when A is removed, the selection is empty straight away.
- **INV-1**: Given unit A selected, when unit B is removed, A stays selected.
- **R-1**: Given unit A selected, when the player clicks unit B and B is removed before the click takes
  effect, A stays selected.

## Open questions

None.
