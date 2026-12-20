---
id: station_disc
name: Disc station (Earth Station until 2026-12-20)
family: stations
code: art/stations.py -> disc()
source: the user's three.js prototype's Earth Station (commit 2ea68ea, prototype/3d low poly art prototype/blender/props.py -> station) and the user's notes of 2026-12-12 (empty middle, solars, parking spots, connected pods and modules, lights, an architecture with an industrial purpose, more colour and material)
---
## Job
The harbour of the first system: safety, trade, repair, respawn. From above it must read as "land here" before anything else, and as a place where people live and work: every part has a job you can name.

## Look in one line
A working wheel in the dark: a hexagonal landing hub in an empty middle, four pressurised spokes out to a ring of twelve white pods joined by modules (homes, parking berths, a cargo yard, fuel tanks), two solar wings and two radiator booms.

## Size
105 cells across (x, the solar wings' tips at x = +-52.5), 100 along (y, the radiator booms' ends). Built at real size (1 cell = 7.27 m): the game draws it 105 cells across (`data/systems.json`). Top at z = TOP (-1.5): nothing is higher but the parts set on the decks (3 cm proud, `stations.LIFT`, so no two tops share a plane) and the beacons (1 cm), ships fly over it. About 17,500 triangles (budget `station` 25,000).

## Layout (cells from the centre; angles from +x, counter-clockwise; heights below TOP)
1. **Hub** (the dock): a hexagon of radius 12 (corners at 0, 60, ... deg), 2.2 deep, `station_grey` sides, `station_white` top. On it the **landing pad**: a hexagon of radius 9.5, top 0.4 below TOP, dark `runway`, a yellow `hazard` line along each edge, `lamp_y` lamps along the edges, a hazard hexagon mark in the middle. The anchor `dock` is the middle of the pad.
   - **Control tower** on the 0 deg corner (x 12.5): the station's tower part (hexagonal stub, a band of cool windows, a dish, a red lamp). A **comm dish** on the 180 deg corner.
   - **Airlocks**: a white block (2.6 x 2.6) on each corner where a spoke starts (60, 120, 240, 300 deg).
2. **Spokes**, four, at 60, 120, 240 and 300 deg, from the hub corner (r 12) to the ring pod (r 32.2): a pressurised tube (radius 0.9, `hull_light`, 12 sides, shaded smooth) with `trim_orange` bands every 5 cells, a truss beside it (`station_grey` rails, `station_dark` braces), a pipe pair on the other side (`metal`). A small pod (radius 1.6) halfway (r 23).
3. **The empty middle**: nothing between the hub and the ring but the spokes, so the background shows through.
4. **Ring pods**, twelve, at r 35 and angles 0, 30, ... 330 deg, joined by the **ring corridor**: a pressurised tube (radius 0.9, `hull_light`, a `trim_orange` band in the middle) on a `station_grey` sill along each chord between two pods. A pod: a drum of radius 2.8 (12 sides, `station_white`), a dark glass band (`glass_dark`), a `hull_light` dome up to TOP, a beacon on top (`lamp_r` on the pods at 0, 60, ..., `lamp_b` on the others).
5. **Ring modules**, twelve, outside the corridor (centred at 15, 45, ... deg, 38.9 from the centre, along the chord): 12 long, 8 wide, on a `station_grey` frame deck. Four kinds, in this order from 15 deg, three times round:
   - **Homes**: two pressurised tubes (radius 1.6, `hull_light`, smooth) side by side with `trim_orange` bands near their ends and a row of 8 warm windows (`window`) on each, a `station_white` link block with roof vents in the middle.
   - **Parking berths**: a dark deck (`runway`) with two landing spots (hazard hexagon marks, four `light_blue` lamps each, anchor `berth` in the middle of each), a `station_white` hangar wall with three dark doors along the inner edge, a yellow fuel arm (`furn_yellow`) to each spot, `lamp_y` lamps along the outer edge.
   - **Cargo yard**: a `station_dark` deck with three container stacks (the station's container part: yellow, olive, grey, orange, blue, white boxes) and a folded crane.
   - **Fuel tanks**: three round tanks (radius 1.9, `mod_power` ochre, smooth) with a `trim_orange` band, on cradles, joined by a pipe run (`metal`) with a pump box.
6. **Solar wings** on the pods at 0 and 180 deg: a truss boom out to x +-52.5 and four panels on each (`solar`: dark blue, a little metallic and glossy, so it catches the light; a `station_dark` frame and cell lines). Panels centred at x +-46 and +-50.2, y +-5.6 (4 x 9 each). A navigation light on each tip: `lamp_r` at -x (port), `lamp_g` at +x (starboard).
7. **Radiator booms** on the pods at 90 and 270 deg: a truss out to r 50 with two radiator stacks (`metal_light`, `metal_mid` fins) on each.

## Colour and light
Concrete greys (`station_white`, `station_grey`, `station_dark`) for frames and decks; bright `hull_light` only on what holds air (tubes, spoke tubes, pod domes), so the living parts read first; rust `trim_orange` bands; colour from what is stored: ochre fuel tanks (`mod_power`), the containers, yellow fuel arms and crane; glossy dark blue solar panels and dark glass. Light only where it has a job: warm home windows, the pad and berth lamps, beacons on the pods, navigation lights on the wing tips. Smooth by angle (the kit default): tubes, domes and tanks are round, boxes and hexagons keep their edges.

## Anchors
`dock` in the middle of the landing pad (0, 0, TOP - 0.4): unchanged, the player docks over the middle. `berth` x6, the middle of each parking spot (for traffic that parks).

## Never
A closed disc or a filled middle, anything above TOP, a bright glowing hull, neon edges, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 105 x 100 x 3.81 cells (across x along x height); lowest z -5.3, highest z -1.49.
- Triangles: 17466.
- Materials by surface area: `station_grey` 23%, `hull_light` 20%, `station_dark` 19%, `station_white` 14%, `solar` 4%, `runway` 4%, `mod_power` 3%, `trim_orange` 3%.
- Anchors: berth x6, dock x1.
### Top view (front = top row, one character = 8.75 x 9.09 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -5.30 up in steps of 0.42.
```
.....88.....
..88899886..
..899..998..
.69.8888.98.
888..88..888
899.8888.998
888..88..888
.89.8888.98.
..899..998..
..48899886..
....7886....
```
Paint map of what is seen from above:
```
.....aa.....
..hbacbabk..
..abc..bcd..
.kbbbhhbbbb.
adb..bb..baa
ebc.adcc.bce
aab..bb..baa
.jbbbhhbbbg.
..abc..bca..
..hbabbdb...
....naar....
```
Key: `a` = `station_dark`, `b` = `hull_light`, `c` = `station_white`, `d` = `runway`, `e` = `solar`, `g` = `mod_power`, `h` = `trim_orange`, `j` = `metal_light`, `k` = `hazard`, `n` = `window`, `r` = `lamp_y`.

### Anchors (x, y, z in cells)
- `berth_0` at (25.81, 30.06, -2.38)
- `berth_1` at (30.06, 25.81, -2.38)
- `berth_2` at (-37.38, 13.12, -2.38)
- `berth_3` at (-38.94, 7.33, -2.38)
- `berth_4` at (13.12, -37.38, -2.38)
- `berth_5` at (7.33, -38.94, -2.38)
- `dock_0` at (-0.00, 0.00, -1.90)

### Lit faces (the only glow)
- `lamp_y`: 438 faces, e.g. (3.9,35.7) (3.8,35.6) (3.8,35.6) (3.9,35.6) (3.9,35.6) (3.9,35.6) (4.8,35.4) (4.9,35.4) (4.9,35.3) (4.9,35.3) ...
- `glass_dark`: 295 faces, e.g. (0.0,37.8) (0.0,37.7) (-1.4,37.4) (-1.4,37.4) (1.4,37.4) (1.4,37.4) (-2.4,36.4) (-2.4,36.4) (2.4,36.4) (2.4,36.4) ...
- `light_blue`: 144 faces, e.g. (25.9,33.5) (26.0,33.5) (25.9,33.4) (26.0,33.4) (26.0,33.4) (26.0,33.4) (29.1,30.3) (29.3,30.3) (29.2,30.2) (29.2,30.2) ...
- `lamp_r`: 48 faces, e.g. (-17.5,30.5) (17.5,30.5) (-17.6,30.3) (-17.5,30.3) (-17.5,30.3) (-17.4,30.3) (17.4,30.3) (17.5,30.3) (17.5,30.3) (17.6,30.3) ...
- `window`: 48 faces, e.g. (-27.0,32.4) (-27.8,31.6) (-28.6,30.8) (-29.3,30.0) (-30.1,29.3) (-30.9,28.5) (-22.6,28.0) (-31.7,27.7) (-23.4,27.2) (-32.5,26.9) ...
- `lamp_b`: 36 faces, e.g. (0.0,35.2) (-0.2,35.0) (0.0,35.0) (0.0,35.0) (0.2,35.0) (0.0,34.8) (-30.3,17.6) (30.3,17.6) (-30.5,17.5) (-30.3,17.5) ...
- `window_cool`: 36 faces, e.g. (12.5,1.8) (12.2,1.5) (12.5,1.5) (12.5,1.5) (12.8,1.5) (12.5,1.3) (11.2,1.0) (13.8,1.0) (10.9,0.8) (11.2,0.8) ...
- `lamp_g`: 6 faces, e.g. (52.2,0.2) (52.0,0.0) (52.2,0.0) (52.2,0.0) (52.5,0.0) (52.2,-0.2)
<!-- measured:end -->
