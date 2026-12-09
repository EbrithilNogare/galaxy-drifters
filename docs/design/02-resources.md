# §resources / §craft — Resources & module costs

Lists: `design/gdd-data.js` → `resources`, `shipRules.resourceValue`, `modules[].needs`, `marks[].parts`.

## How to collect
Click or tap an ore or a wreck to pick it up. Nothing is picked up automatically. If it is too far away, the ship flies there first.
Several clicks make a queue. Any ship can do it, no module needed (a Pickup Booster makes it faster).

| Source | How |
|---|---|
| Minerals (`asteroid`) | Rare rocks floating in space. About 2 on a Full HD screen. Each gives 70 pieces times its system's richness, and looks as big: 2 grid cells across at x1, 3 at x1.5, 4 at x2. |
| Salvage (`salvage`) | Only from destroyed human and Hush ships: Scrap (T1), Circuit Boards (T2), Pulse Lens (T3), Flux Core (T4), Relic Fragment (T5). |
| Alien drops (`drop`) | Only from alien ships: Krett Teeth, Wenna Silk (T3), Oolm Gel, Tesk Glyphs (T4). |

## Minerals
Ten minerals. Each has one of five rock looks (`11-models.md` → Rocks and ore), in 3 sizes (2, 3, 4 cells): low poly dark stone with glowing ore. Looks are shared, so the colour of the glow tells which mineral it is, so no two
colours may look alike. Same model in space and in the cargo. Some minerals are only for selling, on purpose.

**Exactly 2 minerals per star system** (`universe.systems[].ores`), nothing else, so collecting others means travelling. Where each lies: `03-universe-zones.md` → Ores.

**Pickup animation:** the glowing ore leaves the veins and flows to the ship, then the empty rock breaks apart along its cracks and fades out
(`SPRITES.breakUp`, shown in `gdd.html` → `breakRock`).

## Salvage
Salvage is kept apart from the cargo: it takes no space, is never lost when the ship is, and is never sold. It only pays for modules, a few pieces each (for example an M3 Repair Bot: 30 000 coins and 10 Circuit Boards).
**Alien drops** work the same way and pay for alien modules (`09-world.md`). What a drop is for is learnt by research in the lab.

## Loot tables
Every enemy ship has its own table (`factions[].ships[].loot`). It always gives everything on it, no luck: small and mid ships 1–3 pieces, big ships and bosses 10–15.
**Tier 5 comes only from bosses.** Looting a wreck looks like picking up an ore: the items fly to the ship, then the wreck breaks apart and fades (`breakShip`).

## What they are for
1. Sell ore at stations for coins.
2. Pay for M3 and M4 modules, together with coins and module parts from the lab: ore from the cargo on board, salvage from what you keep.
3. Alien drops pay for alien modules.

No refining. The lab crafts fuel cells and module parts from gas (`10-lab.md`).

## Tiers & naming
- Tier 1–2: real names. Tier 3–5: invented.
- Higher tiers lie nearer each galaxy's black hole and in later galaxies (`03-universe-zones.md` → Ores).

## Economy
Currency: coins. Stations buy raw resources and sell modules and ships. How prices are set: `docs/design/08-progress.md`.
