---
id: DES-worker-ai
type: design
status: draft
summary: Planned: workers pick economy jobs on their own, and the player can assign jobs or give direct orders.
related: [DES-game-concept, ARCH-ai-intent-workflow]
---

# Worker behaviour

Planned, not built on `main`. A one-worker prototype exists on the `AIFoundation` branch.
Related epics: [#13](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/13) (harvest command),
[#24](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/24) (harvest spots),
[#9](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/9) (resources).

## Player experience

Workers keep the economy running without constant attention. The player assigns a worker to a job
without micromanaging every step, and can still give any worker a direct order.

## Behaviour

- A worker picks a job on its own, such as harvesting.
- **Choosing a job:** the player's priority first, otherwise the job that can be finished fastest
  (in practice, the nearest). "Most needed" is too ambiguous for now.
- Harvesting: walk to a resource, gather it, carry it to a depot, drop it off, repeat.
- When a resource runs out, the worker moves on to another resource.
- If the worker cannot finish a step (for example the resource cannot be reached), it gives up that
  job and looks for another.
- A direct order from the player interrupts the worker's own job.
- **After a player order:** the worker does not automatically resume. Its AI lists candidate actions
  again and picks the most reasonable one, which may or may not be the old job.

## Open questions

- Carrying capacity and gathering time.
