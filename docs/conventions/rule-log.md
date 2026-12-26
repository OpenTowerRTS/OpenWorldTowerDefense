---
id: CONV-rule-log
type: convention
status: accepted
summary: Log of every agent rule added or removed, with the failure that triggered it.
---

# Rule log

Append one row per rule added, changed or removed (capture-rule skill). Rules without a real trigger
are candidates for pruning.

| Date | Change | Rule (short) | Lives in | Trigger and evidence |
|---|---|---|---|---|
| 2026-12-15 | added | Initial rule set | AGENTS.md, docs/conventions/* | Workflow setup (ADR-001) |
| 2026-12-17 | added | Talk plainly; never refer to something by ID alone | AGENTS.md -> Talking to the human | Human asked for personable, readable replies without bare IDs like "question Q123" |
| 2026-12-17 | changed | Delete replaced documents instead of marking them superseded | doc-sync skill, ADR template, `build_index.py --check` | Human: superseded docs make the docs folder confusing to read |
| 2026-12-17 | changed | Components may represent state; one owning system each; list allowed combinations | coding.md -> Design preferences (ADR-004) | Human rejected "no add/remove components as state"; the unit-drift bug (#44) is an unchecked invalid combination |
| 2026-12-17 | added | Systems receive services when created; no static service reads | coding.md -> Design preferences (ADR-005) | Cancel goes through a static field while queries use the injected path finder (#48) |
| 2026-12-17 | added | Only physics on FixedUpdate | coding.md -> Design preferences (ADR-003) | Human decision; cross-clock command buffer race |
| 2026-12-17 | added | Docs index check runs in CI | .github/workflows/unity-ci.yml | Human approved; docs and specs must never drift |
| 2026-12-17 | added | Comments say why, never history; as few as possible; self-explanatory code | AGENTS.md hard rule 6, coding.md -> Comments | Human preference |
| 2026-12-17 | added | Build small components and utilities, then combine them | AGENTS.md hard rule 6, coding.md -> Design preferences | Human preference: reuse of small pieces |
| 2026-12-17 | changed | doc-sync checks issue-linked Gaps/Planned, ADR compliance, page statuses; IDs described in reports | .agents/skills/doc-sync | Review of the skill after the docs restructure |
| 2026-12-17 | changed | capture-rule: human-stated rules count as evidence; ADR and engineering homes; ask before logging | .agents/skills/capture-rule | Review of the skill |
| 2026-12-17 | changed | tla-verify: verified only after human review; liveness properties need fairness | .agents/skills/tla-verify | Review of the skill |
| 2026-12-17 | added | Tests allow a one-tick delay after removals; tla.md liveness naming and fairness | testing.md, tla.md | Review of conventions after ADR-004 and the tla-verify update |
| 2026-12-18 | changed | Run tests in an open Editor through the pipeline package; focus the Editor yourself, never ask the human to click | AGENTS.md -> Commands, engineering.md -> Agent tooling | `unity test` failed with "already open in a running Editor"; the agent then asked the human to click the Editor. Human: "you should be able to do that without me" |
| 2026-12-18 | added | Cover timing in EditMode at several frame rates; faithful play-tests at real frame rates, watching the motion; measure before guessing | testing.md rules 11-13 | Units jittered in place at 350 frames per second; a throttled play-test sampling every 2 s passed it, and z was ruled out by reasoning until measured. Human: play-tests "should be as faithful as possible" |
| 2026-12-18 | added | Tell the human before play-tests that simulate input or take focus; don't run EditMode tests during Play mode | engineering.md -> Agent tooling | Play-tests took focus, the real mouse scrolled the camera, a test ran while the human was in Play mode. Human: "if you need to simulate mouse then you should tell me in advance" |
| 2026-12-18 | added | One issue per session; filter CLI output via JSON; cheaper model for mechanical delegated work; batch steps | AGENTS.md -> Token budget | One session for PR #67 used 31% of the plan limit, mostly from length, unfiltered output and a guess-driven debugging detour. Human: "too much consumption"; asked to add the lessons to the agent files |
| 2026-12-18 | added | Don't assume frame delta time matches physics movement; decide "reached" from actual position; movement is 2D (x, y only) | coding.md -> Design preferences | Units jittered in place at high frame rates: an overshoot prediction used frame delta time, and path points at z = -0.0417 kept a 3D distance from converging. Human asked to add the lessons to the agent files |
| 2026-12-18 | added | Unity bridge MonoBehaviours are named `<Name>Service`; "System" means ECS systems only | coding.md rule 7 | In review the human read `new BuildingSystem(BuildingSystemManager, ...)` as one system replacing another. Human: naming Unity bridges and MonoBehaviour "systems" with Service makes sense |
| 2026-12-22 | added | One pull request does one thing (one issue or one change); one change per parallel session | AGENTS.md -> Hard rules 8 | PR #70 combined system registration (#50) and moving selection out of the World (#51), because the orchestrating agent gave one session both issues as one task. Human: "One PR should only do one thing unless specified otherwise. We should add this to the rule book" |
| 2026-12-23 | added | Squash each PR to one commit whose message matches the PR description; keep it one commit after review fixes | AGENTS.md -> Hard rules 7 | Human: "Every PR should have one commit eventually... I will squash merge by default and I don't want to combined description from each commit into a long one" |
| 2026-12-23 | added | No pass-through wrapper functions; less code for the same behaviour | AGENTS.md -> Hard rules 6 | PR #72 review: `OnEntityUnregistering` only forwarded to `CancelSearch`, and `CancelSearch`/`CancelPath` overlapped. Human: "Avoid writing wrapper function if possible... Code is liability" |
| 2026-12-23 | added | Cyclomatic complexity at most 10 per method, measured with lizard | coding.md rule 9 | Human asked for a complexity rule. `dotnet format` cannot check it: CA1502 and CA1822 set to warning reported nothing, because the analyzers do not load on Unity's project. Measured: one method over 10 (`PhysicSyncSystem.FixedUpdate`, 14) |
| 2026-12-23 | changed | Systems talk through commands and events; direct call only to an owning system when same-frame | coding.md rule 3 | Rule said systems never call each other; PR #72 (ADR-004) allows same-frame calls to an owner |
| 2026-12-23 | added | Systems get other systems at creation (no lookup by type); systems hold no gameplay state; only movement requests paths | coding.md -> Design preferences | Selection lived in the World (#51); PR #70 removed `GetSystem`; PR #72 design review. Human agreed in review of #70 and #72 |
| 2026-12-26 | added | Agree on the approach in five lines or less, with a simpler option, before code that adds a component field, a helper file or new knowledge for a system | workflow.md -> Design checks; pointer in AGENTS.md -> Workflow | PR #79: physics sync knew about paths and walked them on every step, because corners had to stay unchanged and nobody asked the human whether that mattered. Human: "why did you come up with such complicated solution for an easy problem?" |
| 2026-12-26 | added | Ask the human before building around a requirement that causes most of the complexity | workflow.md -> Design checks | PR #79: dropping "never slow down at corners" removed most of the code |
| 2026-12-26 | added | Every review also asks for a simpler design; go back to the design when review fixes add special cases | workflow.md -> Design checks | PR #79: two AI reviews checked only correctness, and each finding was patched separately |
| 2026-12-26 | added | The system that sets a value decides its limits; the one that applies it follows them | coding.md -> Design preferences | PR #79 review. Human: "why would this be a decision PhysicSync has to make?" |
