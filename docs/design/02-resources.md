# §resources / §craft — Resources & module costs

Ores, salvage, drops, picking things up, selling, and what resources pay for. Numbers: `data/resources.json`, `mining.json`, `orefield.json`, `rocks.json`, `pickup.json`, `trade.json`. Code: `Features/Mining`, Core `Pickups`.

![The ten ores: Iron, Cobalt, Copper, Rose Quartz, Titanium; Aurelite, Cryonite, Pyrax, Voidglass, Nexium](../../design/renders/gdd/ores.webp)
![Trade screen](../../design/renders/gdd/trade.webp)

## Built
### How to collect
- Click or tap an ore or a wreck to pick it up. Nothing is picked up automatically. If it is far, the ship flies there first.
- A new click on an ore or wreck replaces the old one: the ship goes only to the last. Any ship can do it; no module needed.
- The tapped rock gets four orange L-shaped corners, drawn in the 3D scene on the rock (they close in with a snap, hug the rock at any zoom, never flicker; `mining.json`). Nothing else marks the course.
- **What you got:** a line by the ship for each thing taken (its icon in its colour, "+45 Iron", `Core/View/PickupNotes`) counts up while the pieces flow in, then fades; the HUD's cargo bar counts with it. More of the same adds to its line; the lines stand under the ship, or beside it where a ship's label is in the way. Only what fitted is counted.
- **No Cargo module:** a ship has no hold of its own; one without the module takes no ore, and a press on a rock says "NO CARGO MODULE" under the ship.
- **Full hold:** the cargo row turns amber with stripes, "HOLD FULL" shows under the ship (a label in the 3D scene), a rock reached anyway is refused (its corners blink red). What does not fit stays in the rock.
- **Pickup animation:** ore pieces leave the glowing veins one after another and rise into the ship's belly from below while the veins go dark; then the empty rock turns into a few plain stones that fly apart and shrink away.

### Minerals
- 10 minerals in `data/resources.json` (tier 1–5, each with its glow colour). Tiers 1–2 have real names, 3–5 invented.
- Every mineral has its tier's rock look (`data/resources.json` `look`; the looks: `11-models.md` → Rocks and ore); the `vein` materials take the mineral's colour.
- A rock is 2, 3 or 4 grid cells across for richness x1, x1.5, x2, and gives 15 pieces × richness (`mining.json`). Its galaxy then makes it smaller or not: 70% of that size in the Milky Way, 80% in Ember Reach, 90% in Shroud, 100% in the Halo (`orefield.json` `size`); the ore in it stays the same.
- Same model in space and in the cargo.

### The ore field
- Sol holds Iron only today. 8 fixed starter rocks beside the start (`data/rocks.json`, not scaled with the system) plus the field (`data/orefield.json`).
- The system's circle, less `rimGap` from the rim, holds `count` rocks (`data/orefield.json`, the fixed ones included), spread evenly over the whole system: `beltShare` is only the rocks round the home station (`beltRadius`): the fixed starter rocks, and in Sol one more for the crews beside the start. Some of the rocks are kept at work sites (`sites`): in Sol each home of a crew has at least 3 within 0.95 of its radius, also after rocks come back. None lie on a station. The player has to search for ore.
- A rock taken is replaced 20 s later at a random clear spot of the same part (belt or far), so the count and the spread stay. Nothing appears in the station, near a ship or near another rock. Seeded: same seed, same field.
- The View draws only rocks within 150 cells of the ship or in its queue.

### Salvage
- **Lode lies in the wreck** (`combat.json`: `lodeBase`, and `lodePerPoint` for each point of hull and cover the ship had): a raider holds 286, a hunter 565, the big alien warships up to 930. Who loots the wreck gets it, not who shot; a wreck nobody of yours made holds half. The Mining crew holds 60 (`foes.json` `lode`), a boss none (its lair pays). Hunting is the main income; ores stay needed for modules of mark 3 and 4.
- A destroyed ship leaves a wreck; click it to loot. Wrecks of the Mining crew, the Wakeful raider and kiter give Scrap, the Wakeful hunter Boards and Lenses, the leader Cores and Relics.
- **Tiers:** Scrap (T1), Circuit Boards (T2), Pulse Lens (T3), Flux Core (T4), Relic Fragment (T5). Every enemy ship has its own loot table in `data/loot.json` (an entry per foe id of `foes.json` or other enemy ship, `drops`: resource, least, most); a wreck always pays everything on it. Small and mid ships 1–3 pieces, big ones and bosses 10–15, tier 5 only from bosses. Tables exist for the Wakeful and the Hush too; only ships of `data/foes.json` can be fought so far. The Hush also lose Voidglass, which goes into the hold.
- Salvage is kept apart from the cargo: takes no space, never lost with the ship, never sold. M3 and M4 modules spend it (and cargo ore) on top of Lode, level and parts (`modules[].needs`; `01-ship.md` → Buying).

### Selling and money
- Stations buy minerals for **Lode** by tier (`data/trade.json` `resourceValue`). Selling pays XP (`data/xp.json`) once for each kind of ore and visit, however many sales it takes. A visit ends when the ship leaves the dock; what a Ledger sells between two visits counts the same way. This is not saved, so a loaded game starts a visit anew.
- **Ledger** (Tesk, sold at Folio Station for Lode and Tesk Glyphs): a ship with one sells cargo wherever it is, in every system, for 56% of a station's price at M1, 63% at M2, 70% at M3 and 84% at M4. Two sell for no more than one, and none sells in a fight. A station that trades with you still pays its whole price. A sale from afar counts for XP, missions and achievements like any other. The keys for it are in the cargo window (`07-ui-controls.md` → GUI). A ship that never flies back earns less than one that does: a Max Speed with M3 modules about a sixth less.
- **Antimatter** is a premium counter in the save and the HUD. Kills, lair bosses, main missions, the daily reward and the Debug menu give it (amounts: `08-progress.md`); the lab's steps to levels 9 and 10 spend it (`10-lab.md`), and Dark Boost: 1 for 5 charges.
- **Charges for the fight keys** (`data/keys.json`) are sold by some stations for 10 to 200 Lode each, the better ones in later galaxies (`04-combat-death.md` → Keys in a fight).
- The lab crafts fuel cells and module parts from gas (`10-lab.md`). Module parts are spent on M3 and M4 modules.
- There is no refining.

## Planned
- **Exactly 2 minerals per star system** (`data/starmap.json` `ores`, `rich`), nothing else, so other ores mean travelling. Richness follows the galaxy's shape, never the zone:
  - Spiral and barred galaxies: lower tier at the arm ends, higher tier near the black hole; x1 at an arm end, x1.5 in the middle, x2 by the hole. Sol's end has only tier 1.
  - Ember: the Krett arm is hot (Aurelite), the Wenna arm icy (Cryonite); the Kilns hold both.
  - Shroud (packed): higher tier in the middle. The Halo (ring): higher tier and x2 opposite the hole; only here Nexium.
  - A black-hole system holds the galaxy's best two ores but few rocks.
- Open: rock size by galaxy and tier.
- **Plain rocks** (the `stone_*` models, 1–6 cells, no ore): fill the field round ore rocks and the Belt.
- **Alien drops** (Krett Teeth, Wenna Silk, Oolm Gel, Tesk Glyphs), only from alien ships; what a drop is for is learnt in the lab. They are kept with the salvage; a Krett scout leaves 1 Krett Teeth, a warship 2. They pay for alien modules (`needs` in `modules.json`).
- **Ambient wrecks:** 1 per 100 living ships, plus the ones you make.
- Higher tiers lie nearer each galaxy's black hole and in later galaxies.
