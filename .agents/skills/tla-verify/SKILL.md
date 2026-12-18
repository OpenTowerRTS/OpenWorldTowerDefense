---
name: tla-verify
description: Writes or updates the TLA+ model for a tier 2 spec and model-checks it with TLC. Use for specs marked tier 2 (ordering, concurrency, buffers, state machines, reservations), when a spec's rules change, or when asked to check a race condition.
---

# tla-verify

The model exists to find orderings a human would not test. It proves the *design* in the spec;
tests then tie the code to that design.

Style and modelling conventions: `docs/conventions/tla.md`. Starting point: `specs/_templates/Template.tla`.

## Steps

1. **Read the spec** (`specs/<feature>/spec.md`): its rules (R-n), invariants (INV-n) and the
   "Model" section that maps code to model. Read only the code files the spec's `code:` header lists.

2. **Write or update the model** in `specs/<feature>/<Module>.tla` with a `.cfg` beside it.
   - One TLA+ action per real-world step that can interleave (an `Update` tick, a `FixedUpdate` tick,
     an input arriving, a system running).
   - One TLA+ invariant per spec INV-n, named `INV_n_<ShortName>` so results map back to the spec.
   - Liveness ("something good eventually happens", for example every command is eventually handled) is a
     temporal property named `PROP_n_<ShortName>`, listed as a `PROPERTY` entry in the `.cfg`. It needs a
     fairness assumption in `Spec` (`WF_vars(Action)` for steps that must keep happening, such as ticks);
     without one TLC reports a useless trace where the system just stops.
   - Model only what the invariants need. Abstract payloads to IDs or counts.
   - Keep constants tiny (2 entities, 2-3 commands, bounded counters). Most races show up there.

3. **Check it:**
   ```
   python tools/tlc.py specs/<feature>/<Module>.tla
   ```
   The script prints a short summary, or the shortest counterexample trace. It never prints the full
   state space. Use `--timeout` if a run is slow; shrink constants before raising it.

4. **When TLC finds a violation**, explain the trace in game terms ("input arrives between two
   `FixedUpdate` ticks, then ..."), then decide which case it is:
   - **Real design bug:** report it. Propose a spec change; do not change code yet.
   - **Model bug** (the model allows something the code cannot do): fix the model and note why.
   - **Spec too strict:** propose the weaker invariant to the human. Never weaken an invariant on your own.

5. **Record the result** in the spec's "Verification" section: date, constants, distinct states,
   result, and any trace worth keeping (as prose). When a run passes and the spec is already `reviewed`,
   set it to `verified`. If it is still `draft`, report that the check passed and leave the status to
   the human.
   Then run the doc-sync skill.
