---
id: ADR-011
type: decision
status: accepted
summary: Pathfinding uses NavMeshPlus behind the IPathFinder interface, with a configurable pool of query-only agents.
related: [ARCH-navigation, DES-unit-movement]
---

# ADR-011: NavMeshPlus for pathfinding

Date: 2026-12-17

## Context

Units need paths around buildings and terrain on a 2D map.

## Options

1. **Write our own A\***: full control, but an entire pathfinding engine to build and maintain.
2. **NavMeshPlus:** Unity's NavMesh made to work in 2D. Mature, and close to Unity's own 3D
   navigation if the game ever moves to 3D.

## Decision

Option 2. Systems use it only through `IPathFinder`, so a move to 3D (Unity's AI Navigation package) or
another backend changes one class. A pool of NavMesh agents computes paths and never moves units; the
pool size is configurable ([#64](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/64)).

## Consequences

- Revisit if NavMesh rebuild cost or 2D-specific limits become a problem
  ([#52](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/52)).
