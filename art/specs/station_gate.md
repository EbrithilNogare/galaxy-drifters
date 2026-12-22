---
id: station_gate
name: Stile Station (the Gatehouse)
family: stations
code: art/stations.py -> gatehouse()
source: the user's pick (2026-12-23, #293) out of three designs for Stile Station
---
## Job
The border post of the Fence. Every ship that goes on toward the Wakeful flies through the lane, is looked into by the scanner and written down. 56 people live here.

## Look in one line
Two long walls of rooms with an open lane of lights between them, green on the right and red on the left, a yellow scanner across the entrance, the landing deck in the middle.

## Size
137 cells long and 97 wide. Built at real size (1 cell = 7.27 m); the lane is 43 cells wide between its light rails. Top at z = TOP (-1.5): nothing is higher, ships fly over it.

## Layout (cells from the centre, as gatehouse() draws it, south = -y; the finished model is turned by 180 deg and the game turns it back, so in the game it stands exactly like this, its entrance in the south, where the player comes from)
1. **Deck** (the dock): a hexagon of radius 9.6, top 0.4 below TOP. Anchor `dock` in its middle. A tunnel to each wall.
2. **Walls**: at x = -24 and 24 a corridor of eight tunnels from y = -60 to 60, a round joint every 15 cells.
3. **West wall, the border guard**, from the south: rooms, the guard hall with yellow stripes, the yard of seized containers under a yellow cart, rooms, the cells with small windows and a yard under a grating, rooms, water and air tanks, rooms.
4. **East wall, the families**: homes, garden, homes, the school with three skylights, homes, the market with awnings in two colours, garden, homes.
5. **Scanner** at y = -30: two trusses with yellow edges and nine blue lamps between them.
6. **Bridge** at y = 30: a truss with the control room in the middle, which looks down the whole lane.
7. **Lane lights**: a rail of small lamps along each wall and four big ones on short arms, green in the east, red in the west.
8. **Outside the walls**: fields of solar cells, radiators behind the cells and the gardens, a dish behind the tanks.
9. **Docking stations** at the four ends of the walls. Anchor `berth` beyond each collar (8 in all).

## Who lives there
16 border guards, 8 clerks, 6 dock crew, 5 mechanics, 4 traders, 4 cooks, 3 medics, 2 teachers, 8 children. Everybody reaches every room through the corridors and the tunnels over the deck without a suit.

## Colour and light
The Hoop's Night colours (`station_hoop.md`): dark walls, roofs one step lighter, lit windows. Yellow only where the guard works.

## Never
A pale wall, a ship or hull, two walls that look the same, anything standing in the lane but the deck, anything above TOP.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 97.6 x 137.15 x 2.78 cells (across x along x height); lowest z -4.3, highest z -1.52.
- Triangles: 14294.
- Materials by surface area: `station_dark` 35%, `metal_black` 21%, `hull_dark` 11%, `solar_dark` 10%, `station_hull` 7%, `metal_dark` 6%, `runway` 3%, `window_glass` 2%.
- Anchors: berth x8, dock x1.
### Top view (front = top row, one character = 10.84 x 11.43 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.30 up in steps of 0.31.
```
689...986
6786.6876
6796.6986
679666987
6896.6977
689878976
669878975
6896.6976
689676986
679676986
6686.6866
689...986
```
Paint map of what is seen from above:
```
acc...cca
abd...dba
dhdf.fcca
acdfffdga
abdf.fdea
abddjddba
abddcddcd
abdf.fdba
acdfcfdca
dhdfkfdcb
abd...dba
acc...cca
```
Key: `a` = `solar_dark`, `b` = `station_hull`, `c` = `station_dark`, `d` = `hull_dark`, `e` = `runway`, `f` = `metal_dark`, `g` = `metal_black`, `h` = `lab_leaf`, `j` = `hazard`, `k` = `glass_dark`.

### Anchors (x, y, z in cells)
- `berth_0` at (-32.60, 66.50, -2.80)
- `berth_1` at (-15.40, 66.50, -2.80)
- `berth_2` at (15.40, 66.50, -2.80)
- `berth_3` at (32.60, 66.50, -2.80)
- `berth_4` at (-32.60, -66.50, -2.80)
- `berth_5` at (-15.40, -66.50, -2.80)
- `berth_6` at (15.40, -66.50, -2.80)
- `berth_7` at (32.60, -66.50, -2.80)
- `dock_0` at (0.00, -0.00, -1.90)

### Lit faces (the only glow)
- `lamp_r`: 204 faces, e.g. (21.6,57.6) (21.4,57.4) (21.6,57.4) (21.6,57.4) (21.8,57.4) (21.6,57.2) (21.6,54.2) (21.4,54.0) (21.6,54.0) (21.6,54.0) ...
- `lamp_g`: 198 faces, e.g. (-21.6,57.6) (-21.8,57.4) (-21.6,57.4) (-21.6,57.4) (-21.4,57.4) (-21.6,57.2) (-21.6,54.2) (-21.8,54.0) (-21.6,54.0) (-21.6,54.0) ...
- `lamp_b`: 174 faces, e.g. (-31.3,68.6) (-16.7,68.6) (16.7,68.5) (31.3,68.5) (-31.4,68.4) (-31.3,68.4) (-31.3,68.4) (-31.1,68.4) (-16.8,68.4) (-16.7,68.4) ...
- `lamp_y`: 156 faces, e.g. (-24.0,45.2) (24.0,45.2) (-24.2,45.0) (-24.0,45.0) (-24.0,45.0) (-23.8,45.0) (23.8,45.0) (24.0,45.0) (24.0,45.0) (24.2,45.0) ...
- `station_window`: 153 faces, e.g. (-33.4,57.2) (-24.0,57.0) (-24.0,55.5) (24.0,55.5) (-33.4,54.1) (-28.0,54.1) (28.0,54.1) (-24.0,54.0) (24.0,54.0) (24.0,52.5) ...
- `glass_dark`: 13 faces, e.g. (-1.3,-25.3) (1.3,-25.3) (-3.5,-26.5) (3.5,-26.5) (-4.7,-28.7) (4.7,-28.7) (-0.0,-30.0) (-4.7,-31.3) (4.7,-31.3) (-3.5,-33.5) ...
<!-- measured:end -->
