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
A press on the small map opens the Map screen (`Features/Map`, data `galaxies`, `starmap`, `maptuning`): a dark glass stage with light projected on it, on the **System** level (decisions 2026-12-15). Three icon keys at the right switch System, Galaxy, Universe (their names on hover or a long press; a finger high on a phone). A change of level **zooms**: going deeper, the level left grows round the star (or galaxy) that opens and the new one grows out of that point; going back is the same backwards (`maptuning.zoomSeconds` 0.5 s, eased, `zoomDepth`; a second tap ends it).
- **Stars:** the galaxy and universe levels draw each galaxy's dust (specks of light from a fixed seed, thick round the black hole) as a **dot-matrix hologram** (round 4 pick "09 Dot matrix"): the specks fall into a staggered grid a few real pixels apart (`dotPitch`), one dot per cell, bigger and whiter the fuller (`dotMax`, `dotFull`), on whole pixels, so it is sharp at every size (made again for another size or zoom, never a stretched picture); each dot breathes slowly at its own fixed phase (`twinkle`, `twinkleSeconds`).
- **Galaxy:** the galaxy's stars in its shape: the arms of a spiral or barred galaxy curl out of the hole, one jump further, one step more turn; a ring and a cluster keep the hexagon grid. Each system is a star in its zone's colour, the hole a dark disc with a lit rim, links are thin lines, you are ringed. A press on a star opens its card: zone and what it means, owner, ores and richness, rule, neighbours.
- **Jumps:** travel is M6. Every link is drawn dashed where it leaves your system, and the Jump key on a card is dimmed with the reason (`maptuning.jumpNote`). No fake travel.
- **Charts:** a galaxy is charted (`galaxies.charted`) or not; an uncharted one shows its stars without names and a card that says so (only the Milky Way is charted today).
- **System:** the whole system you are in as one flat circle seen from straight above, north up, to scale (see System size): the star in the middle, the planets as marks on their orbits, the belt as a dashed ring, the station as a small mark with its name beside its planet (a true-size disc hid the inner planets), every rock that can be picked up (in its ore's colour), every ship (you pulsing, friendly green, angry orange) live, and your course and its end while you fly. **A tap anywhere** sends the move command point to move sends, to that point of the system (outside the rim: the rim); the map stays open while you fly, a tap elsewhere re-targets, closing it keeps the course, and in flight a tap or a key replaces it as always. Not draggable, no zoom gestures, no card of facts (what a system is like goes on the galaxy map as a label, designs pending: board `map-labels-r5`). Only the system you are in has this view: other systems have no planets in the data.
- **Universe:** the four galaxies where `galaxies.at` puts them on one big canvas (`maptuning.universe`, `galaxyBox`), the same at every screen size: the player drags it and zooms it with the wheel or two fingers, the first look has your galaxy in the middle; black-hole tunnels as dashed purple lines from hole to hole (all locked).
- **Planets on the flat map:** the planets are pictures far below the play plane (the backdrop, `layer: planets`); nothing can fly to them. On the chart (`Features/Sol` `Chart`) each sits on its real orbit today, the whole turned so Earth lies under Earth Station, the distances squeezed (a power of the au) so Earth is as far from the star as the station and the outermost orbit (Saturn) at `systems.orbitsTo` (0.9) of the radius. The flight view's backdrop keeps its own picture.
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

## System size
Every system is one flat circle on the play plane (decisions 2026-12-15): its star at `systems.starX/starY`, its radius such that the slowest ship class crosses it from rim to rim in `systems.crossSeconds` (120 s). Today the slowest is the Max Transporter, 65 px/s ÷ 20 px a cell = 3.25 cells/s, so 390 cells across, a radius of 195 cells (1 cell = 7.27 m: 2.8 km); the Max Speed (9 cells/s) crosses it in about 43 s, the Nano (5 cells/s) in 78 s. Sol's star stands 62 cells west of Earth Station (where the sky shows the Sun from the station); the start, the station, the pilots' rounds and the traffic's edge lie inside, and the ore field covers the whole circle (`02-resources.md` → The ore field). A save from before the rim that stands outside it starts on the rim. The ship never leaves it: a destination outside goes to the rim (Core's `Place`, kept by Flight); no jump edges before M6.

Zones are areas inside systems, and whole systems can be mostly one zone. They set the danger, not the ore.

## Pilots
NPC pilots live like players (`pilots` in the data). They mine, sell at stations, fight enemies and take contracts you never see; they never take yours.
They never attack you or each other, and **you cannot attack your own race**: human ships (Earth pilots) are friendly (`friendly` in `data/crews.json`, Core's `Npc.Friendly`): green on the screen, the small map and the Map, never targeted, no beam hits them (`04-combat-death.md` → Own race). Their ship fits their level and zone. More pilots in safe zones, few in danger.
**Like other players** (decisions 2026-12-14): every friendly pilot has a call sign (a first name or a handle, sometimes with a number; no two in the system alike) and a level, read as a rank like yours (`data/callsigns.json`), shown in a green tag over its ship (rank letter and step in the star class's colour, then the name; its marker adds no second name). The name comes from the system, the pilot's place in its list and its trip, never from the game's random: the same ship keeps its name.
Only the system you are in is simulated, so it is kept busy. In Sol 5 pilots (`pilots` in `data/systems.json`) fly between random points round Earth Station and rest a few seconds at each (`data/pilotflight.json`): 3 are Earth pilots (a Micro, Mili and Max Fighter: the Nano is the player's, so the player knows which ship is theirs);
8 more are **traffic** (`traffic`, `trafficFrom`): each comes in from 120 cells round the station (inside the system's circle; seen near the station and from the start), flies to the station and docks (it leaves the space: no body), undocks after 10 to 25 s, flies out and is gone, and 5 to 25 s later a new pilot comes in its place (`tripPace`, `dockMin/Max`, `awayMin/Max`). They come in the second tick, so what the first makes keeps its numbers; the Map counts every ship in the space;
2 are the **Mining crew**, Earth Mining Operation employees in Mid Transporters (`data/foes.json`): human but not friendly, passive until you shoot one, then it fights back until it or you die or you stay away for 10 s.
They die and respawn like you and drop nothing. Only stations buy and sell, at fixed prices.
Their chat: a few lines, mostly calls for help with bosses. Pilots exist only in the Milky Way; nobody else can cross a black hole.

## Shared kills
Kill XP is split by share of damage. The first hitter has 10 s to loot the wreck, then anyone may. If the first hitter dies or leaves, whoever did most damage gets the 10 s.

## Enemy behaviour (state machine)
Idle/Patrol → (sees player AND hostile) → Alert → Attack → (player very far away) → Patrol.
- "Sees" = player within the enemy's sensor range.
- No faction is friendly. Who they are: `09-world.md`.

## The sky (backdrop)
Behind the play plane the system's planets are drawn where they really are today (decisions 2026-12-14): each body's mean longitude at J2000, its period, eccentricity and longitude of perihelion (`period`, `l0`, `e`, `peri` in `data/systems.json`, JPL's elements; Kepler's equation gives where it is on its ellipse, the orbits' tilt left out; `backdropBodies` holds those only the sky draws: the Moon, Uranus, Neptune, Pluto), worked out once when the world is first drawn after loading (`Sol/Sim/Sky.cs`), then still. The frame follows Earth: the Sun, Earth and the station never move; every other planet sits in the direction it has from Earth today (the Sun's direction is the one the picture shows), farther the farther it is (`skyReach` × distance^`squeeze`), deeper and smaller; the Moon round Earth at its real phase. A body without elements gets a made-up period (Kepler's third law) and start angle (from its name), the same every time: the rule for other systems once they have planets.

## Stations
- At most one per star system, at a planet, named after it. The last station you docked at is your respawn point.
- Built by whoever owns the system and shaped like their ships. Human stations are round and white, four looks (`stations.looks`).
- 150 grid cells across (1.1 km, about 3000 px: 10 times the longest ship, more than a screen). Every ship fits into every dock. Ships fly over a station, they never bump into it.
- Every station has a **safe zone**, even an alien one: nobody attacks you there. You can dock at every station: sell, buy, save, respawn.
- Docking: fly over the station → its buttons appear.
