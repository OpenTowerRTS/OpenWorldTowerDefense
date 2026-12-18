---
id: DES-game-concept
type: design
status: draft
summary: The game on one page: pitch, core loop, resources, units, buildings, and what is playable today.
related: [DES-camera, DES-unit-selection, DES-unit-movement, DES-building-placement, DES-worker-ai]
---

# Game concept

## Pitch

A single-player RTS and base-defense game with open-world exploration and gacha.

- Build, expand and defend your base, and command your army, as in WarCraft.
- Explore an open world and control heroes, as in Dragon Age: Inquisition.
- Get new characters and weapons through gacha, as in Wuthering Waves.

## Core loop

You build a base and towers and keep your economy running while enemies attack in waves. The enemy
also has a base, so you can move out and destroy it.

1. **Defend.** Enemies come steadily in waves from a **boss den**. Towers and units hold them off.
2. **Build the economy.** Workers gather resources; resources pay for buildings, towers and units.
3. **The enemy expands.** From the boss den the enemy builds new bases. More bases give it a better
   economy, and a better economy makes the waves stronger. Escalation is not a timer: it is the enemy
   growing.
4. **Escalation forces offense.** At some point staying inside your base is a losing strategy. Attacking
   enemy bases cuts their economy and slows the escalation, so offense is also defence.
5. **Attack.** Destroy the boss den to win.

**Win:** destroy the boss den (whether outlying enemy bases must also fall is not decided).
**Lose:** not decided (for example, your main base is destroyed).

### Why leave the base and explore

- **Intelligence:** you learn where the enemy is and can set up ambushes or camp their routes.
- **Resources and items** beyond what is near your base.
- **Allies** you can find.
- **Heroes** you can recruit.

### Build order: smallest fun version first

Each slice should be playable and fun before the next starts.

1. **Survive:** enemies walk to your base in waves, towers shoot them, the base has health, you can lose.
2. **Economy:** workers gather one resource; towers cost it.
3. **Win:** the boss den spawns the waves; your units can attack and destroy it.
4. **Escalation:** the enemy expands to new bases and its waves grow stronger, so turtling eventually
   fails. Start scripted: new enemy bases appear at set spots on a schedule, and each base adds a fixed
   amount to wave strength. A real enemy economy and expansion AI come later, only if scripted feels flat.
5. **Explore:** resource spots and items away from the base, then allies, then heroes.

Everything else (gacha, tech tree, fog of war, affinities, second resource) waits until slice 4 is fun.

### Open questions

- What is the lose condition?
- While your army is out, how does the base survive? Towers alone, or must you leave defenders?
- Do waves come only from the boss den, or also from the newer enemy bases?
- Where can the enemy expand: fixed spots, or anywhere? Can the player block an expansion spot by
  building on it first?

## Resources

- **Minerals**
- **Food**

Workers gather or produce them. Rates, costs, storage, resource nodes and balance are not decided yet.

## Units

| Role    | What it does                                  | Not decided yet                                                                                |
| ------- | --------------------------------------------- | ---------------------------------------------------------------------------------------------- |
| Worker  | Mines minerals, grows food, does economy jobs | How jobs are chosen, carrying capacity, node depletion, what happens when a job is interrupted |
| Fighter | Attacks enemies                               | Target choice, range, attack speed, damage                                                     |
| Hero    | Uses abilities and equipment                  | Ability system, equipment slots, progression, cooldowns                                        |

## Buildings

- **Tower:** defence.
- **Resource:** produces or stores resources.
- **Barrack:** produces units (planned, [#14](https://github.com/OpenTowerRTS/OpenWorldTowerDefense/issues/14)).
- **Admin:** base management.

A tech tree has been considered but is not part of the prototype.

## Ideas, not yet committed

Health and combat stats, fog of war, damage affinities between Fire, Tree and Water, gacha.
None has rules, numbers or formulas yet.

## Playable today

| Feature                      | Page                                                        |
| ---------------------------- | ----------------------------------------------------------- |
| Camera pan and zoom          | `docs/design/camera.md`                                     |
| Selecting a unit or building | `docs/design/unit-selection.md`                             |
| Moving a unit                | `docs/design/unit-movement.md`                              |
| Placing a building           | `docs/design/building-placement.md`                         |
| Health bars                  | Shown above anything with health. Nothing deals damage yet. |

## Scope

This is a prototype. Only features with a design page are committed; everything else is an idea.
Not decided: map size, loss condition, enemy types, costs, unit stats, building footprints,
save and load, tech tree, roadmap. There is no multiplayer.
