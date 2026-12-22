# Glossary

Words used across the project.

- **Tile** — 1 grid cell = 1 unit in the 3D models.
- **Module** — a part you own and fit (shield, generator, laser…). Levels M1–M4; Shield, Generator and Cargo grow from 1×1 to 2×2.
- **Ship class** — Nano, Micro, Mili, Mid/Big/Max variants.
- **Paint** — the colours of a ship's outside, for all your ships (`data/paints.json`).
- **Setup** — the modules fitted to one ship class. Kept even when the ship is lost.
- **Lode** (LD) — the currency, a purple crystal. Earned by selling ore and finishing contracts and missions; pays for modules, ships and lab upgrades.
- **Antimatter** — the second, premium currency (a cyan ring with a core). Shown in the HUD next to Lode; kills, missions and the daily reward give it and the lab's levels 9 and 10 cost it.
- **Beam** — what a laser fires: it burns for 1 s, rests 0.2 s, burns again while you fire (`04-combat-death.md` → Weapons).
- **Friendly pilot** — a human ship of your side (Earth pilots, the station's traffic): green, with a call sign and a rank over it like another player; never fought (`03-universe-zones.md` → Pilots).
- **Traffic** — ships that come into the system, dock at the station and leave again; each trip is a new pilot.
- **Mining crew** — the Mining Operation of Earth: Mid Transporters flying round the station. Human but not friendly: passive until you shoot one; the only humans you can fight.
- **Ore field** — the rocks scattered over a whole system, densest in the starter belt round the home station, kept at a steady number: a rock taken is replaced later in the same part, belt or far (`02-resources.md`).
- **Star system** — one flat circle on the play plane (Sol: 1950 cells across), a star on a galaxy's map. You jump from a 60° arc of its outer ring (the last 20 % to the rim) facing each neighbour; behind the rim asteroids fall on you (`docs/design/03-universe-zones.md`).
- **Zone** — Haven (safe), Frontier (neutral NPCs), Badlands (hostile), Deep Void (hostile, no sun). Today a zone is a name and a colour (Sol is Frontier); its rules are planned.
- **Station** — at a planet, named after it, built by whoever owns the system (human ones are round and white). At most one per star system. Planned: a safe zone, and the last one docked at as the respawn point (today you wake at Earth Station).
- **Lab** — on every ship, not a module: collects gas, crafts fuel cells and module parts, researches (`docs/design/10-lab.md`).
- **Gas** — hydrogen, helium, neon, xenon: what the lab's collectors gather; spent on crafts and upgrades, never sold.
- **Fuel cell** — what a jump will cost (jumps are not built); lives in the lab's cell store, crafted from gas or bought at a station.
- **Module parts** — crafted by the lab; M3 modules need 2, M4 need 5.
- **Sunlighters** — the oldest civilization. Never met; known only by what they left.
- **Wreck** — what a destroyed ship leaves: click it to loot its salvage (it breaks up and fades), like picking up an ore rock.
- **Dock** — a station's landing disc (its radius is half the station's size): over it a ship can trade and the Trade and Garage buttons show.
- **Locker** — the module copies the player owns, placed or not; a bought module goes in, fitting takes copies out for the ship.
- **Salvage** — what wrecks give (Scrap, Circuit Boards…): kept apart from the cargo, never lost with the ship, never sold; it will pay for M3 and M4 modules (nothing spends it yet).
- **Focus** — the ship you clicked: it gets four corner brackets (green friendly, grey neutral, orange angry, red attacking) and, if it can be fought, its name, shield and HP; a double click makes your lasers fire at it.
