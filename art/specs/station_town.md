---
id: station_town
name: Adit Station (the Miners' Town)
family: stations
code: art/stations.py -> town()
source: the user's pick (2026-12-22, #293) out of the five designs drawn for Rime Station (#352)
---
## Job
The harbour of the Shallows, a safe, poor and old mining system. Families of miners live here, and the iron and cobalt they dig out of The Workings is crushed and shipped from the yard. 60 people live here.

## Look in one line
A round street with small homes on both sides of it, a roof of solar panels all round outside, and in the middle the landing deck beside a yard with open bins of orange and blue ore.

## Size
147 cells across (the street's corners at radius 50, the solar roof out to 73.5). Built at real size (1 cell = 7.27 m). Top at z = TOP (-1.5): nothing is higher, ships fly over it.

## Layout (cells from the centre; side k of 28 is centred at 12.86 k deg, counter-clockwise from +x; the game shows a model turned half round, so there the gate faces north, where the player comes from)
1. **Deck** (the dock): a hexagon of radius 9.6, top 0.4 below TOP. Anchor `dock` in its middle. Three tunnels lead to the street at 19, 148 and 328 deg.
2. **Street**: a tunnel ring of 28 sides with a round joint at every corner. Side 20 is the gate: open through street and roof, a green lamp on one side and a red one on the other.
3. **Homes**, each joined to the street by a short passage: outside on every side but the ones below, inside on 5, 6, 8, 15 and 27.
4. **Ore yard** at 90 deg: four open bins (three of iron, one of cobalt), a yellow cart on a gantry over them, ten containers, a belt with a few lumps on it into the **crusher hall** (inside, 7). A truss ties it to the deck.
5. **What makes it a town**: the town hall with one long skylight (inside, 14), a ball court under glass (inside, 0), gardens under glass with a path (outside, 0, 6, 14, 25).
6. **Work rooms**: the control room beside the gate (inside, 22), a pair of water and air tanks (inside, 13 and 21).
7. **Docking stations** on 3, 10, 17 and 24, pointing inward, radiators behind them; the sides next to them are empty inside, so nothing is in a docking ship's way. Anchor `berth` beyond each collar (8 in all).
8. **Solar roof**: two rows of panels on a hoop, tied to the street by a truss at every second corner. Five panels were swapped for plain dark ones.

## Who lives there
24 miners, 6 at the crusher and in the yard, 5 dock crew, 4 mechanics, 3 traders, 3 cooks, 2 teachers, 2 medics, 11 children. Everybody reaches every room through the street without a suit.

## Colour and light
The Hoop's Night colours (`station_hoop.md`): dark walls, roofs one step lighter, lit windows. The ore and the containers are the only strong colours.

## Never
A pale wall, a ship or hull, a second gate, a room the street does not reach, copper (the Shallows has none), anything in the way in, anything above TOP.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 147 x 147 x 2.78 cells (across x along x height); lowest z -4.3, highest z -1.52.
- Triangles: 18154.
- Materials by surface area: `station_dark` 30%, `metal_black` 24%, `solar_dark` 16%, `hull_dark` 10%, `station_hull` 8%, `metal_dark` 4%, `window_glass` 3%, `runway` 2%.
- Anchors: berth x8, dock x1.
### Top view (front = top row, one character = 12.25 x 12.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.30 up in steps of 0.31.
```
..66666666..
.6677997766.
667998899666
679986779976
679886768976
698.88888896
698..788.896
6798...88976
6699..789976
667998899766
.6676997766.
..66666666..
```
Paint map of what is seen from above:
```
...aa.aaa...
..aebcbbae..
.agddbbbbga.
aabccgfscdaa
ebdddkescdba
ahb.dcdddgha
.cb..odd.bc.
abdc...dddba
aadc..pcchea
.agbdbcddga.
..aabcbbaa..
...a..aae...
```
Key: `a` = `solar_dark`, `b` = `station_hull`, `c` = `station_dark`, `d` = `hull_dark`, `e` = `metal_black`, `f` = `runway`, `g` = `metal_dark`, `h` = `lab_leaf`, `k` = `mod_laser`, `o` = `hazard`, `p` = `glass_dark`, `s` = `lamp_y`.

### Anchors (x, y, z in cells)
- `berth_0` at (-20.02, 38.90, -2.80)
- `berth_1` at (28.18, 33.47, -2.80)
- `berth_2` at (-33.47, 28.18, -2.80)
- `berth_3` at (38.90, 20.02, -2.80)
- `berth_4` at (-38.90, -20.02, -2.80)
- `berth_5` at (33.47, -28.18, -2.80)
- `berth_6` at (-28.18, -33.47, -2.80)
- `berth_7` at (20.02, -38.90, -2.80)
- `dock_0` at (-0.00, 0.00, -1.90)

### Lit faces (the only glow)
- `lamp_y`: 252 faces, e.g. (-5.6,49.9) (5.6,49.9) (-5.8,49.7) (-5.6,49.7) (-5.6,49.7) (-5.4,49.7) (5.4,49.7) (5.6,49.7) (5.6,49.7) (5.8,49.7) ...
- `station_window`: 234 faces, e.g. (-3.9,57.6) (0.0,57.6) (3.9,57.6) (-9.1,57.0) (-12.8,56.2) (-21.5,53.6) (21.5,53.6) (-3.5,52.6) (0.0,52.6) (3.5,52.6) ...
- `lamp_b`: 120 faces, e.g. (-22.3,39.7) (-22.1,39.7) (-22.2,39.6) (-22.2,39.6) (-22.3,39.5) (-22.1,39.5) (-30.9,38.8) (-30.6,38.7) (-30.8,38.6) (-30.8,38.6) ...
- `glass_dark`: 13 faces, e.g. (9.4,-35.6) (7.0,-36.2) (11.9,-36.4) (5.1,-37.9) (13.6,-38.3) (4.3,-40.4) (9.3,-40.6) (14.2,-40.7) (4.9,-42.9) (13.4,-43.2) ...
- `lamp_r`: 12 faces, e.g. (9.2,-40.3) (9.5,-40.5) (9.0,-40.6) (9.3,-40.6) (9.3,-40.6) (9.3,-40.8) (-5.6,-49.5) (-5.8,-49.7) (-5.6,-49.7) (-5.6,-49.7) ...
- `lamp_g`: 6 faces, e.g. (-16.5,-47.0) (-16.7,-47.2) (-16.5,-47.2) (-16.5,-47.2) (-16.3,-47.2) (-16.5,-47.4)
<!-- measured:end -->
