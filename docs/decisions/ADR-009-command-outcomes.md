---
id: ADR-009
type: decision
status: accepted
summary: Each per-unit activity ends in exactly one outcome (succeeded, failed or cancelled), delivered by direct callback the moment a system decides it; group orders split into one activity per unit.
related: [ARCH-commands-events, ARCH-ai-intent-workflow]
---

# ADR-009: Commands, activities and outcomes

Date: 2026-12-17

## Context

Workflow steps (and later player feedback) need to know when a command has finished and how. A
prototype on the `AIFoundation` branch has `OutcomeEvent`, `ActivityResult` (Succeeded, Failed,
Cancelled) and `ActivityOutcomeBus`, which calls back whoever registered for an activity ID.

## Decision

- **One activity, one outcome.** Every activity ends in exactly one outcome: succeeded, failed or
  cancelled. Never zero, never two. Cancellation is its own result, because a waiting workflow usually
  reacts differently to "interrupted" than to "failed".
- **Group orders.** Input may send one command for several units (one `MoveCommand` for a group).
  Command processing splits it into one activity per unit, each with its own activity ID and outcome.
- **Delivery.** The system that decides the outcome delivers it at that moment, as a direct callback to
  whoever registered for that activity ID. Outcomes are not routed through another system first.
- **Cleanup.** A registration is removed once its outcome is delivered, and when its entity is removed
  (for example a unit that dies mid-action), so no callback is left waiting forever.
- **Publish/subscribe `EventBus`:** kept for now as infrastructure that may find a use. Delete it if it
  is still unused when it gets in the way; it is small and easy to rewrite.

## Consequences

- A callback runs inside the deciding system's update. It must not structurally change the components
  that system is iterating, or it accepts the one-tick delay from ADR-004.
- Activity IDs must be unique per World.
- Work: callback cleanup ([#65](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/65)).
