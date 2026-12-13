---
id: lab
name: Lab
family: lab
code: art/lab.py (the machines: art/shipkit.py -> lab_machine, lab_floor, lab_room)
source: design/ship-interiors.js (the lab of the pixel art: gas tanks, crafter, research desk, cell store)
---
## Job
The one lab every ship has (`docs/design/10-lab.md`), drawn large on the Lab screen as a 3D model seen from above at an angle, with a live plate over every machine (a tank's gas and level, the crafter's job and queue, the desk's topic, the store's cells, the rack's parts). It must read at a glance: which box is which machine, and where its plate goes. The same machines, without the rim walls, stand in every ship (the library part `lab`, placed on the `lab` anchor; scaled evenly in a narrow ship).

## Look in one line
A dark tiled workshop 16 x 9 m with the four gas tanks glowing in a row along the far wall, a robot-arm crafter in the middle, a research desk with a hologram and a specimen tank at the back right, and a cell store and a parts rack along the front; the inside style of the ships (light grey furniture on dark frames, yellow marks, thin cyan light), people none.

## Size
16 x 9 m = 2.2 x 1.24 cells (`art.scale.lab`, 1 cell = 7.27 m), floor at z = 0, centred on 0, x across, y along. Everything faces -y (toward the camera, which looks from the south like the game camera). The standalone model adds three rim walls (0.4 m thick, 1.1 m high, outside the 16 x 9 m) on the far side and left and right, so it is 16.8 x 9.4 m = 2.31 cells wide; the front (-y, the door side) is open. Triangles: at most 1500 (`art.budget` lab), 1368 with the walls (collector 122 each and its strip 2, crafter 202, desk 168, rack 132, specimen 120, store 116, floor 58, shell 76); the ship part (no walls, one mesh) 1286. Every face that looks straight down is left out (the camera is always above).

## Layout (metres from the room's centre; x right, y toward the far wall; a machine's origin is its footprint centre on the floor)
Fifteen named objects, all children of the root `lab`:
| Object | Place (x, y) | What it is | Top |
|---|---|---|---|
| `lab_floor` | 0, 0 | 16 x 9 slab of dark tiles (`tile`) with pale seams every 2 m and a seam along y = -2.25, 0, 2.25; the gas lines on it in the gas colours (each from its collector's front down to a header at y 1.4, a cyan line on it, one feed to the crafter's intake); a bus at y -1.9 from the crafter toward the store and the rack; two yellow lane marks along the crafter's work zone | 0 |
| `lab_shell` | (standalone only) | rim wall 1.1 m high on the far side and on both sides, dark (`furn_dark`), mid-grey top, a cyan light strip along the far wall, four pilasters on it, two yellow marks | 1.1 |
| `lab_collector_hydrogen` / `_helium` / `_neon` / `_xenon` | (-6.6, 3.3), (-4.3, 3.3), (-2.0, 3.3), (0.3, 3.3) | 2 m square plinth, a hexagonal glass tank 3 m tall (radius 0.85) whose body is the gas's own glowing material `gas_<gas>` (colours from `data/labgases.json`), its level strip on its front (the next row), two struts, an intake cone and a manifold beam across the top that joins its neighbours | 3.99 |
| `lab_collector_<gas>_strip` (x4) | the tank's front: (x, 3.3 - 0.882), foot 0.9 m above the floor | the tank's level strip on its own (2 triangles, `trim_glow`, 0.12 x 1.6 m, facing -y), its origin at its foot: the Lab screen scales its height (Unity's y) from 0 to 1 to show the gas level instead of hiding a full strip | 2.5 |
| `lab_crafter` | (0.4, -0.2) | a 4.4 x 1.8 m bench (dark body, light top) with a black work cell, a screen and two lamps on its front, a yellow robot arm on a hexagonal base at the left end reaching over the work cell, two finished parts (violet `mod_boost`, amber `mod_power`) on the right, a gas intake at the back, a gantry with a cyan work light behind | 3.6 |
| `lab_desk` | (4.3, 3.2) | the research desk 3.2 x 1.1 m, two cyan screens facing the camera, a hexagonal projector on the desk with a cone and a turning crystal of `shield_glow` (the hologram), a seat in front | 2.8 |
| `lab_specimen` | (7.0, 3.1) | a plinth, an open glass tube 1.9 m tall (hexagon, radius 0.85) you can look into, a faceted green creature (`lamp_g`) with three tentacles floating in it, a small console with a screen in front | 2.3 |
| `lab_store` | (-5.0, -3.4) | the cell store: a 4.8 m cabinet, six bays with a door each, two cyan slits (`core_glow`: the fuel cells) per door, a yellow tab | 1.8 |
| `lab_rack` | (5.0, -3.4) | the queue rack: 4.8 m open steel shelving, three shelves, six coloured crates (module parts) on them | 1.7 |

## Colour and light
The inside palette (`furn_*`, `tile`, `deck`), yellow marks, thin cyan light (`trim_glow`). Glow only where it has a job: the four gas tanks (`gas_<gas>`), the screens, the cell slits, the hologram, the specimen, the finished parts, the light strips. The one ceiling lamp is the `light_lab` anchor (lab light, `art.lights.lab`).

## Anchors
`plate_<machine>` at the top centre of each machine, where the screen puts its plate (x, y = the machine's origin, z = its highest point): `plate_collector_hydrogen`, `plate_collector_helium`, `plate_collector_neon`, `plate_collector_xenon`, `plate_crafter`, `plate_desk`, `plate_store`, `plate_rack`, `plate_specimen`. `light_lab` in the room's middle, 3.5 m above the floor. Exported as empties like the ships' anchors.

The Lab screen does not show this standalone model: it zooms from the Fit view onto the lab of the player's own ship (floor 1) and tilts the camera up to about 60 degrees from straight down. So every ship's own glb carries the same nine anchors next to its `lab` anchor, on its floor 1 object: `plate_<machine>_0_<ship>_floor_0` (the ships' anchor naming), at the machine's top centre in the ship's frame, its height scaled by the ship's lab scale (`lab` anchor scale), plus the two `light_lab` anchors. One code path puts them there (`shipkit.place_lab`, called by `deck_core.lab_walls` and by Mili's own lab walls), together with the `lab` part and the four tanks' level strips as their own parts, `part:collector_<gas>_strip#<n>` (origin at the strip's foot, scaled with the lab), so the game can fill each strip to its gas level.
The ships' lab has its south wall (the camera side, with the door) as a 1.2 m half wall (`shipkit.LAB_FRONT_WALL`) instead of the full 5 m floor height, so a tilted camera sees into the lab. `art/labtilt.py` checks it: from the south at 0, 45 and 60 degrees every plate anchor is visible in all four ships (with the full-height wall the rack and the store were hidden at 45, and at 60 on the Nano also two collectors, the desk and the specimen tank). Hidden by shape at 60 degrees: the door frame covers the crafter's front.

## Never
Rim walls on the ship's part (the ship has its own walls), a person, more than 1500 triangles, glow on anything that does no work, a machine that does not face the camera (-y), a name other than the ones above (the game finds machines and plates by name).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.31 x 1.29 x 0.55 cells (across x along x height); lowest z -0, highest z 0.55.
- Triangles: 1368.
- Materials by surface area: `furn_dark` 31%, `tile` 26%, `furn_mid` 20%, `furn_light` 6%, `glass` 3%, `gas_xenon` 2%, `gas_neon` 2%, `gas_helium` 2%.
- Anchors:  x1, light x1, plate_collector_helium x1, plate_collector_hydrogen x1, plate_collector_neon x1, plate_collector_xenon x1, plate_crafter x1, plate_desk x1, plate_rack x1, plate_specimen x1, plate_store x1.
### Top view (front = top row, one character = 0.19 x 0.18 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.00 up in steps of 0.06.
```
277777733555
989989895655
.00.010.2222
0...6846...0
....22220...
4.0.4..303.3
433340033333
```
Paint map of what is seen from above:
```
beeeeebbeebb
ebbebebepcbl
.stbrbf..bb.
bd.ddeadd.db
......f.....
..b...b..e..
.cbc...bncfb
```
Key: `a` = `tile`, `b` = `furn_mid`, `c` = `furn_light`, `d` = `tile_edge`, `e` = `furn_dark`, `f` = `furn_yellow`, `l` = `lamp_g`, `n` = `mod_cargo`, `p` = `trim_yellow`, `r` = `gas_neon`, `s` = `gas_hydrogen`, `t` = `gas_helium`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `light` at (0.00, 0.00, 0.48)
- `plate_collector_helium` at (-0.59, 0.45, 0.55)
- `plate_collector_hydrogen` at (-0.91, 0.45, 0.55)
- `plate_collector_neon` at (-0.28, 0.45, 0.55)
- `plate_collector_xenon` at (0.04, 0.45, 0.55)
- `plate_crafter` at (0.06, -0.03, 0.50)
- `plate_desk` at (0.59, 0.44, 0.38)
- `plate_rack` at (0.69, -0.47, 0.24)
- `plate_specimen` at (0.96, 0.43, 0.32)
- `plate_store` at (-0.69, -0.47, 0.25)

### Lit faces (the only glow)
- `lamp_g`: 39 faces, e.g. (0.9,0.5) (0.9,0.5) (0.9,0.5) (0.9,0.5) (0.9,0.5) (0.9,0.5) (1.0,0.5) (1.0,0.5) (1.0,0.5) (1.0,0.5) ...
- `shield_glow`: 27 faces, e.g. (0.6,0.5) (0.6,0.5) (0.6,0.5) (0.6,0.5) (0.6,0.5) (0.6,0.5) (0.6,0.5) (0.6,0.5) (0.6,0.5) (0.6,0.5) ...
- `core_glow`: 17 faces, e.g. (0.0,-0.0) (0.0,-0.0) (0.0,-0.0) (0.0,0.0) (0.0,-0.0) (-1.0,-0.5) (-1.0,-0.5) (-0.8,-0.5) (-0.8,-0.5) (-0.7,-0.5) ...
- `glass`: 12 faces, e.g. (0.9,0.5) (0.9,0.5) (1.0,0.5) (1.0,0.5) (1.0,0.5) (1.1,0.5) (0.9,0.4) (0.9,0.4) (1.0,0.4) (1.1,0.4) ...
- `trim_glow`: 11 faces, e.g. (0.0,0.6) (0.4,0.5) (0.6,0.5) (0.7,0.5) (-0.9,0.3) (-0.6,0.3) (-0.3,0.3) (0.0,0.3) (-0.4,0.2) (0.1,0.0) ...
- `gas_helium`: 7 faces, e.g. (-0.7,0.5) (-0.6,0.5) (-0.5,0.5) (-0.7,0.4) (-0.6,0.4) (-0.5,0.4) (-0.6,0.3)
- `gas_hydrogen`: 7 faces, e.g. (-1.0,0.5) (-0.9,0.5) (-0.8,0.5) (-1.0,0.4) (-0.9,0.4) (-0.8,0.4) (-0.9,0.3)
- `gas_neon`: 7 faces, e.g. (-0.3,0.5) (-0.3,0.5) (-0.2,0.5) (-0.4,0.4) (-0.3,0.4) (-0.2,0.4) (-0.3,0.3)
- `gas_xenon`: 7 faces, e.g. (-0.0,0.5) (0.1,0.5) (0.1,0.5) (-0.0,0.4) (0.0,0.4) (0.1,0.4) (0.0,0.3)
- `screen`: 4 faces, e.g. (0.4,0.5) (0.7,0.5) (1.0,0.2) (0.2,-0.2)
- `lamp_y`: 1 faces, e.g. (0.0,-0.2)
- `mod_boost_glow`: 1 faces, e.g. (0.2,-0.0)
- `trim_yellow`: 1 faces, e.g. (0.6,0.4)
- `glass_dark`: 1 faces, e.g. (1.0,0.4)
<!-- measured:end -->
