---
name: doc-sync
description: Keeps specs, docs, tests and code consistent after any change. Use at the end of every task that touched code, a spec, a design doc or a decision record, and whenever asked to check for drift between documentation and implementation.
---

# doc-sync

Specs and docs must never drift from the code. This skill finds every document affected by a change,
updates what can be updated mechanically, and reports anything that needs a human decision.

## Steps

1. **List the change set.** `git status --short` and `git diff --name-only` (plus `--cached`).
   Ignore files under the paths AGENTS.md says never to read.

2. **Find the governing documents.** For each changed file, search `docs/INDEX.md` for its path.
   The index lists, for each spec, the code and test files it governs (`code:` / `tests:` headers).
   Do not scan `docs/` or `specs/` directly.

3. **Check each affected document**, by kind of change:

   | Changed | Check |
   |---|---|
   | Code under a spec | Behaviour still matches every R-/INV- rule. `// Spec:` citations point at rules that still exist. The spec's `code:` list is complete. |
   | Tests | Each test name maps to a rule ID. The spec's `tests:` list is complete. |
   | A spec | Tests exist for every new or changed rule; tests and citations for removed rules are gone. For `tier: 2`, the `.tla` model reflects the change and has been re-checked (tla-verify skill). |
   | A design doc or ADR | Specs and architecture pages that depend on it still agree. See "Replacing a document" below. |
   | Code listed by an architecture page | The page's "Today" section still describes it. Decision records the page cites still hold. |
   | Code that an accepted ADR governs | The code does not contradict the decision. If it does, report it under "Needs decision". |
   | A fix or feature for a GitHub issue | Find the issue number in the branch name, commit messages or task, then search `docs/` for `issues/<n>)`. Every page that links that issue is updated: a fixed gap is removed from "Gaps"; a built item moves from "Planned" to "Behaviour today" (or "Today"). |

4. **Fix mechanical drift directly:** header lists (`code:`, `tests:`, `related:`), stale paths, renamed IDs,
   status fields (see lifecycle below), wording that describes the old code.

5. **Never resolve a behavioural conflict yourself.** If the code does something the spec does not allow
   (or the other way round), do not edit either one. List it under "Needs decision" in the report.

6. **Rebuild and check the index:**
   ```
   python tools/build_index.py
   python tools/build_index.py --check
   ```
   `--check` also verifies that header paths exist and that every `// Spec:` citation names a real rule.
   Fix what it reports, or list it under "Needs decision".

7. **Report** in this shape, and nothing longer. Every ID gets a few words saying what it is
   (for example "SPEC-movement (unit movement rules)"), per "Talking to the human" in AGENTS.md:
   ```
   doc-sync: <n> files changed, <n> documents checked
   Updated:        <doc> - <what changed>
   Needs decision: <doc (what it is)> vs <code/test> - <the disagreement>
   Index:          rebuilt, check passed | check failed: <reason>
   ```

## Replacing a document

The docs describe only what is true now. Nothing is kept with a "superseded" or "deprecated" status.

- When a decision, design or spec is replaced, **update it in place** if it is the same topic, or
  **delete it** and write the new one. Git history keeps the old version.
- A new ADR that replaces an old one says so in its Context section, in one line:
  `Replaces ADR-004 (use a global event bus): it hid ordering between systems.`
- Remove every reference to the deleted document (`related:` headers, links, the index).

## Status lifecycle

**Specs:** `draft -> reviewed -> verified -> implemented -> tested`

- A spec edit after `implemented` moves it back to `reviewed` until tests and code catch up.
- `verified` means: tier 0/1 reviewed by a human; tier 2 also passed TLC.
- Only a human moves a spec to `reviewed`. Agents may move it forward to `verified`, `implemented`
  or `tested` when the evidence exists (TLC passed, code merged, tests green).

**Design and architecture pages:** `draft -> reviewed`. Only a human moves a page to `reviewed`; an
agent edit that changes what a reviewed page says moves it back to `draft`.

**Decision records:** `proposed -> accepted`. Only a human accepts one.
