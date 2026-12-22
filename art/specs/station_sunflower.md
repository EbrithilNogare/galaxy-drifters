---
id: station_sunflower
name: Rime Station (the Sunflower)
family: stations
code: art/stations.py -> sunflower()
source: the user's pick (2026-12-22, #352) out of five designs: the outer ring stays, many more solar panels, a smaller middle, made by people like Earth Station
---
## Job
The harbour of the Narrows. The red dwarf is dim, so the station is one big leaf: it charges the fuel cells ships need for the jump road, and sells them. 38 people live here.

## Look in one line
A ring with lit windows filled with one disc of solar cells round a small landing deck, open on the left for ships, with homes, charging halls and radiators on its outside.

## Size
About 139 cells across (the ring's corners at radius 58). Built at real size (1 cell = 7.27 m). Top at z = TOP (-1.5): nothing is higher, ships fly over it.

## Layout (cells from the centre; side k of 24 is centred at 15 k deg, counter-clockwise from +x; the finished model is turned by 180 deg, so in the game the gate faces west, where ships arrive)
1. **Deck** (the dock): a hexagon of radius 9.6, top 0.4 below TOP. Anchor `dock` in its middle.
2. **Solar disc**: three rings of cells (17.4-25.5, 26.5-36.5, 37.5-47.5) in black frames on four hoops, tied to the ring by trusses. Six panels were swapped for plain dark ones. A gantry with the cleaners' yellow cart lies across the outer two rings at -37.5 deg.
3. **Gate**: side 11 (165 deg) is open through ring and disc, a straight channel 12.5 cells wide; green lamp on one side, red on the other.
4. **Tunnels** at 0, 90 and 270 deg from the deck over the disc to the ring; the disc has a slot under each.
5. **Outside the ring**, each joined to the tunnel by a short passage: homes and work rooms on 0, 1, 2, 5, 6, 18, 19, 21, 23; gardens under glass on 3 and 20; charging halls with racks of cells (the full ones glow) on 8, 9, 14, 15; radiators on 4, 7, 17, 22 (charging makes heat); the control room beside the gate on 13, with a dish.
6. **Water and air**: a pair of tanks inside the ring at 3, 5 and 20.
7. **Docking stations** on 10, 12 and 16, pointing outward. Anchor `berth` beyond each collar (6 in all).

## Who lives there
10 at the cells and racks, 6 panel cleaners, 6 dock crew, 3 traders, 3 cooks, 2 medics, 4 mechanics, 4 children. Everybody reaches every room through the ring without a suit.

## Colour and light
The Hoop's Night colours (`station_hoop.md`): dark walls, roofs one step lighter, lit windows. The glowing cells are the only strong light.

## Never
A pale wall, orange, a ship or hull, a second gate, a room no tunnel reaches, anything above TOP.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 134.59 x 138.67 x 2.78 cells (across x along x height); lowest z -4.3, highest z -1.52.
- Triangles: 19164.
- Materials by surface area: `metal_black` 28%, `station_dark` 28%, `solar_dark` 17%, `hull_dark` 12%, `metal_dark` 6%, `station_hull` 4%, `window_glass` 1%, `runway` 1%.
- Anchors: berth x6, dock x1.
### Top view (front = top row, one character = 11.22 x 11.56 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.30 up in steps of 0.31.
```
...769858...
.6898999986.
599868668996
887768666886
896778666697
988888766689
988888766689
89666866669.
888668666898
79966866899.
..898999886.
..56698566..
```
Paint map of what is seen from above:
```
...dddcbe...
.dbiccccbbe.
cdcbeaaafbke
bcfaaaeaafbe
dcaaaeaaaacb
dcaaabmaaacb
bcaaamm...fb
dceaaaaaaab.
ddfaaeaaefcb
.ibfaaaafbb.
..bcbcccbke.
...cddcbe...
```
Key: `a` = `solar_dark`, `b` = `station_dark`, `c` = `hull_dark`, `d` = `station_hull`, `e` = `metal_black`, `f` = `metal_dark`, `i` = `lab_leaf`, `k` = `core_glow`, `m` = `hazard`.

### Anchors (x, y, z in cells)
- `berth_0` at (24.70, 59.99, -2.80)
- `berth_1` at (39.60, 51.39, -2.80)
- `berth_2` at (64.30, 8.60, -2.80)
- `berth_3` at (64.30, -8.60, -2.80)
- `berth_4` at (59.99, -24.70, -2.80)
- `berth_5` at (51.39, -39.60, -2.80)
- `dock_0` at (0.00, -0.00, -1.90)

### Lit faces (the only glow)
- `station_window`: 240 faces, e.g. (-5.6,65.4) (-1.9,65.4) (1.9,65.4) (-11.2,64.8) (-14.1,64.0) (-19.8,62.5) (-22.7,61.7) (-1.7,60.6) (5.1,60.6) (-10.4,59.9) ...
- `lamp_y`: 222 faces, e.g. (0.0,57.8) (-7.6,57.7) (7.6,57.7) (-0.2,57.6) (0.0,57.6) (0.0,57.6) (0.2,57.6) (-7.8,57.5) (-7.6,57.5) (-7.6,57.5) ...
- `lamp_b`: 90 faces, e.g. (26.6,61.1) (26.9,61.1) (26.8,61.0) (26.8,61.0) (26.7,60.9) (26.9,60.9) (24.7,57.8) (25.0,57.8) (24.9,57.7) (24.9,57.7) ...
- `glass_dark`: 13 faces, e.g. (62.8,21.7) (60.3,21.1) (65.2,21.1) (58.5,19.3) (67.0,19.3) (57.9,16.8) (62.8,16.8) (67.7,16.8) (58.5,14.4) (67.0,14.4) ...
- `lamp_r`: 12 faces, e.g. (62.7,17.1) (63.0,16.9) (62.5,16.8) (62.8,16.8) (62.8,16.8) (62.8,16.6) (57.5,-7.4) (57.3,-7.6) (57.5,-7.6) (57.5,-7.6) ...
- `core_glow`: 11 faces, e.g. (43.8,50.8) (47.3,47.3) (49.1,45.5) (50.8,43.8) (55.4,37.8) (56.7,35.6) (50.8,-43.8) (45.5,-49.1) (43.8,-50.8) (37.8,-55.4) ...
- `lamp_g`: 6 faces, e.g. (53.6,-22.0) (53.4,-22.2) (53.6,-22.2) (53.6,-22.2) (53.8,-22.2) (53.6,-22.4)
<!-- measured:end -->
