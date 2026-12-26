---
id: SPEC-unit-movement
type: spec
status: verified
tier: 2
summary: How a move order reaches units, replaces the current order at once, waits for its path, and how a unit walks the path and stops.
code:
    [
        Assets/Scripts/Input/PlayerInputHandler.cs,
        Assets/Scripts/Command/MoveCommand.cs,
        Assets/Scripts/Event/PathFoundEvent.cs,
        Assets/Scripts/Interface/System/IPathRequests.cs,
        Assets/Scripts/Interface/System/IWalker.cs,
        Assets/Scripts/System/MovementCommandProcessingSystem.cs,
        Assets/Scripts/System/PathFindingSystem.cs,
        Assets/Scripts/System/PathFollowingSystem.cs,
        Assets/Scripts/System/MovementResolutionSystem.cs,
        Assets/Scripts/System/PhysicSyncSystem.cs,
        Assets/Scripts/Monobehaviour/DefaultPathFinder.cs,
        Assets/Scripts/Navigation/PathQueryPool.cs,
        Assets/Scripts/Navigation/IPathSearchAgent.cs,
        Assets/Scripts/WorldState/World.cs,
    ]
tests: [Assets/Tests/Movement/MoveOrderTests.cs, Assets/Tests/Movement/PathFollowingFrameRateTests.cs, Assets/Tests/Movement/PathQueryPoolTests.cs, Assets/Tests/Movement/NavMeshPathFinderTests.cs, Assets/Tests/Movement/ArrivalTests.cs]
related: [DES-unit-movement, ARCH-navigation, ADR-004, ADR-009, SPEC-world-loop]
---

# Spec: Unit movement

## Scope

Covers a move order from the click to the unit stopping: who takes it, replacing the current order,
waiting for the path, ignoring unreachable orders, walking the path and arriving. Does not cover: going as close as possible to an
unreachable point, formations, re-routing around a newly placed building, feedback for an ignored order
(all planned in `docs/design/unit-movement.md`), or outcome callbacks (ADR-009).

## Terms

- **Unit**: an entity that can move. Buildings and other entities without movement are not units.
- **Order**: one move order for one unit, to one destination. A click with several units selected gives
  each unit its own order.
- **Waiting**: the unit's order has no path yet.
- **Walking**: the unit's order has a path and the unit follows it.
- **Unreachable**: the path search found no complete path to the destination.
- **Stopped**: the unit's velocity is zero.

## Rules

### Taking an order

- **R-1** An order goes to the entities selected at the moment of the click. Changing the selection
  afterwards does not change who gets it.
- **R-2** Only units take an order. If the selection mixes units with entities that cannot move, such
  as a building, the units take the order and the others ignore it.
- **R-3** If a unit gets several orders in the same frame, the last one counts and the others are
  replaced.

### Replacing and waiting

- **R-4** A new order replaces the unit's current order at once, whether that order is waiting or
  walking. The unit stops. The earlier order's path is never used, however far its search has got
  (queued, running, or finished but not yet read).
- **R-5** While its order waits for a path, the unit stays stopped.
- **R-6** When the path is found, the unit starts walking it.
- **R-7** When the destination is unreachable, the order is ignored and the unit stays stopped.
- **R-8** A path search that fails for any reason, including an invalid result, counts as unreachable.

### Walking and arriving

- **R-9** A walking unit moves at its maximum speed toward the next point of its path. It reaches every
  point in order, and never cuts a corner or moves itself past one, at any frame rate and also after a
  single slow frame. For that, its last step to a point may be slower, and it may rest on the point
  until the next frame.
- **R-10** Only x and y count. The depth (z) of the destination and path points is ignored.
- **R-11** The unit arrives when it is within its arrival radius of the destination, or once it has
  reached the last point of its path. It then stops and the order ends.
- **R-12** The path avoids the buildings and obstacles that exist when it is found.

### Removal

- **R-13** When a unit is removed, its order ends and its path search is cancelled. A path result that
  arrives for it afterwards is ignored and causes no error.

### Coming to rest

- **R-14** A unit never moves itself past the end of its path. It comes to rest within its arrival radius
  of the destination, or of the last point of its path, at any frame rate and also after a single slow
  frame.

## Invariants

They hold for any order of clicks, path results, arrivals and frame rates.

- **INV-1** A unit that is not walking is stopped.
- **INV-2** A unit has at most one order.
- **INV-3** Every order ends in exactly one way: arrived, ignored (unreachable), replaced by a newer
  order, or ended because the unit was removed. No order waits forever, as long as the path search
  always answers.
- **INV-4** An entity that cannot move never has an order.
- **INV-5** No sequence or timing of orders and path results causes an error.

## Allowed combinations

Movement is tracked by three state components (ADR-004). For a unit these are the only allowed
combinations; any other one is a bug.

| State | Movement target | Path | Path request |
|---|---|---|---|
| Idle | no | no | no |
| Waiting | no | no | yes, or no for at most one frame after the path is found |
| Walking | yes | yes | no |

An entity that cannot move has none of the three (INV-4).

Forbidden examples: a path with no movement target (the unit drifts), a movement target with no path
(the unit never moves or never stops), a path request alongside a path (two orders at once).

## Examples

- **R-1**: Given units A and B selected, when the player clicks a destination and then deselects B before
  the order is processed, both A and B get the order.
- **R-2**: Given a unit and a building selected, when the player clicks open ground, the unit walks there
  and the building has no order.
- **R-2, INV-4, INV-5**: Given only a building selected, when the player clicks open ground, nothing
  happens and no error occurs.
- **R-3**: Given a stopped unit, when two orders for it arrive in one frame (to X, then to Y), it walks to
  Y and never toward X.
- **R-4, R-5**: Given a unit walking to X, when an order to Y arrives, the unit stops at once and stays
  stopped until the path to Y is found.
- **R-4, INV-5**: Given a unit with an order to X whose search is still queued, when an order to Y
  arrives, no error occurs and the unit walks to Y. The same holds when the search for X is running, and
  when it has finished but has not been read.
- **R-6**: Given a waiting unit, when its path is found, it walks along it to the destination.
- **R-7, INV-1**: Given a unit walking to X, when an order to an unreachable Y arrives, the unit stops and
  stays stopped; it does not go on to X.
- **R-7**: Given a stopped unit, when an order to an unreachable point arrives, it stays stopped.
- **R-8, INV-3**: Given an order whose search returns an invalid path, the order is ignored and no
  longer waits.
- **R-9**: Given a hairpin path, at 30, 60, 144 and 500 frames per second, the unit reaches the corner
  before turning back.
- **R-9**: Given a unit about to reach a corner, when one frame takes much longer than the others, the
  unit rests on the corner and turns on the next frame.
- **R-10**: Given path points at a different depth than the unit, the unit still reaches the destination
  and stops.
- **R-11**: Given a unit already within its arrival radius of the destination, when the path is found,
  it stops at once and the order ends as arrived.
- **R-13, INV-5**: Given a unit whose path search is running, when the unit is removed and the result
  arrives later, no error occurs and nothing moves.
- **R-14**: Given a unit about to arrive, when one frame takes much longer than the others, the unit
  still stops within its arrival radius of the destination, neither short of it nor past it.

## Model (tier 2 only)

`specs/unit-movement/UnitMovement.tla`

| Code | Model |
|---|---|
| Click in `PlayerInputHandler` | action `Click` |
| `MovementCommandProcessingSystem.Update` | action `ProcessCommand` |
| `DefaultPathFinder` finishing a query | actions `PathFinderAnswer`, `PathFinderFail` |
| `PathFindingSystem.Update` | action `ReadPath` |
| `MovementResolutionSystem.Update` handling a found path | action `StartWalk` |
| `MovementResolutionSystem.Update` checking arrival | action `Arrive` |
| Removing an entity | action `Remove` |
| `INV-1` | invariant `INV_1_StoppedUnlessWalking` |
| `INV-2`, allowed combinations | invariant `INV_2_OneOrder` |
| `INV-3` | properties `PROP_3_EndsOnce`, `PROP_3_NoWaitForever` |
| `INV-4` | invariant `INV_4_NoOrderForBuildings` |
| `INV-5` | invariant `INV_5_NothingForRemoved` |

Abstractions: frames are left out (the world loop spec already bounds command delay); positions,
speed and path shape are left out, so walking and arriving (R-9 to R-12, R-14) are checked by tests only.
"No error" (INV-5) is modelled as nothing being left for a removed unit to act on.

## Verification

| Date | Constants | Distinct states | Result |
|---|---|---|---|
| 2026-12-18 | 2 units, 1 building, 3 clicks | 402,905 | Pass. With the old-path bug injected (a new order keeps the previous path), INV-2 fails. |
| 2026-12-22 | 2 units, 1 building, 3 clicks | 592,014 | Pass, with walking starting up to one frame after the path is found. With a new order's result read before the earlier found path is dropped, INV-2 fails. |
| 2026-12-25 | 2 units, 1 building, 3 clicks | 592,014 | Pass. Model unchanged: not passing a path point (R-9, R-14) is about positions, which the model leaves out. |

## Open questions

None. Decided in review: a new order replaces the current one at once and the unit stops while the path
is searched; tier 2, with a TLA+ model of order, path result, arrival and removal checking INV-1 to INV-3;
outcome callbacks (ADR-009) stay out until a caller needs them.
