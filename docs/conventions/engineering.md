---
id: CONV-engineering
type: convention
status: draft
summary: Environment, team, CI as it runs today, and engineering goals not yet in place.
---

# Engineering

## Environment

Unity 6000.3.14f1, C#, VS Code. Single-player. A two-person team, including an artist.

## Agent tooling (install per person)

- **Unity's agent plugin** (Unity Technologies): Unity skills for coding agents (Unity command-line tool,
  2D physics, navigation, UI, packages). Installed per user, not in the repo. Versions exist for Claude
  Code, Codex and Antigravity: see https://github.com/Unity-Technologies/unity-agent-plugin.
- **Unity command-line tool** (`unity`): runs tests (`unity test . --mode EditMode`) when no Editor has
  the project open; `unity test` refuses otherwise.
- **Working with an open Editor**, through the Unity pipeline package (`com.unity.pipeline`): `unity status`
  shows whether the Editor is connected. Compile with `unity recompile .`, run tests with
  `unity command test run --filter <assembly> --filter-type Assembly`, read errors with
  `unity command console get --level error`, play with `unity command editor.playmode start|stop`.
  Never ask the human to click the Editor: it imports file and package changes only when focused, so
  bring it forward yourself, with `unity recompile . --focus`, or before the pipeline package has loaded
  with `(New-Object -ComObject WScript.Shell).AppActivate(<Editor PID>)` in PowerShell.
- **Tell the human before a play-test that simulates mouse or keyboard input or brings Unity to the
  front**: it takes focus, and while Unity has focus the real mouse also reaches the game (a cursor at
  the screen edge scrolls the camera). Before running EditMode tests, check that the Editor is not in
  Play mode (`unity command runtime status`); if it is, wait or ask.
- **Python 3.12** for `tools/`, **Java 11+** for TLC, **GitHub CLI** (`gh`) for issues.
- After cloning, Claude Code users run `python tools/link_skills.py` once.

## CI today (`.github/workflows/unity-ci.yml`)

Runs on pull requests and the merge queue:

- Docs: `python tools/build_index.py --check` on every run (docs, specs and index in sync).
- When `Assets/` or the workflow changes:
  - Lint: `dotnet format Game.Runtime.csproj --verify-no-changes`.
  - Complexity: `python -m lizard Assets/Scripts -l csharp -C 10 -w` fails on any method over
    cyclomatic complexity 10 (coding rule 9).
  - EditMode and PlayMode tests (game-ci), with code coverage uploaded to Codecov.

Git LFS is set up for images and other binary assets (`.gitattributes`).

## Goals not yet in place (or not verified)

- Build artifacts from CI.
- Required approval before merging to `main` (a GitHub setting; not visible from the repo).

No Make-based workflow.
