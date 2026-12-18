---
id: CONV-tla
type: convention
status: draft
summary: How TLA+ models are laid out, named, sized and run, and how they map to spec rules.
related: [ADR-002]
---

# TLA+ conventions

- One model per tier 2 spec: `specs/<feature>/<Module>.tla` and `<Module>.cfg`, module name = file name.
- Start from `specs/_templates/Template.tla`.
- Each spec invariant INV-n becomes a TLA+ definition `INV_n_<ShortName>`, listed under `INVARIANT` in the
  `.cfg`. Liveness rules become `PROP_n_<ShortName>` definitions, listed as `PROPERTY` entries; they need
  a fairness assumption in `Spec` (`WF_vars(Action)`), or TLC reports a trace where the system just stops.
- One action per step that can interleave in the game: input arriving, an `Update` tick, a `FixedUpdate`
  tick, one system running. Name actions after the code they model (`FixedUpdateTick`).
- Abstract data: model entities, commands and events as small sets of IDs or counters.
- Keep constants tiny (2-3 of each). Bound unbounded counters with a `CONSTRAINT`.
- Add a short comment above each action naming the C# method it models.
- Run with `python tools/tlc.py <path>.tla`. It hides the state dump and prints only the summary or the
  counterexample. TLC metadata goes to `tools/.cache/`, which git ignores.
