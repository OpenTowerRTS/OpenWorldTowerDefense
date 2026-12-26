# AGENTS.md

Instructions for every AI coding agent (Claude, Codex, Gemini, ...) working in this repo.
Keep this file short: rules here load in every session. Detail lives in the files it points to.

## Project

- Open-world tower defense / RTS. Unity **6000.3.14f1**, URP 17.3, 2D (tilemaps, sprites), NavMeshPlus for pathfinding.
- Gameplay runs on a **custom ECS-style `World`** (`Assets/Scripts/WorldState/World.cs`), not Unity Entities.
  The `com.unity.entities` package is installed but unused: do not write `Unity.Entities` code.
- Loop: input writes commands to a double-buffered `CommandBuffer`; systems emit events to a
  double-buffered `EventBuffer`. Each frame runs Command, EventProcessing, then Presentation on `Update`;
  only Simulation (physics sync) runs on `FixedUpdate`. Each command and event is processed exactly once,
  at most one frame after it arrives (`specs/world-loop/spec.md`).
  Overview: `docs/architecture/overview.md`.
- Assemblies: `Game.Runtime` (`Assets/Scripts`), tests in `Assets/Tests/` (Editor-only asmdefs).

## Talking to the human

- Write like a friendly teammate: plain, direct English, short sentences. No filler, no formal or ornate phrasing, no padding.
- Never refer to something by its ID alone. Say what it is, then the ID if useful:
  "the question about who cancels path requests (question 10)", not "question 10"; "the rule that every
  command is handled once (INV-1)", not "INV-1". The same goes for ADR numbers, spec IDs and labels from a file.
- Spell out abbreviations the first time, except everyday ones (UI, CI, API).
- Lead with the answer or the result, then the reasons. Use tables and lists only when they make it easier to read.

## Find things through the index

1. Read `docs/INDEX.md` first. It lists every doc and spec with id, status and one-line summary.
2. Open only the files it points to. Do not glob, list or scan `docs/` or `specs/` to find something.
3. Look up rules by ID with a search (`INV-3`, `R-2`, `ADR-004`), not by reading whole files.
4. To find the spec that governs a source file, search the index for the file path (spec headers list `code:`).

## Workflow: spec first

Design -> decision (ADR) -> spec -> tests -> code -> agent verify -> AI review -> human gate.
Full loop and "done" criteria: `docs/conventions/workflow.md`.

- No gameplay behaviour change without a spec. If code and spec disagree, stop and ask; never silently pick one.
- Tests are written from the spec before the code, and named after the rule ID they check.
- Before coding a change that adds a component field, a helper file, or something new for a system to know
  about, show the human the approach in five lines or less, with one simpler option (`workflow.md`, Design checks).
- Never edit a test or a spec just to make failing code pass.
- Every change that touches code, a spec or a doc ends with the **doc-sync** skill (`.agents/skills/doc-sync`).
- When something fails in a way a rule would have prevented, use the **capture-rule** skill.

## Commands

| Task | Command |
|---|---|
| Lint (CI runs this) | `dotnet format Game.Runtime.csproj --verify-no-changes` |
| Complexity check (CI runs this) | `python -m lizard Assets/Scripts -l csharp -C 10 -w` |
| Rebuild doc index | `python tools/build_index.py` (CI-style check: `--check`) |
| Model check a TLA+ spec | `python tools/tlc.py specs/<feature>/<Module>.tla` |
| Link skills for Claude | `python tools/link_skills.py` |
| Unity tests | Editor closed: `unity test . --mode EditMode` (or `--mode PlayMode`). Editor open: `unity command test run`. Never ask the human to click the Editor: see `docs/conventions/engineering.md`. |

## Hard rules

1. Read `ProjectSettings/ProjectVersion.txt` and `Packages/manifest.json` before using a Unity API. Use Unity 6 APIs. Never invent APIs.
2. Never hand-edit `.unity`, `.prefab`, `.asset` or `.meta` files. Change them through the Editor or Unity CLI. Never delete or regenerate `.meta` files.
3. Simulation logic stays in systems and plain C#; MonoBehaviours only bridge Unity (input, views, physics sync).
4. Code that implements a spec rule cites it: `// Spec: SPEC-<feature> INV-2`.
5. New code goes in a namespace. Follow `.editorconfig`; lint must pass.
6. Comments say why, never what or what changed: no history (no "used to", "fixed", dates, issue numbers).
   Prefer code clear enough to need no comment. Build small reusable pieces, then combine them.
   Never write a wrapper that only forwards to another function: call the target directly, so the
   stack stays easy to trace. If the same behaviour takes less code, write less: code is a liability.
7. Do not commit, push or open PRs unless the human asks. Commit freely while working, but before
   opening a PR squash the branch to one commit whose message matches the PR description, and keep it
   one commit after review fixes (amend, then `git push --force-with-lease`). PRs are squash-merged,
   so several commit messages would pile up in the merge commit.
8. One pull request does one thing: one issue or one change. Split unrelated changes into separate
   branches and PRs, and give a parallel session one change, unless the human asks to combine them.
   A mixed PR is harder to review and cannot be reverted in parts.

More rules by area, read when working there: `docs/conventions/coding.md`, `docs/conventions/testing.md`, `docs/conventions/tla.md`, `docs/conventions/engineering.md`.

## Token budget

- Never read: `Library/`, `Temp/`, `Logs/`, `obj/`, `CoverageResults/`, `UserSettings/`, `tools/.cache/`, `*.csproj`, `*.slnx`.
- Never read binaries: images, `.psd`, `.aseprite`, audio, models, `.dll`.
- Never read Unity YAML (`.unity`, `.prefab`, `.asset`, `.meta`, `ProjectSettings/*`) whole. Search it for a GUID or field instead.
- Search before reading; read line ranges, not whole files, when a file is over ~300 lines.
- Run tools through `tools/` scripts or filters so only failures and summaries come back. With the Unity
  CLI, ask for `--json` and extract counts and first error lines; never print stack traces, help pages or logs whole.
- Return summaries from long work (test triage, log review), not raw output.
- One issue per session: cost grows with conversation length. Finish, update `notes/handoff.md`, and let
  the human start a fresh session for the next issue.
- Give mechanical delegated work (driving the CLI, recording numbers) to a smaller, cheaper model when your tool allows it.
- Batch independent steps into one tool call or one parallel round.
