---
name: capture-rule
description: Turns a discovered failure into a lasting rule so agents do not repeat it. Use when an agent makes the same mistake twice, when a human corrects an agent's approach, when a tool or Unity behaves in a surprising way that cost time, or when asked to add or prune a rule.
---

# capture-rule

A rule is worth adding only if it prevents a real, observed failure. Rules cost tokens in every session
that loads them, so put each one in the narrowest place that still catches the failure.

## Steps

1. **State the failure in one or two sentences:** what happened, what should have happened, and the
   evidence (error text, commit, file and line). No evidence, no rule. A rule the human states directly
   ("from now on...", "I want a rule that...") counts as evidence: quote it.

2. **Prefer automation over prose.** Could one of these enforce it instead of a sentence?
   `.editorconfig` or analyzer severity, a test, a `tools/build_index.py --check` rule, a deny rule in
   `.claude/settings.json`, a CI step. If yes, propose that instead of a sentence, then continue at step 5.

3. **Pick the narrowest home:**

   | The rule applies to | Put it in |
   |---|---|
   | Every task in every session | `AGENTS.md` -> Hard rules (keep AGENTS.md under ~150 lines) |
   | An architecture choice (how the game is built) | A decision record in `docs/decisions/`; the matching convention cites it |
   | One area of the code | `docs/conventions/coding.md`, `testing.md` or `tla.md` |
   | Environment, tooling or CI | `docs/conventions/engineering.md` |
   | One workflow step | The skill for that step (`.agents/skills/<name>/SKILL.md`) |
   | One system or feature | That feature's spec or design doc |
   | Only Claude Code | `CLAUDE.md`, below the import line |

4. **Write the rule** as one imperative line plus a short reason, for example:
   `Read Unity YAML by searching for a GUID, never whole - scene files are 5-50k lines.`
   Say what to do, not only what to avoid. Check that no existing rule already covers it; if one does,
   sharpen that rule instead of adding a second.

5. **Get approval.** If the human gave the rule, the request is the approval. Otherwise show the exact
   diff and ask. Rules change only with human approval.

6. **Save and log it** in `docs/conventions/rule-log.md`: date, added/changed/removed, rule, where it
   lives, trigger and evidence. Then run the doc-sync skill.

## Pruning

When asked to prune, or when a home file grows past its budget: list rules with no logged trigger in
the last few months, rules now enforced by automation, and duplicates. Propose removals; do not delete
without approval. Mark removals in the rule log.
