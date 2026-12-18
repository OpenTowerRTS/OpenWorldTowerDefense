---
id: ADR-005
type: decision
status: accepted
summary: Systems receive the services they need when they are created; no system reads services from static fields.
related: [ARCH-ecs-world, ARCH-navigation]
---

# ADR-005: Services are passed to systems

Date: 2026-12-17

## Context

Several systems read services from static `GameBootstrap` fields. Movement command processing gets the
path finder passed in for queries but cancels through the static navigation manager, so a test with a
fake path finder still calls the real one on cancel. The handoff's rule "the World is not a service
locator" is about this: hidden dependencies fetched from a global at the point of use.

## Options

1. **Static access** to the composition root (today): easy, but dependencies are hidden and tests cannot
   swap them.
2. **Pass services in** when the system is created: dependencies are visible in the constructor and
   tests can pass fakes.

## Decision

Option 2. The composition root (`GameBootstrap` today, a GameManager later) creates the services and
hands each system what it needs. A GameManager that systems call as a global would be the same
problem under a new name.

## Consequences

- Work: one route to the path finder ([#48](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/48)),
  and removing static service reads from systems ([#49](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/49)).
- `MonoBehaviour` bridges (input, views) may still reach the composition root until they are reworked.
