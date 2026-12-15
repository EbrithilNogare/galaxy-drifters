# §universe / §zones / §stations — Universe, zones, NPCs, stations

The universe, Sol, the Map screen, zones, pilots, enemies and stations. Numbers: `data/systems.json`, `galaxies.json`, `starmap.json`, `maptuning.json`, `zones.json`, `crews.json`, `foes.json`, `pilotflight.json`, `callsigns.json`. Code: `Features/Sol`, `Features/Map`.

![System map](../../design/renders/gdd/map-system.webp)
![Galaxy map](../../design/renders/gdd/map-galaxy.webp)
![Earth Station](../../design/renders/spec/station_disc_top.webp)

## Built
### Systems
- Every system is **one flat circle** on the play plane, seen from above, north up. Its radius is set so the slowest ship class crosses it rim to rim in `systems.crossSeconds` (120 s).
- **Sol** (only system with a layout): 390 cells across, radius 195 (1 cell = 7.27 m). The Max Transporter (3.25 cells/s) crosses it in 120 s, the Nano (5 cells/s) in 78 s, the Max Speed in about 43 s.
- The ship never leaves the circle: a destination outside goes to the rim (Core `Place`, kept by Flight). A saved position outside starts on the rim.
- The player starts at the plane's origin, just off Earth Station's west corner. The star stands 62 cells west of the station.
- Planets and the Sun are pictures far below the play plane (layer `planets`), not to scale and dulled; nothing can fly to them. The sky shows the planets where they really are today (JPL orbital elements, Kepler's equation, Earth/station fixed, Sun upper left where the key light comes from); the Moon at its real phase (`Sol/Sim/Sky.cs`). A body without elements gets a made-up but stable period.

### Earth Station
- One station (`systems.json`, model `station_disc`, 105 cells across); ships fly over it, never bump into it. Its dock (a landing disc, half the station's size) shows the Trade and Garage buttons.
- Docking: fly over it. A ship lost in a fight wakes here.

### Map screen
- Opens from the small map, on the System level; three icon keys switch System, Galaxy, Universe. A change of level zooms (`maptuning.zoomSeconds`).
- **System:** the whole circle to scale: star, planets on their orbits, the belt as a dashed ring, the station as a small mark, every pickable rock (in its ore's colour), every ship live (you pulsing, friendly green, angry orange), and your course. A tap anywhere sends the same move command a tap in flight sends (outside the rim: the rim). The map stays open while you fly. No drag, no zoom, no facts card.
- **Galaxy:** the galaxy's stars as a dot-matrix hologram in its shape (arms of a spiral or bar, a ring, a cluster). Each star is in its zone's colour; you are ringed. A press opens a card: zone, owner, ores, richness, neighbours. The Jump key is dimmed ("Jump drive not fitted").
- **Universe:** the four galaxies on one canvas you drag and zoom; black-hole tunnels as dashed purple lines (all locked).
- Only the Milky Way is charted (`galaxies.json`); the rest show stars without names.
- The data holds all 4 galaxies and 31 systems (`starmap.json`), but only Sol can be flown.

### Zones
- `data/zones.json` has four (Haven, Frontier, Badlands, Deep Void); today a zone is a name and a colour: the HUD map's rim, the place name, the Map card. Sol is **Frontier**.
- The lab's gas rate reads the zone (`10-lab.md`). Nothing else reads it: weapons are never locked, enemies do not follow zone rules.

### Pilots, traffic, enemies in Sol
- **Friendly pilots** (Earth: Micro, Mili, Max Fighter ships): green on screen, map and Map; never targeted, never hit by a beam, no weapons. 3 fly between random points round the station and rest at each (`pilotflight.json`).
- Each has a **call sign and a rank** like another player (`callsigns.json`), shown in a green tag over the ship. The name comes from the system, the pilot's place and its trip, never from the game's random.
- **Traffic:** 8 ships come in from 120 cells round the station, dock (leave the space), undock after 10–25 s, fly out; a new one replaces each 5–25 s later. They come in the second tick so earlier ids stay stable.
- **Mining crew:** 2 Mid Transporters of Earth's Mining Operation (`foes.json`): human, not friendly. Passive until you shoot one; then only that ship follows and fights until it dies, you die, or you stay beyond `enemyForgets` for 10 s. Its wreck gives Scrap.
- Only the system you are in is simulated. Pilots drop nothing, die and respawn.

## Planned
### Hierarchy and jumps
- Universe → 4 galaxies → 31 systems → bodies (star, planets, moons, belts, nebulae, stations, wrecks). Galaxies and systems are placed by hand; the seed only places ores and enemies.
- **Jumps:** from anywhere in a system's **jump ring** (the outer 20 % of the radius, from 0.8 × radius to the rim) you charge the jump drive and pick a neighbour on the galaxy map; neighbours are the galaxy map's jump links (the hexagon grid of `starmap.json` only places the stars). One fuel cell a jump (`05-energy-flight.md`).
- **The rim is a soft border** (replaces today's clamp): behind it no ores and no pilots spawn, and stray asteroids fall on your ship (the system's gravity is too weak to sweep them up), harder the longer you stay out and the further you are from the star. Nothing else stops you; stay too long and you lose the ship.
- **Black holes:** one system per galaxy is its black hole, leading to the next galaxy's. A normal system with the hole in the middle (fly in to cross), no station, few rocks, enemies around. Only your ship can cross, after the Sunlighter base.
- Other systems get their own bodies, stations and layout; today they have none.
- Systems are about a minute or two across.

| Galaxy | Shape | Who |
|---|---|---|
| Milky Way | 9: the Drain in the middle, two arms of 4; Sol second from the end of the right arm | people, the Wakeful; the Sunlighter base hides in the Fence |
| Ember Reach | 9: the Swallow in the middle, two arms curling round | Krett and Wenna, the Burn where they meet |
| Shroud | 7 packed: the Leaving in the middle | Oolm and Tesk, the Scar, the Hush in the Hollow |
| The Halo | 6 in a ring, the Threshold on the left | the Hush; built by the Sunlighters |

- Each system has one owner and a clue; visiting all of a galaxy is an achievement. A species' home system sells its modules. Eight systems hold a named boss's lair (`bosses` in `design/gdd-data.js`).
- Ores per system: `02-resources.md` → Planned.

### Zone rules
| Zone | NPCs | Weapons |
|---|---|---|
| Haven | pilots, no enemies | locked |
| Frontier | pilots; enemies ignore you until you shoot, then only the one you hit fights back | yes |
| Badlands | enemies attack on sight | yes |
| Deep Void | the Hush in packs, no sunlight | yes |
- Zones are areas inside systems; a system may be mostly one zone. They set the danger, not the ore.
- **System rules** (`universe.rules`, for a whole system): Radiation (battlefields) drains shields, never HP; Dark shows only a small circle round you; Heat makes top speed 30% lower.
- Stars behave like real ones (`stars`), but are only a background picture.
- Enemy strength depends on the galaxy only (`enemies`), never on the player.

### Pilots and enemies
- Pilots in the Milky Way only, counts per zone (`pilots.perZone`); they mine, sell, fight and take contracts you never see. Chat: a few lines, mostly calls for help with bosses.
- **Enemy states:** Idle/Patrol → sees player and hostile → Alert → Attack → player very far → Patrol. "Sees" = inside sensor range. No faction is friendly. Packs of Krett call the next pack.
- **Shared kills:** XP split by share of damage; the first hitter has 10 s to loot, then anyone. If the first hitter dies or leaves, whoever did most damage gets the 10 s.

### Stations
- At most one per system, at a planet, named after it. Built by the system's owner, shaped like their ships; human looks are Wheel, Disc, Twin Ring, Open Docks (`11-models.md`). Standard size 150 cells (1.1 km, more than a screen); every ship fits every dock.
- Every station has a **safe zone**, even an alien one: nobody attacks you there. You can dock everywhere: sell, buy, save, respawn. The last station you docked at is your respawn point.
- Alien stations: `09-world.md`.
