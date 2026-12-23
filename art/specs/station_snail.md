---
id: station_snail
name: Harrow Station (the Snail)
family: stations
code: art/stations.py -> snail()
source: the user's pick (2026-12-23, #293), round 2 of the designs for Harrow Station
---
## Job
The home of Greyfield's four mining crews. It is a hundred years old: every generation built the next stretch of the same corridor, and the next one is being built now. 70 people live here.

## Look in one line
One corridor that winds outward in more than two turns with rooms on its outer side, dark and patched near the landing deck, clean with solar cells outside, bare ribs at the open end.

## Size
About 159 cells across. Built at real size (1 cell = 7.27 m). Top at z = TOP (-1.5): nothing is higher, ships fly over it.

## Layout (cells from the centre; after t turns the corridor is 17 + 17.6 t + 2.2 t² from it; the finished model is turned so that in the game the open end is in the north-east, where the player comes from)
1. **Deck** (the dock): a hexagon of radius 9.6, top 0.4 below TOP. Anchor `dock` in its middle. A short tunnel leads to the inner end of the corridor.
2. **Corridor**: tunnels about 12.6 long with a round joint between them. Rooms stand only on the outer side, one a tunnel, each with a door.
3. **The first years** (tunnels 0 to 9): the founders' hall with a round window, homes in dark steel with patched roofs and small windows, a garden, water and air tanks, the school with three skylights.
4. **The second turn** (10 to 19): lighter homes, a garden, two yards with bins of iron and rose quartz, the market with awnings in two colours.
5. **The new turn** (from 20): homes with solar cells behind them, two gardens, the workshop with yellow marks at its doors, the control room, three docking stations on stubs (22, 28, 34) with no solar cells beside them. Anchor `berth` beyond each collar (6 in all).
6. **The stretch being built**: four more sides as bare trusses with the ribs of the corridor, two frames with their first plates, one frame that is empty, a yellow cart, red lamps.
7. Trusses every 60 deg hold the turns together.

## Who lives there
30 miners of the four crews, 6 dock crew, 6 mechanics who also build the next stretch, 5 traders, 6 cooks, 3 medics, 3 teachers, 11 children. Everybody reaches every room through the corridor without a suit.

## Colour and light
The Hoop's Night colours (`station_hoop.md`); the first turn is one step darker. The ore and the awnings are the only strong colours.

## Never
A pale wall, a ship or hull, a room on the inner side of the corridor, a second way in from the deck, a finished end, anything above TOP.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 158.93 x 147.07 x 2.78 cells (across x along x height); lowest z -4.3, highest z -1.52.
- Triangles: 18046.
- Materials by surface area: `station_dark` 49%, `hull_dark` 12%, `station_hull` 10%, `metal_black` 10%, `solar_dark` 6%, `metal_dark` 5%, `window_glass` 3%, `runway` 2%.
- Anchors: berth x6, dock x1.
### Top view (front = top row, one character = 13.24 x 13.37 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.30 up in steps of 0.31.
```
...67798....
.6769999876.
678987789876
679789996996
798999889898
797989879899
678998779797
678969999986
.66899779986
..669999876.
....677956..
```
Paint map of what is seen from above:
```
...ccabg....
.ccaaadabgc.
.caddahbdacc
ccaoeddabdh.
cadedb.bbaab
caaabbblbadb
afadbbllbbaa
ffbabhbbbdac
.ffadbbbdac.
..fiahadacc.
....ccabg...
```
Key: `a` = `station_hull`, `b` = `station_dark`, `c` = `solar_dark`, `d` = `hull_dark`, `e` = `runway`, `f` = `metal_dark`, `g` = `metal_black`, `h` = `lab_leaf`, `i` = `station_window`, `l` = `hazard`, `o` = `mod_boost`.

### Anchors (x, y, z in cells)
- `berth_0` at (-5.09, 77.88, -2.80)
- `berth_1` at (12.03, 76.18, -2.80)
- `berth_2` at (69.59, 20.46, -2.80)
- `berth_3` at (71.50, 3.37, -2.80)
- `berth_4` at (22.96, -62.55, -2.80)
- `berth_5` at (5.99, -65.36, -2.80)
- `dock_0` at (-0.00, -0.00, -1.90)

### Lit faces (the only glow)
- `lamp_y`: 330 faces, e.g. (-4.8,59.4) (-4.5,59.3) (-4.9,59.2) (-4.7,59.2) (-4.7,59.2) (-4.6,59.1) (7.9,58.2) (8.1,58.1) (-17.4,58.0) (8.0,58.0) ...
- `station_window`: 308 faces, e.g. (2.7,69.0) (-8.0,67.7) (-12.0,67.3) (-16.0,66.8) (2.4,65.9) (12.9,65.7) (-22.3,65.4) (16.7,64.4) (2.2,64.3) (-26.1,64.1) ...
- `lamp_b`: 90 faces, e.g. (-3.6,79.8) (-3.8,79.7) (-3.6,79.6) (-3.6,79.6) (-3.5,79.6) (-3.6,79.5) (10.9,78.4) (10.8,78.2) (10.9,78.2) (10.9,78.2) ...
- `lamp_r`: 30 faces, e.g. (29.9,58.1) (29.5,58.0) (29.7,57.9) (29.7,57.9) (30.0,57.8) (29.6,57.7) (-65.9,-7.9) (-65.6,-8.0) (-65.8,-8.1) (-65.8,-8.1) ...
- `glass_dark`: 13 faces, e.g. (28.5,62.7) (31.1,62.6) (26.3,61.4) (33.3,61.3) (25.0,59.3) (34.5,59.1) (29.7,57.9) (25.0,56.7) (34.5,56.6) (26.2,54.5) ...
<!-- measured:end -->
