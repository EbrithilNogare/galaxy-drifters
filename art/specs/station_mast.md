---
id: station_mast
name: Riddle Station (the Mast)
family: stations
code: art/stations.py -> mast()
source: the user's pick (2026-12-22, #293) out of the five designs drawn for Rime Station (#352)
---
## Job
The last safe light before the Badlands: it relays Earth's voice to the systems beyond, and it is the rescue post. Ships that were shot up in the Sieve come here, their crews go to the hospital. 34 people live here.

## Look in one line
A long truss with twelve solar wings through a ring with lit windows, one great dish on the far side, a white cross on a dark roof.

## Size
About 153 cells along the truss, 121 across (the ring's corners at radius 41). Built at real size (1 cell = 7.27 m). Top at z = TOP (-1.5): nothing is higher, ships fly over it.

## Layout (cells from the centre, as mast() draws it; side k of 18 is centred at 20 k + 10 deg, counter-clockwise from +x; the finished model is turned by -90 deg, so in the game the gate faces east, where ships arrive)
1. **Deck** (the dock): a hexagon of radius 9.6, top 0.4 below TOP. Anchor `dock` in its middle. Tunnels to the ring at 90, 220 and 320 deg.
2. **Mast**: a truss along x from tip to tip through the deck and the ring's corners at 0 and 180 deg. Outside the ring it carries six pairs of solar wings; a few of their panels were swapped for plain dark ones. Inside it carries four batteries with a glowing strip, radiators on both sides of each.
3. **Ring**: 18 tunnels with a round joint at every corner. Side 13 is the gate, a green lamp on one side and a red one on the other.
4. **Relay**, on the side away from the gate: the great dish (radius 13) and two small ones. The control room sits on the tunnel between the dish and the deck.
5. **Rescue post**: the hospital with a lit cross (side 9) and the rescue hall with yellow stripes at its doors (side 17).
6. **Homes and work rooms** inside the ring on 1, 2, 3, 5, 6, 7, 10 and 16; gardens under glass on 0 and 8; water and air tanks on 12 and 14.
7. **Docking stations** outside on 11, 12, 14 and 15, on both sides of the gate. Anchor `berth` beyond each collar (8 in all).

## Who lives there
8 relay crew, 8 rescue pilots and medics on call, 5 doctors and nurses, 4 mechanics, 3 dock crew, 2 traders, 2 cooks, 2 gardeners. Everybody reaches every room through the ring without a suit.

## Colour and light
The Hoop's Night colours (`station_hoop.md`): dark walls, roofs one step lighter, lit windows. The cross is the brightest thing on it.

## Never
A pale wall, a red cross, a ship or hull, a second gate, a room the ring does not reach, anything in the way in, anything above TOP.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 121.42 x 152.55 x 3.03 cells (across x along x height); lowest z -4.55, highest z -1.52.
- Triangles: 14420.
- Materials by surface area: `station_dark` 31%, `metal_black` 25%, `solar_dark` 16%, `hull_dark` 11%, `station_hull` 8%, `metal_dark` 5%, `window_glass` 1%, `runway` 1%.
- Anchors: berth x8, dock x1.
### Top view (front = top row, one character = 12.14 x 12.71 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.55 up in steps of 0.34.
```
.666766...
.666766...
.698996...
8988889...
998887987.
98.8888988
98.8888988
9988879877
8988889...
.698996...
.666766...
.666766...
```
Paint map of what is seen from above:
```
.aaaaaa...
.aaaaaa...
.aaaaaa...
ccbchbc...
ccdddlbcb.
cc.dcjbdcc
cb.dgcbcbc
ccdddlbcb.
ccbbhbd...
.aaaaaa...
.aaaaaa...
.aaaaaa...
```
Key: `a` = `solar_dark`, `b` = `station_hull`, `c` = `station_dark`, `d` = `hull_dark`, `g` = `runway`, `h` = `lab_leaf`, `j` = `glass_dark`, `l` = `window_glass`.

### Anchors (x, y, z in cells)
- `berth_0` at (-29.69, 37.70, -2.80)
- `berth_1` at (-40.74, 24.53, -2.80)
- `berth_2` at (-41.61, 23.02, -2.80)
- `berth_3` at (-47.50, 6.86, -2.80)
- `berth_4` at (-47.50, -6.86, -2.80)
- `berth_5` at (-41.61, -23.02, -2.80)
- `berth_6` at (-40.74, -24.53, -2.80)
- `berth_7` at (-29.69, -37.70, -2.80)
- `dock_0` at (0.00, 0.00, -1.90)

### Lit faces (the only glow)
- `lamp_y`: 174 faces, e.g. (0.0,41.2) (-0.2,41.0) (0.0,41.0) (0.0,41.0) (0.2,41.0) (0.0,40.8) (-14.0,38.7) (14.0,38.7) (-14.2,38.5) (-14.0,38.5) ...
- `station_window`: 144 faces, e.g. (-3.1,40.5) (3.1,40.5) (-6.2,39.9) (6.2,39.9) (7.8,39.6) (-11.0,39.1) (11.0,39.1) (-16.7,37.0) (16.7,37.0) (18.1,36.2) ...
- `lamp_b`: 120 faces, e.g. (-32.1,38.0) (-31.9,38.0) (-32.0,37.9) (-32.0,37.9) (-32.1,37.8) (-31.9,37.8) (-29.2,35.6) (-29.0,35.6) (-29.1,35.5) (-29.1,35.5) ...
- `lamp_r`: 48 faces, e.g. (0.0,71.9) (-0.2,71.7) (0.0,71.7) (0.0,71.7) (0.2,71.7) (0.0,71.5) (0.0,60.9) (-0.2,60.7) (0.0,60.7) (0.0,60.7) ...
- `glass_dark`: 13 faces, e.g. (22.1,4.7) (24.7,4.7) (19.9,3.5) (26.9,3.5) (18.7,1.3) (28.1,1.3) (23.4,-0.0) (18.7,-1.3) (28.1,-1.3) (19.9,-3.5) ...
- `lamp_g`: 6 faces, e.g. (-40.4,7.3) (-40.6,7.1) (-40.4,7.1) (-40.4,7.1) (-40.2,7.1) (-40.4,6.9)
- `core_glow`: 4 faces, e.g. (0.0,26.0) (0.0,18.0) (-0.0,-18.0) (-0.0,-26.0)
<!-- measured:end -->
