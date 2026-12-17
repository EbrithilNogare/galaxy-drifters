# §resources / §craft — Resources & module costs

Ores, salvage, drops, picking things up, selling, and what resources pay for. Numbers: `data/resources.json`, `mining.json`, `orefield.json`, `rocks.json`, `pickup.json`, `trade.json`. Code: `Features/Mining`, Core `Pickups`.

![Iron ore rocks](../../design/renders/spec/ore_cubic_3_q.webp)
![Trade screen](../../design/renders/gdd/trade.webp)

## Built
### How to collect
- Click or tap an ore or a wreck to pick it up. Nothing is picked up automatically. If it is far, the ship flies there first.
- Several clicks make a queue (`pickup.json` `queue`). Any ship can do it; no module needed.
- The tapped rock gets four orange L-shaped corners; a queued one dimmer corners (`mining.json`). Nothing else marks the course.
- **Full hold:** the cargo row turns amber with stripes, "HOLD FULL" shows under the ship, a rock reached anyway is refused (its corners blink red). What does not fit stays in the rock.
- **Pickup animation:** ore pieces leave the glowing veins one after another and arc to the ship while the veins go dark; then the empty rock turns into a few plain stones that fly apart and shrink away.

### Minerals
- 10 minerals in `data/resources.json` (tier 1–5, each with its glow colour). Tiers 1–2 have real names, 3–5 invented.
- **Iron** is the only one with a rock model: look **Cubic** (intergrown blocks, every third one glowing ore; `ore_cubic_2/3/4`). Seeded, low poly, `vein` materials take the mineral's colour.
- A rock is 2, 3 or 4 grid cells across for richness x1, x1.5, x2, and gives 15 pieces × richness (`mining.json`).
- Same model in space and in the cargo.

### The ore field
- Sol holds Iron only today. 8 fixed rocks (`data/rocks.json`) plus the field (`data/orefield.json`).
- The system's circle, less `rimGap` from the rim, is cut into sectors round the star. A new game puts 1 rock at a random spot of each sector (max 2); in Sol about 50 rocks.
- A rock taken is replaced 20 s later at a random free sector, so the count is steady. Nothing appears in the station, near a ship or near another rock. Seeded: same seed, same field.
- The View draws only rocks within 150 cells of the ship or in its queue.

### Salvage
- A destroyed ship leaves a wreck; click it to loot. Today only the Mining crew's wrecks exist, and they give Scrap.
- **Tiers:** Scrap (T1), Circuit Boards (T2), Pulse Lens (T3), Flux Core (T4), Relic Fragment (T5). Every enemy ship has its own loot table in `data/loot.json` (an entry per ship class, `drops`: resource, least, most); a wreck always pays everything on it. Small and mid ships 1–3 pieces, big ones and bosses 10–15, tier 5 only from bosses. Tables exist for the Wakeful and the Hush too; only ships of `data/foes.json` can be fought so far.
- Salvage is kept apart from the cargo: takes no space, never lost with the ship, never sold. M3 and M4 modules spend it (and cargo ore) on top of Lode, level and parts (`modules[].needs`; `01-ship.md` → Buying).

### Selling and money
- Stations buy minerals for **Lode** by tier (`data/trade.json` `resourceValue`). Selling pays XP (`data/xp.json`).
- **Antimatter** is a premium counter in the save and the HUD. Nothing spends it; only the Debug menu grants it.
- The lab crafts fuel cells and module parts from gas (`10-lab.md`). Module parts are spent on M3 and M4 modules.
- There is no refining.

## Planned
- **Exactly 2 minerals per star system** (`data/starmap.json` `ores`, `rich`), nothing else, so other ores mean travelling. Richness follows the galaxy's shape, never the zone:
  - Spiral and barred galaxies: lower tier at the arm ends, higher tier near the black hole; x1 at an arm end, x1.5 in the middle, x2 by the hole. Sol's end has only tier 1.
  - Ember: the Krett arm is hot (Aurelite), the Wenna arm icy (Cryonite); the Kilns hold both.
  - Shroud (packed): higher tier in the middle. The Halo (ring): higher tier and x2 opposite the hole; only here Nexium.
  - A black-hole system holds the galaxy's best two ores but few rocks.
- **Rock looks for the other nine ores:** one look per tier: tier 1 Cubic, 2 Crack nodes, 3 Crackle crust, 4 Basalt columns, 5 Glowing cracks (`art/ore_options.py`, picture `design/renders/variants/ore-best-colors.webp`). The glow colour tells which mineral it is, so no two colours may look alike. Every ore is also rendered in the other four looks so the user can swap any. Open: rock size by galaxy and tier.
- **Plain rocks** (the `rock_*` and `stone_*` models, 1–6 cells, no ore): fill the field round ore rocks and the Belt.
- **Alien drops** (Krett Teeth, Wenna Silk, Oolm Gel, Tesk Glyphs), only from alien ships; what a drop is for is learnt in the lab. They pay for alien modules.
- **Ambient wrecks:** 1 per 100 living ships, plus the ones you make.
- Higher tiers lie nearer each galaxy's black hole and in later galaxies.
- The mining robot keystone picks up nearby rocks by itself (`08-progress.md` → Skills): the one exception to "nothing is picked up automatically".
