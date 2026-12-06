# §loop — Vision & core loop

## Pitch
A tiny Nano is the start, a Max ship the goal. You decide what goes inside. Then you take it out into a universe that gets
richer and more dangerous the further you go.

## Pillars
1. **Build** — every ship has limited inner space; you divide it between modules.
2. **Fly** — arcade-Newtonian top-down flight; your module choices change how the ship handles.
3. **Collect** — pick up minerals, loot destroyed ships.
4. **Risk** — safe havens, neutral frontier, hostile badlands. Better loot lives in worse places.

## Core loop
Explore → Collect → Sell → Buy modules and ships → Fit → Fight → Explore further.
Bigger, better ship = longer reach (more cargo, survives hostile zones).

## Game modes
| Mode | What you do | Notes |
|---|---|---|
| Fly | Pilot in space, collect, fight | Default mode. Camera fixed north-up, ship sprite rotates |
| Fit | Place and remove modules | Anywhere out of combat. Switching ships needs a station |
| Map | System map and galaxy map, find jump edges and black holes | |

**No mode pauses the game.** The world keeps moving while you build or read the map, so do it somewhere safe.
**You fly alone.** No crew NPCs on your ship, ever.

## Scope
Single player with NPCs. Data model should not block multiplayer later, but no multiplayer work now.
