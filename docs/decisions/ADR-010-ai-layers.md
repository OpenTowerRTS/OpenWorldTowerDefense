---
id: ADR-010
type: decision
status: accepted
summary: AI has three layers: utility-style AI decision picks an intent, intent control owns which intent is active, and a Unity Behavior workflow runs the steps; player orders interrupt explicitly and skip the workflow.
related: [ARCH-ai-intent-workflow, DES-worker-ai, ADR-009]
---

# ADR-010: AI decision, intent control and workflow

Date: 2026-12-17

## Context

Workers must run economy jobs on their own, and the player must be able to take over any unit. The
`AIFoundation` branch prototypes this with Unity Behavior (`com.unity.behavior` 1.0.17) and one worker.

## Decision

- **AI decision (utility style):** scores candidate actions and picks an intent, for example "harvest
  the nearest minerals". It never sends commands.
- **Intent control:** owns which intent each unit is running, and is the one place that replaces a
  unit's current work. A **player intent explicitly supersedes** an AI intent; the AI intent is
  interrupted, not silently overwritten. When the player intent is verified done, the AI decides again.
- **Workflow (Unity Behavior):** runs the steps of the active AI intent as states. **Only workflow
  states send commands for AI intents**, and each step waits for its activity's outcome (ADR-009).
- **Player orders skip the workflow.** A player order becomes a player intent in intent control, which
  interrupts the AI intent explicitly; the order's command is then issued directly, without a behaviour
  graph.
- The utility scoring is our own code; it hands the chosen intent to the behaviour graph. Whether the
  graph switches on a blackboard value or uses a custom node is settled when it is built.

## Consequences

- Player orders pass through intent control only for the interruption; they need no workflow states.
- The worker design page's "after a player order, the AI re-scores" follows from this.
