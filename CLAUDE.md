@AGENTS.md

## Claude Code only

- Skills live in `.agents/skills/` (shared with other agents). Claude Code reads them through links in
  `.claude/skills/`, created by `python tools/link_skills.py`. If a skill is missing, run that script and start a new session.
- `.claude/settings.json` blocks reads of build output and binaries. Do not work around a denied read.
- Prefer the Unity CLI and the `unity:using-unity` skills over a Unity MCP server.
- Hand verbose work (test triage, log reading, wide searches) to a subagent and keep only its summary.

# Compact instructions

When compacting, keep: the spec IDs and files in play, decisions made, open questions, and the current step of the workflow loop.
Drop: tool output, file contents already acted on, and search results.
