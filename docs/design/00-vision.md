# §loop — Vision & core loop

What the game is, its pillars, the loop and the modes. Numbers live in `data/*.json`, the feature list in `game/Assets/_Game/App/Sim/FeatureList.cs`.

![Flight](../../design/renders/gdd/flight.webp)

## Built
- Single-player top-down space game on one flat play plane, drawn as dark industrial low-poly 3D, with a pixel-art GUI. Unity, web first (phone + desktop, landscape).
- Pitch: a tiny Nano is the start, a Max ship the goal. The player decides what goes inside it.
- Pillars:
  - **Build:** every ship has limited inner space; divide it between modules.
  - **Fly:** arcade-Newtonian flight, point to move.
  - **Collect:** mine rocks, loot wrecks.
  - **Risk:** zones set the danger (only Frontier exists today).
- Loop today: mine Iron, sell at Earth Station, buy modules and ships, fit, fly on. The Lab runs beside it (gas, fuel cells, module parts).
- The playable slice is **Sol** only: Earth Station, an iron ore field, friendly pilots and traffic, the Mining crew and the lone Wakeful raider near Mars as the fightable enemies (the Narrows adds more Wakeful: `design/03-universe-zones.md`), Missions and contracts, Achievements, an optional account.
- Modes (screens opened from the menu row; each is a feature):
  - **Fly** is the default.
  - **Fit** works anywhere out of combat.
  - **Map** opens from the small map: System, Galaxy, Universe.
  - **Trade** and **Garage** need a station.
  - **Lab**, **Missions** and **Settings** work anywhere.
- No screen pauses the game. The world keeps moving while you build or read the map.
- You fly alone: no crew NPCs on your ship.
- Single player. The data model must not block multiplayer later; no multiplayer work now.

## Planned
- **Fighting is the main thing** (decided 2027-01-01): every family of enemies has an attack you see coming, modules give you keys for the fight, groups patrol the systems, and dead ships are the main income. Mining, deliveries and missions each give something a fight does not.
- Core loop in full: Explore, Collect, Sell, Buy modules and ships, Fit, Fight, Explore further. A bigger ship reaches further (cargo, survives hostile zones).
- Risk in full: Haven, Frontier, Badlands and Deep Void with their rules; better loot lives in worse places (`03-universe-zones.md`).
- The universe richer and more dangerous the further you go: 4 galaxies, jumps, black holes, species, bosses (`03-universe-zones.md`, `09-world.md`).
- Multiplayer stays out of scope. Anything shared (chat, shared kills) is written so a player could replace an NPC later.
