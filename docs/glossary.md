# Glossary

Words used across the project.

- **Tile** — 1 grid cell = 1 unit in the 3D models.
- **Module** — a part you own and fit (shield, generator, laser…). Levels M1–M4; Shield, Generator and Cargo grow from 1×1 to 2×2.
- **Ship class** — Nano, Micro, Mili, Mid/Big/Max variants.
- **Paint** — the colours of a ship's outside, for all your ships (`looks` in the data).
- **Setup** — the modules fitted to one ship class. Kept even when the ship is lost.
- **Lode** (LD) — the currency, a purple crystal. Earned by selling ore; pays for modules, upgrades and contracts.
- **Antimatter** — the second, premium currency (a cyan ring with a core). Shown in the HUD next to Lode; nothing spends it yet and the only source is the Debug menu.
- **Beam** — what a laser fires: it burns for 1 s, rests 0.2 s, burns again while you fire (`04-combat-death.md` → Weapons).
- **Friendly pilot** — a human ship of your side (Earth pilots, the station's traffic): green, with a call sign and a rank over it like another player; never fought (`03-universe-zones.md` → Pilots).
- **Traffic** — ships that come into the system, dock at the station and leave again; each trip is a new pilot.
- **Mining crew** — the Mining Operation of Earth: Mid Transporters flying round the station. Human but not friendly: passive until you shoot one; the only humans you can fight.
- **Ore field** — the rocks scattered over a whole system, kept at a steady number: a rock taken is replaced later somewhere else (`02-resources.md`).
- **Star system** — one hexagon of a galaxy's map; flying out through a side jumps to the neighbour on that side.
- **Zone** — Haven (safe), Frontier (neutral NPCs), Badlands (hostile), Deep Void (hostile, no sun).
- **Station** — at a planet, named after it, built by whoever owns the system (human ones are round and white). Has a safe zone; the last one you docked at is the respawn point. At most one per star system.
- **Lab** — on every ship, not a module: collects gas, crafts fuel cells and module parts, researches (`docs/design/10-lab.md`).
- **Gas** — hydrogen, helium, neon, xenon: what the lab's collectors gather; spent on crafts and upgrades, never sold.
- **Fuel cell** — what a jump costs; lives in the lab's cell store, crafted from gas or bought at a station.
- **Module parts** — crafted by the lab; M3 modules need 2, M4 need 5.
- **Sunlighters** — the oldest civilization. Never met; known only by what they left.
- **Wreck** — what a destroyed ship leaves: click it to loot its salvage (it breaks up and fades), like picking up an ore rock.
- **Dock** — a station's landing disc (its radius is half the station's size): over it a ship can trade and the Trade and Garage buttons show.
- **Locker** — the module copies the player owns, placed or not; a bought module goes in, fitting takes copies out for the ship.
- **Salvage** — what wrecks give (Scrap, Circuit Boards…): kept apart from the cargo, never lost with the ship, never sold; it only pays for modules.
- **Focus** — the ship you clicked: it gets a ring of dots and its name, shield and HP; a double click makes your lasers fire at it.
