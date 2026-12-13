# §universe / §zones / §stations — Universe, zones, NPCs, stations

Lists: `design/gdd-data.js` → `universe`, `stars`, `zones`, `factions`, `bosses`, `pilots`, `stations`.

## Hierarchy
Universe → Galaxies (4) → Star systems (31, one hexagon each) → Bodies (star, planets, moons, belts, nebulae, stations, wrecks).
- Inside a system: free flight. A system's area is a hexagon about a minute across.
- System → system: **edge jumps** through a side of the hexagon to the neighbour on that side (`05-energy-flight.md`).
- Galaxy → galaxy: **black holes**. One hexagon per galaxy is its black hole. Only your ship can cross, after the Sunlighter base. Inside it is a normal system with the hole in the middle (fly into it to cross), no station, few rocks, enemies around.
- Galaxies and systems are **placed by hand** (`data/galaxies.json`, `data/starmap.json`, read by the Map feature; `GDD.universe` on the design pages). The seed only places ores and enemies, never which species lives where.
- The start is Sol, our Solar System, with Earth Station above Earth. Its layout is `data/systems.json` (the design's planet list with real distances in au, and what the game draws on the play plane): the player starts at the plane's origin, just off the west corner of Earth Station (the disc, 150 cells): its rim, container ring and next step show as nested chevrons on the right of the first screen, with open space to fly into; Earth and the Sun are background pictures (layer `planets`, not to scale, dulled): Earth upper middle, the Sun with its glow upper left, where the key light comes from.

## Galaxies
Few systems, laid out in the galaxy's own shape. The map draws them as they are (`gdd.html` → Universe).
| Galaxy | Shape | Who |
|---|---|---|
| Milky Way | 9: the Drain in the middle, two curved arms of 4. Sol is second from the end of the right arm | people, the Wakeful; the Sunlighter base hides in the Fence, beside the Drain |
| Ember Reach | 9: the Swallow in the middle, two arms of 4 curling round it | Krett on one arm, Wenna on the other, the Burn where they meet |
| Shroud | 7 packed: the Leaving in the middle | Oolm and Tesk, their battlefield the Scar, the Hush in the Hollow |
| The Halo | 6 in a ring with a hole in the middle, the Threshold on the left | the Hush; built by the Sunlighters |

Each system has one owner and holds a clue; visiting every system of a galaxy is an achievement. A species' home system sells its modules. Eight systems hold a named boss's lair (`bosses`).

## Map
A press on the small map opens the Map screen (`Features/Map`, data `galaxies`, `starmap`, `maptuning`): a dark glass stage with light projected on it, three levels on a zoom rail (Universe, Galaxy, System; the user's picks "Spiral projection" and "Four galaxies", decisions 2026-12-13).
- **Galaxy:** the galaxy's dust (specks of light, thick round the black hole) in its shape: the arms of a spiral or barred galaxy curl out of the hole, one jump further, one step more turn; a ring and a cluster keep the hexagon grid. Each system is a star in its zone's colour, the hole a dark disc with a lit rim, links are thin lines, you are ringed. A press on a star opens its card: zone and what it means, owner, ores and richness, rule, neighbours.
- **Jumps:** travel is M6. Every link is drawn dashed where it leaves your system, and the Jump key on a card is dimmed with the reason (`maptuning.jumpNote`). No fake travel.
- **Charts:** a galaxy is charted (`galaxies.charted`) or not; an uncharted one shows its stars without names and a card that says so (only the Milky Way is charted today).
- **System:** the system you are in as a tilted drawing: the star, orbits (the square root of the distance, said once on the screen), the belt as dots in the colours of the system's ores (richer, more dots), the station's body with "you are near", and a disc of the ships round you now (the HUD's marks). Other systems have no such view yet: their data has no planets.
- **Universe:** the four galaxies where `galaxies.at` puts them on one big canvas (`maptuning.universe`, `galaxyBox`), the same at every screen size: the player drags it and zooms it with the wheel or two fingers, the first look has your galaxy in the middle; black-hole tunnels as dashed purple lines from hole to hole (all locked).
- **Removing it:** delete `Features/Map` and its list lines; its three data files (`data/galaxies.json`, `starmap.json`, `maptuning.json`) go with it. `GDD.universe` on the design pages, `balance.js` and the data check read the first two, so they must move back into `design/gdd-data.js` (or those readers change) when it is removed.

## Ores
Every system holds **exactly two ores** and nothing else (`universe.systems[].ores`). Its **richness** (`rich`) multiplies how much a rock gives: 70 pieces at x1. The galaxy's geography decides both, never the zone:
- **Milky Way, Ember Reach** (two arms): the galaxy's lower tier at the arm ends, its higher tier next to the black hole; x1 at an arm end, x1.5 in the middle, x2 next to the hole. In the Milky Way, Sol's end of the arm has only tier 1, so a new player starts on iron and cobalt.
- In Ember the Krett arm is hot (Aurelite) and the Wenna arm icy (Cryonite); the Kilns, where both meet, hold both.
- **Shroud** (packed): the higher tier in the middle; tiers and richness mixed like noise around it.
- **The Halo** (ring): the higher tier and x2 opposite its black hole, x1 beside it. Only here is Nexium.
- A black-hole system has the galaxy's best two ores, but few rocks.

## Real physics
Stars behave like real ones (list in `stars`), but the star is only a background picture: nothing in the sky blocks or affects the ship. System rules (`universe.rules`), each for a whole system:
- **Radiation** (battlefields): drains shields, never HP.
- **Dark**: you see only a small circle around you, the map corner too; enemies also see you later and give up sooner.
- **Heat**: engines run hot; top speed is 30% lower.
 Space is squeezed: a system is about a minute across.

## Zones
| Zone | NPCs | Weapons |
|---|---|---|
| Haven | pilots, no enemies | locked |
| Frontier | pilots; enemies ignore you until you shoot, then only the one you hit fights back | yes |
| Badlands | enemies attack on sight | yes |
| Deep Void | the Hush in packs, no sunlight | yes |

Zones are areas inside systems, and whole systems can be mostly one zone. They set the danger, not the ore.

## Pilots
NPC pilots live like players (`pilots` in the data). They mine, sell at stations, fight enemies and take contracts you never see; they never take yours.
They never attack you or each other, and **you cannot attack your own race**: human ships (Earth pilots) are friendly traffic, a click on one is a move (`04-combat-death.md` → Own race). Their ship fits their level and zone. More pilots in safe zones, few in danger; no names.
In Sol 5 pilots (`pilots` in `data/systems.json`) fly between random points round Earth Station and rest a few seconds at each (`data/pilotflight.json`; no docking): 3 are Earth traffic (a Micro, Mili and Max Fighter: the Nano is the player's, so the player knows which ship is theirs), friendly, never attackable;
2 are the **Mining crew**, Earth Mining Operation employees in Mid Transporters (`data/foes.json`): human but not friendly, passive until you shoot one, then it fights back until it or you die or you stay away for 10 s.
They die and respawn like you and drop nothing. Only stations buy and sell, at fixed prices.
Their chat: a few lines, mostly calls for help with bosses. Pilots exist only in the Milky Way; nobody else can cross a black hole.

## Shared kills
Kill XP is split by share of damage. The first hitter has 10 s to loot the wreck, then anyone may. If the first hitter dies or leaves, whoever did most damage gets the 10 s.

## Enemy behaviour (state machine)
Idle/Patrol → (sees player AND hostile) → Alert → Attack → (player very far away) → Patrol.
- "Sees" = player within the enemy's sensor range.
- No faction is friendly. Who they are: `09-world.md`.

## Stations
- At most one per star system, at a planet, named after it. The last station you docked at is your respawn point.
- Built by whoever owns the system and shaped like their ships. Human stations are round and white, four looks (`stations.looks`).
- 150 grid cells across (1.1 km, about 3000 px: 10 times the longest ship, more than a screen). Every ship fits into every dock. Ships fly over a station, they never bump into it.
- Every station has a **safe zone**, even an alien one: nobody attacks you there. You can dock at every station: sell, buy, save, respawn.
- Docking: fly over the station → its buttons appear.
