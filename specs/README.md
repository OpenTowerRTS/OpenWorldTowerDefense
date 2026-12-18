# Specs

One folder per feature, `specs/<feature>/`:

```
specs/<feature>/
  spec.md          # from _templates/spec.md: header, rules (R-n), invariants (INV-n), examples
  <Module>.tla     # tier 2 only: TLA+ model, from _templates/Template.tla
  <Module>.cfg     # tier 2 only: TLC configuration
```

- Rules and invariants are list items that start with their ID: `- **R-1** ...`, `- **INV-1** ...`.
  IDs are never reused; a removed rule keeps its line, marked `(removed)`.
- Code cites rules as `// Spec: SPEC-<feature> INV-1`. Tests are named after them: `INV1_<Behaviour>`.
- `python tools/build_index.py --check` verifies that citations resolve and, for specs marked
  `implemented` or `tested`, that every rule has a test in the files the spec lists.
- Status lifecycle and tiers: `docs/conventions/workflow.md`.
