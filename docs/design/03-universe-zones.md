# §universe / §zones / §stations — Universe, zones, NPCs, stations

The universe, Sol, the Map screen, zones, pilots, enemies and stations. Numbers: `data/systems.json`, `galaxies.json`, `starmap.json`, `maptuning.json`, `jump.json`, `zones.json`, `combat.json` (sensors, alert, safe zone), `crews.json`, `foes.json`, `pilotflight.json`, `callsigns.json`, `rim.json`. Code: `Features/Sol`, `Features/Map`, `Features/Rim`, `Features/Jump`, `Features/Combat` (enemy states, safe zones), `Features/IceField` (ice lanes: `icefields.json`).

![System map](../../design/renders/gdd/map-system.webp)
![Galaxy map](../../design/renders/gdd/map-galaxy.webp)
![Earth Station](../../design/renders/spec/station_disc_top.webp)

## Built
### Systems
- Every system is **one flat circle** on the play plane, seen from above, north up. Its radius is set so the slowest ship class crosses it rim to rim in `systems.crossSeconds` (487.5 s; "slowest" = the class with a standard M1 engine in every slot, `ShipSpeeds`: 80 px/s, the Max Transporter; systems were 120 s across until decisions 2026-12-19, then 5 times wider; when speed came only from engines the number went from 600 to 487.5 so the radius stayed 975 cells).
- **Sol**: 1950 cells across, radius 975 (1 cell = 7.27 m). The Max Transporter (4 cells/s with M1 engines) crosses it in 487.5 s, the Nano (8 cells/s) in about 244 s, the Max Speed (14.1 cells/s) in about 139 s. A system is laid out when `systems.json` has its entry: Sol and the Narrows so far.
- The circle is a soft border, not a wall (below, **The rim**): flight (a tap, hold or WASD) may take the ship past it. Only a tap on the Map (it charts just the circle) is moved to the rim, and a saved position outside starts on the rim (Core `Place.Inside`). Pilots, traffic and ores never go or spawn outside it, and an angry pilot's chase stops at the circle.
- The player starts at the plane's origin, just off Earth Station's west corner. The star stands 310 cells west of the station (the start, the station, its pilots and traffic and the 8 starter rocks keep their places; only the distances to the rest of the system were scaled).
- Planets and the Sun are pictures far below the play plane (layer `planets`), not to scale and dulled; nothing can fly to them. The sky shows the planets where they really are today (JPL orbital elements, Kepler's equation, Earth/station fixed, Sun upper left where the key light comes from); the Moon at its real phase (`Sol/Sim/Sky.cs`). A body without elements gets a made-up but stable period.

### The rim
- Beyond the circle (the star's distance over the radius, Core `Place`) stray asteroids fall on the player's ship: the system's gravity is too weak to sweep them up. A rock is thrown every `hitEvery` (0.6 s), flies in for `flightSeconds` (0.5 s) from outside the system (straight out from the star, up to `spreadDegrees` either side) and lands as a hit through the same shield-then-hull path as a laser; a rock in the air when the ship is back inside is gone. At most `maxRocks` at once.
- A rock does as much as the storm does in `hitEvery` seconds, and the storm does a share of the ship's own points (its hull plus its fitted shield; hull alone when nothing fits shields), so a big ship has the same share a second: percent of the points a second = `pctBase` (1.4) + `pctPerCell` (0.22) × how many cells beyond the rim (decisions 2026-12-19: by distance, no timer, so a system of any size has the same rim). The rim starts `edge` (0.5) cells past the circle, so a point moved onto the circle is never out. `graceSeconds` (4 s) only decides when a new crossing counts as fresh (its first rock comes a moment later). A fitted Nano that turns back at once after 20 cells (7 s outside) loses about 19 % of its points, after 2 cells next to nothing; 10 cells out for 35 s, or 50 cells out, loses the ship (you wake at Earth Station like after a fight); 10 cells for 20 s hurts and spares it. A slower ship is out longer for the same trip: the unfitted Max Transporter (3.25 cells a second) loses about 47 % on the 20-cell trip and the whole ship by 35 s at 10 cells. It gives no XP, achievements or loot; every number is `rim.json`. Without Combat the rocks fall harmlessly and the warning still shows.
- The View: each rock is a stone (`stone_a`, `stone_b`, `stone_c`) that streaks in toward the ship and bursts on the shield (cyan flash and ring) or the hull (orange flash, chips); a faint field of drifting stones beyond the rim, denser the further out, seen from inside; a pill at the top from `warnCells` (25 cells inside the rim, in cells like the field), "Edge of the system: asteroids beyond", and outside a red pulsing one, "Asteroid storm: head back", with chevrons round the ship pointing to the star (`07-ui-controls.md`). The Map shows the rim and your ship outside it. Pooled and capped (`look` in `rim.json`) for phones.
- It is its own feature: without `Features/Rim` there is no storm and no clamp, and flight simply goes on. Core carries the hit as `ShipEvents.Struck`, which Combat takes off the shield and hull.

### Jumps
- **The jump ring** is the outer part of a system's circle, from `ringStart` (0.8) of the radius to the rim. In it a 60° arc (`arcDegrees`) faces each neighbour of `starmap.json`, centred on the direction the Galaxy map draws the line to it (north up, as in the system; the spiral arms are bent, so this is not the hexagon's side: from Sol the Narrows is at 25°, the Shallows at 164°). Only neighbours that `systems.json` lays out get an arc (decisions 2026-12-19); which ones, and where, the game's composition root works out (`App/Sim/Travel`), so the jump feature knows neither the map nor the systems. On the Shroud's shaken map some neighbours are drawn 42° to 58° apart, so their arcs would share part of the ring (the first wins there; no rule yet); elsewhere arcs never touch.
- A jump arrives in the next system's arc that faces back (the same line on the map, the other way), at `arrive` (0.9) of its radius. How to jump: `05-energy-flight.md` → Jumps between systems.
- Sol's neighbours on the map are the Narrows and the Shallows. The Narrows is built, so Sol has an arc to it (25°) and the Narrows one back (205°); the Shallows is not, so no arc leads there yet.
- The Map card's Jump key stays dimmed (the jump is made in flight): without the drive it says "No jump drive yet. Earth sends none."; with it, for a system an arc leads to, to jump from that arc; for a neighbour with no arc yet, that no way is charted; for any other, that a jump goes only to a neighbour.

### Earth Station
- One station (`systems.json`, model `station_disc`, 105 cells across); ships fly over it, never bump into it. Its dock (a landing disc, half the station's size) shows the Trade and Garage buttons.
- Docking: fly over it. A ship lost in a fight wakes here.
- **Safe zone:** round every station (Core's `Dock`), `combat.safeMargin` beyond its own circle: no beam burns from or into it, a press on Fire there focuses the ship but is refused ("Weapons locked: station safe zone" at the top for `beam.lockedSeconds`), and an enemy hunting you stops at its rim and goes back to patrol (Frontier: calm until hit again).

### Map screen
- Opens from the small map, on the System level; three icon keys switch System, Galaxy, Universe. A change of level zooms (`maptuning.zoomSeconds`).
- **System:** the whole circle to scale: star, planets on their orbits, the belt as a dashed ring, the station as a small mark, every pickable rock (in its ore's colour), every ship live (you pulsing, friendly green, angry orange), and your course. A tap anywhere sends the same move command a tap in flight sends (outside the rim: the rim). The map stays open while you fly. No drag, no zoom, no facts card.
- **Galaxy:** the galaxy's stars as a dot-matrix hologram in its shape (arms of a spiral or bar, a ring, a cluster). Each star is in its zone's colour; you are ringed. A press opens a card: zone, owner, ores, richness, neighbours. The Jump key is dimmed (Jumps, above).
- **Universe:** the four galaxies on one canvas you drag and zoom; black-hole tunnels as dashed purple lines (all locked).
- Only the Milky Way is charted (`galaxies.json`); the rest show stars without names.
- The data holds all 4 galaxies and 31 systems (`starmap.json`), but only Sol and the Narrows can be flown.

### The Narrows
- The first system after Sol, by jump from Sol's Narrows arc (25°) and back; one entry of `systems.json` plus its lines in `orefield`, `rocks`, `shops`, `sun`, `icefields`: no code. Frontier, 420 s across (radius 840 cells: narrower than Sol). A dim **red dwarf** (`sun.json` red-dwarf: small, deep red, dimmer than the white-hot Sun), two rocky planets (Cinder, Hearth), the **ice giant Rime** (a pale blue-grey gas ball, with its moon Shard) and the outer ring The Fringe; **Rime Station** (model `station_wheel`, 150 cells) circles Rime; the start stands 118 cells west of it. The jump arrives 756 cells from the star, west of the lane.
- **Ore:** Cobalt (blue) and Copper (teal), 50 rocks, the same belt and rules as Sol; eight fixed rocks round the start (six Cobalt, two Copper).
- **Shop:** Rime Station sells Mark 1 and 2 of Earth's module list; fuel cells and paints are sold at every dock. Prices are the same at every station (`trade.json` has no price per station): a better Copper price here is planned.
- **Cast:** six Earth ships as traffic, two friendly pilots (a Micro at the start, a Mili far west) and one lone Wakeful raider (a Mili) lurking in the lane; Frontier, so it fights only when shot.
- **The ice field** (`Features/IceField`, `icefields.json`, keyed by system; Sol has none): a lane (a line from one point to another, a width) of ice rocks made from the entry alone (`count` rocks, one per stretch of the lane at a random place across it, `sizeMin` to `sizeMax` cells across, its own random stream from `seed`; no entity, no ore, nothing to pick up). Any ship, the player's or a pilot's, whose middle comes within a rock's radius plus `touch` cells is slowed: what it has above `slow` (0.3) of its top speed shrinks at `grip` (12) a second (`IceSystem`, after Flight and the pilots, before Motion; the top speed is the fitted one, else the class's), and once clear its own steering speeds it up again. The Narrows' lane runs from (-215, -330) to (-150, 260), 36 cells wide, 360 rocks: between the jump arrival and the station, clear of the start, the station and the starter belt, so the way in crosses it (a Nano loses about four seconds crossing). The View draws each rock as a plain stone tinted pale blue (`tint`, `glow`) turning slowly. Pictures: `out/unity/narrows-*.png`.

### Zones
- `data/zones.json` has four (Haven, Frontier, Badlands, Deep Void); each has a name, a colour (the HUD map's rim, the place name, the Map card) and a rule. Sol is **Frontier**.
- **One zone per system** (`systems.zone`). Sol puts the zone and its rule (`zones.npcs`, `zones.weapons`) on Core's `Place` of the player; the lab's gas rate reads the zone (`10-lab.md`), the fight its rule:

| Zone | NPCs | Weapons |
|---|---|---|
| Haven | pilots, no enemies (planned: a Haven system's cast has none) | locked |
| Frontier | pilots; enemies ignore you until you shoot, then only the one you hit fights back | yes |
| Badlands | enemies attack the moment their sensors see you | yes |
| Deep Void | the Hush (planned), no sunlight | yes |

- Where weapons are locked no beam burns, yours or theirs; a press on Fire is refused with the same line as in a safe zone (Earth Station, above).

### Pilots, traffic, enemies in Sol
- **The cast** (`systems.cast`, each with a kind and a home of `systems.homes`): friendly pilots, traffic and crews, all there from the start (A living system, below).
- **Friendly pilots** (kind `pilot`; Earth: Micro, Mili, Max Fighter ships): green on screen, map and Map; never targeted, never hit by a beam, no weapons. Each patrols its sector: between random points of its home, resting at each (`pilotflight.json`); one sector holds the start, the others are spread over the system.
- Each has a **call sign and a rank** like another player (`callsigns.json`), shown in a small green tag over the ship: the rank as a copy of the player's star badge (its class colour and a star per step; "L12" where the game has no ranks), the call sign beside it, and thin HP and shield bars under them: a friendly pilot is never fought, so its bars are always full (look only; none in a game without fighting). The name comes from the system, the pilot's place and its trip, never from the game's random.
- **Traffic** (kind `traffic`, its home the station): comes in from `systems.trafficFrom` cells round the station, docks (leaves the space), undocks after `pilotflight.dockMin` to `dockMax` seconds, flies out; a new one replaces it `awayMin` to `awayMax` seconds later. It never appears or vanishes near the player: the edge lies beyond `pilotflight.near` of a player at the station (checked when the game starts), a ship comes in only at an edge point the player is not near (else it stays away a little longer), docks only inside the station, and one that leaves flies on outward while the player is near it. Traffic comes in the second tick so earlier ids stay stable.
- **Mining crew** (kind `crew`; Mid Transporters of Earth's Mining Operation, `foes.json`; how many and where: `systems.cast`, a pair beside the start, more in the starter belt and the outer field): human, not friendly; each mines rocks of its home. Sol is Frontier, so it is passive until you shoot one; then only that ship follows and fights until it dies, you die, or you stay beyond `enemyForgets` for `forgetSeconds`. Its wreck gives Scrap; the crew comes back home after `pilotflight.respawnMinutes`.
- **The lone Wakeful** (kind `crew`, a Mili of `foes.json` at the home `mars-belt`, in the belt near Mars): the first fight. It is neutral like the Mining crew; it is the weakest enemy and the tutorial's fight: the start kit alone loses to it on average, the Nano with the Shield the Night shift asks for beats it narrowly (a test plays both: `FirstFightTests`). Scrap in its wreck; it comes back like a crew.
- Only the system you are in is simulated. Pilots drop nothing, die and respawn.
- **Enemy states** (any ship of `foes.json`, whatever its faction; no faction is friendly; Combat, one state machine): **Patrol** (it flies its rounds) → it sees you in a hostile zone → **Alert** for `combat.alertSeconds` (a blinking "!" pill over it in the hostile marker colour) → **Attack** (it follows you and fires) → you are gone, beyond `combat.enemyForgets` for `forgetSeconds`, or inside a safe zone → **Patrol**. "Sees" = inside its sensors: `foes.sensors`, else `combat.sensorRange` (at most `enemyForgets`). Where enemies are neutral (Frontier) only a hit starts the Attack, for the ship hit. Only ships in a hostile zone are looked at, and only by a distance check; a far enemy thinks of nothing.

## Planned
### Hierarchy and jumps
- Universe → 4 galaxies → 31 systems → bodies (star, planets, moons, belts, nebulae, stations, wrecks). Galaxies and systems are placed by hand; the seed only places ores and enemies.
- **Each system is made by hand like Sol, one entry of `systems`:** `bodies` (planets), `backdrop` and `backdropBodies` (the pictures behind), `stations` (one; none only with `stationless`: black holes and the Halo), `homes` and `cast` (who flies where), `startX`/`startY`, `starX`/`starY`, `crossSeconds`; its ore field (`orefield`), fixed rocks (`rocks`), place on the map (`starmap`) and shops (`shops`, keyed by its station's name) are entries in their own topics. The seed (fixed, mixed with time) places only rocks and ordinary enemies. Each boss has its set area, as in an MMO.
- **Which system runs:** the save's `at.sys`, else `start.system`; only that one is simulated, built from its entry by code that names no system.
- **System features** (one or two per system, a feature may repeat; the ice field is built, Built → The Narrows): binary stars (heat over the whole system), minefield, an ancient Sunlighter beacon to decode, a ruin field of Sunlighter stones (history lines), a pirate den (a Wakeful base to clear), a quiet system (nothing hostile).
- **Black holes:** one system per galaxy is its black hole, leading to the next galaxy's. A normal system with the hole in the middle (fly in to cross), no station, few rocks, enemies around. Only your ship can cross, after the Sunlighter base.
- Other systems are entries to add: data only, no code.

| Galaxy | Shape | Who |
|---|---|---|
| Milky Way | 9: the Drain in the middle, two arms of 4; Sol second from the end of the right arm | people, the Wakeful; the Sunlighter base hides in the Fence |
| Ember Reach | 9: the Swallow in the middle, two arms curling round | Krett and Wenna, the Burn where they meet |
| Shroud | 7 packed: the Leaving in the middle | Oolm and Tesk, the Scar, the Hush in the Hollow |
| The Halo | 6 in a ring, the Threshold on the left | the Hush; built by the Sunlighters |

- **The Halo** (the Sunlighters built it): perfect systems with planets in exact rings, one Sunlighter research for the lab per system, only M4 ores and tier-5 salvage, no stations (you live from your lab and cargo; a lost ship wakes at the last station in Shroud), tier-5 salvage from old wrecks and Sunlighter ruins you loot quietly while the Hush hunts, the last star map pointing past it. It plays as quiet horror: you gather without being seen.
- Each system has one owner and a clue; visiting all of a galaxy is an achievement. A species' home system sells its modules. Eight systems hold a named boss's lair (`bosses` in `design/gdd-data.js`).
- Ores per system: `02-resources.md` → Planned.

### Zone rules
- A zone sets whether enemies are passive or attack, never the ore. A Haven system's cast has no enemies.
- **System rules** (`universe.rules`, for a whole system): Radiation (battlefields) drains shields, never HP; Dark shows only a small circle round you; Heat makes top speed 30% lower.
- Stars behave like real ones (`stars`), but are only a background picture.
- Enemy strength depends on the galaxy only (`enemies`), never on the player.

### Pilots and enemies
- Pilots in the Milky Way only, counts per zone (`pilots.perZone`); they mine, sell, fight and take contracts you never see. Chat: a few lines, mostly calls for help with bosses.
- **A living system** (2026-12-18; built for Sol): every system keeps a fixed cast of pilots and enemies spread over the whole system (`systems.cast`), each with a kind (pilot, traffic, crew) and a home (`systems.homes`: a sector, the belt, a den; traffic's home is the station); nobody spawns or vanishes near the player. All are simulated all the time: far ones only drift round their home on a cheap path (`pilotflight.drift`); near ones (`pilotflight.near`, about two screens) decide every `pilotflight.think`: pilots patrol their sector, crews mine their part of the field and fight back (Combat), traffic docks and leaves. A killed ship comes back at its home after `pilotflight.respawnMinutes`, never within the near radius of the player (it waits). Ships on the same plane keep apart with a cheap push (`pilotflight.pushGap`, `push`) so models do not overlap; enemies spread round a target only when it costs nothing in the fight (planned).
- **Encounters:** outside special places enemies fly alone at random spots (seeded like ores); two may meet. Groups live only in set places: boss lairs, pirate dens.
- **Behaviours:** kiter (keeps its longest reach; Wakeful), rusher (flies straight at you, strong up close; Krett), flees at low HP and calls friends (Krett packs), swarm of tiny drones (the Hush), sniper (very long reach, slow; Wenna), cloaker (invisible until it fires; Oolm in the dark); Tesk kite like the Wakeful.
- **Bosses:** a lair with hazards (mines, storm) and many enemies round a strong ship; it comes back once a day (real time) with the same loot every time.
- **The Hush** cannot be killed, only driven off (its bosses can). Unseen until close (no marker, only a ripple), it swarms out of burned-out stars on a timer.
- **Packs:** Krett packs call the next pack (the states themselves are built: Built → Enemy states).
- **Shared kills:** XP split by share of damage; the first hitter has 10 s to loot, then anyone. If the first hitter dies or leaves, whoever did most damage gets the 10 s.

### Stations
- One in every system except the black holes and the Halo, at a planet, named after it. Built by the system's owner, shaped like their ships; human looks are Wheel, Disc, Twin Ring, Open Docks (`11-models.md`). Standard size 150 cells (1.1 km, more than a screen); every ship fits every dock.
- Every station has a **safe zone**, even an alien one (built for every station: Built → Earth Station). You can dock everywhere: sell, buy, save, respawn. The last station you docked at is your respawn point.
- Alien stations: `09-world.md`.
