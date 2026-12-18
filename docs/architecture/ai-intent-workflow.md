---
id: ARCH-ai-intent-workflow
type: architecture
status: draft
summary: Planned split between AI decisions, intent control and workflow execution, and how they turn into commands.
related: [ARCH-commands-events, DES-worker-ai, ADR-010]
---

# AI, intent and workflow

Planned, not built on `main`. A one-worker prototype using a Unity Behavior graph exists on the
`AIFoundation` branch.

## Intended

Three separate responsibilities:

| Layer | Responsibility |
|---|---|
| AI decision | Scores candidate actions (utility style) and picks what a unit wants to do: an **intent** |
| Intent control | Validates, prioritises, accepts or rejects intents, and interrupts the active one. Player orders also arrive here as intents. |
| Workflow | Carries out an accepted intent as a sequence of **states** |

From intent to result:

1. AI or a player order proposes an intent.
2. Intent control decides whether it becomes active and what happens to the current one.
3. The accepted intent selects the unit's state.
4. **The state issues the command.** An AI intent never creates a command directly. A player order
   interrupts the AI intent explicitly and then issues its command directly, without workflow states.
5. Systems carry out the command and report one definitive outcome.
6. The workflow reacts: moves to the next state, handles failure, cleans up.

**State vs workflow:** a state is one behaviour context (for example "move to target"); a workflow says
how states connect to fulfil an intent. Unit types can share states but have different workflows. The
state machine never makes strategic decisions; those belong to the AI layer.

**Representation:** capabilities are components, not one large AI-state component. An intent is an
`IntentType` plus payload components, and pattern matching in an intent-processing system is fine. No
class hierarchy unless a real problem needs one. An intent ID may link workflow success or failure back
to the intent.

**Unity Behavior** implements workflows; utility scoring is our own code and hands the chosen intent to
the graph (ADR-010). Behavior nodes never
move transforms or change Unity-side game state directly, never bypass the ECS, and intent control
stays separate.

**Interruption** belongs to intent control, so individual commands do not need to know about conflicts.
When a player intent is verified done, the AI decides again.

## Example: worker harvest (technical flow)

AI picks "harvest" -> intent accepted -> worker enters the move state -> state issues a move command ->
navigation finds a path -> movement reports an outcome -> workflow advances to the gather state (or
handles failure) -> later states move to a depot and deposit -> workflow reports the intent fulfilled.

## Cautions

Do not merge intent, state, workflow and command into one abstraction. Commands never make strategic
decisions. Keep the first version small and prove it on the worker harvest loop.
