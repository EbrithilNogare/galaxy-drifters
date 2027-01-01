---
id: module_lightless_3x2
name: Lightless Drive
family: gear
code: art/gear.py
---
## Job
An Oolm organ that drinks the ship's light: enemies see you from half as far. Seen on the Fit screen from nearly straight above, in the shop on its pedestal, and as a small picture in the module list. It is a Z of four cells, which no human module is.

## Look
The shared skid of every module (a plate with its sides and edge in the category's colour, dark locks, the desk with the four large level lamps), cut to the Z. Over the two middle cells sits one great dark bell, and dark petals fold shut over its light, so only thin slits of it show. On each arm a small moss bell with thin pale ribs and a dim core drinks through a fleshy cord with beads of light. Frills and tails trail off.

## Never
An open bright light. Metal parts that turn. Hexagon sockets on the grown part. More than 0.65 cell tall. More than 800 triangles.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.94 x 1.94 x 0.62 cells (across x along x height); lowest z 0, highest z 0.62.
- Triangles: 778.
- Materials by surface area: `mod_boost` 31%, `oolm_1` 28%, `deck_plate` 23%, `oolm_2` 11%, `oolm_glow` 3%, `oolm_3` 2%, `metal_mid` 1%, `metal_black` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.25 x 0.24 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
122..220....
2442.42.....
24427477....
111469971...
....7997.111
....47732442
.....21.2440
....022..021
```
Paint map of what is seen from above:
```
gc.d..bf....
dbbb..b.....
cbb.bbbd....
gfd.beab....
....cbbc.dcg
....dbcb.bbg
.....b..bbbd
....fb..dcbg
```
Key: `a` = `deck_plate`, `b` = `oolm_1`, `c` = `oolm_2`, `d` = `mod_boost`, `e` = `oolm_glow`, `f` = `metal_black`, `g` = `oolm_3`.

### Lit faces (the only glow)
- `oolm_glow`: 48 faces, e.g. (-0.6,0.6) (-0.6,0.6) (-0.6,0.6) (-0.6,0.6) (-0.6,0.6) (-0.6,0.6) (-1.0,0.5) (-1.0,0.5) (-1.0,0.5) (-1.0,0.5) ...
- `level_1`: 1 faces, e.g. (-1.3,0.1)
- `level_2`: 1 faces, e.g. (-1.2,0.1)
- `level_3`: 1 faces, e.g. (-1.1,0.1)
- `level_4`: 1 faces, e.g. (-1.0,0.1)
<!-- measured:end -->
