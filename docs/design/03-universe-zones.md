# §universe / §zones / §stations — Universe, zones, NPCs, stations

Lists: `design/gdd-data.js` → `universe`, `stars`, `zones`, `factions`, `pilots`, `stations`.

## Hierarchy
Universe → Galaxies (4) → Regions (13) → Star systems → Bodies (star, planets, moons, belts, nebulae, stations, wrecks).
- Inside a system: free flight.
- System → system: **edge jumps** with fuel cells (`05-energy-flight.md`).
- Galaxy → galaxy: **black holes**. Only your ship can cross them, after the Sunlighter base.
- Galaxies, regions and systems are **placed by hand**. The seed only places ores and enemies, never which species lives where.
- The start is Sol, our Solar System, with Earth Station above Earth.

## Galaxies and regions
| Galaxy | Regions | Who |
|---|---|---|
| Milky Way | Sol, the Narrows, the Fence | people, the Wakeful; the Sunlighter base hides in the Fence |
| Ember Reach | the Kilns, Trikk, Wehla, the Burn | Krett and Wenna, their battlefield |
| Shroud | the Scar, Lohun, Setik, — | Oolm and Tesk, their battlefield, the Hush |
| The Halo | the Berth, the Halo | the Hush; a galaxy the Sunlighters built |

Each region has one owner; every region holds a clue, and charting all its systems is an achievement. What else each region holds (home ore, modules, boss lairs) is open (open question `homes` on the Questions page).
Each next module level needs an ore from a region you have not farmed yet.

## Real physics
Stars behave like real ones (list in `stars`), but the star is only a background picture: nothing in the sky blocks or affects the ship. Battlefields have **radiation** (`09-world.md`); what heat and dark regions do is open (open question `effects` on the Questions page). Space is squeezed: a system is about a minute across.

## Zones
| Zone | NPCs | Weapons | Loot tier |
|---|---|---|---|
| Haven | pilots, no enemies | locked | 1 |
| Frontier | pilots; enemies ignore you until you shoot | yes | 1–3 |
| Badlands | enemies attack on sight | yes | 3–4 |
| Deep Void | the Hush in packs, no sunlight | yes | 4–5 |

Zones are areas inside systems, and whole systems can be mostly one zone. Whether the galaxy or the zone sets the ore tier is open (open question `tiers` on the Questions page).

## Pilots
NPC pilots live like players (`pilots` in the data). They mine, sell at stations, fight enemies and take contracts you never see; they never take yours.
They never attack you or each other, and you cannot attack them. Their ship fits their level and zone. More pilots in safe zones, few in danger; no names.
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
- 1568 px across (10 times the longest ship). Every ship fits into every dock. Ships fly over a station, they never bump into it.
- Every station has a **safe zone**, even an alien one: nobody attacks you there. You can dock at every station: sell, buy, save, respawn.
- Docking: fly over the station → its buttons appear.
