---
id: module_budding_2x3
name: Budding Bot
family: gear
code: art/gear.py
---
## Job
An Oolm that grows small repair bots off itself: it mends the hull slowly, even in a fight. Seen on the Fit screen from nearly straight above, in the shop on its pedestal, and as a small picture in the module list. It is an L of four cells, which no human module is.

## Look
The shared skid of every module (a plate with its sides and edge in the category's colour, dark locks, the desk with the four large level lamps), cut to the L. In the corner sits the mother, a dark moss bell with thin pale ribs and a dim core. Up the column her cord carries buds, each smaller than the last, with beads of light between them. To the right one bud has nearly come loose: a thin glowing neck still ties it to her, and it stands on feelers of its own.

## Never
Buds of one size or in a straight line. Wheels, arms or tools of metal. A second glow colour. More than 0.65 cell tall. More than 800 triangles.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.94 x 2.94 x 0.5 cells (across x along x height); lowest z 0, highest z 0.5.
- Triangles: 792.
- Materials by surface area: `mod_boost` 33%, `deck_plate` 25%, `oolm_1` 23%, `oolm_2` 12%, `oolm_3` 3%, `oolm_glow` 2%, `metal_mid` 1%, `metal_black` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.24 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
1222....
3322....
234.....
254.....
2531....
2342....
3661....
255.....
244113.1
49944683
49955784
44441351
```
Paint map of what is seen from above:
```
fcfk....
bb......
.dg.....
.bb.....
dbdc....
c.bd....
.bba....
dbb.....
d....c.f
bbb..bbe
bbbdgbbc
fbb.c..f
```
Key: `a` = `deck_plate`, `b` = `oolm_1`, `c` = `mod_boost`, `d` = `oolm_2`, `e` = `oolm_3`, `f` = `metal_black`, `g` = `oolm_glow`, `k` = `level_4`.

### Lit faces (the only glow)
- `oolm_glow`: 60 faces, e.g. (-0.7,1.1) (-0.7,1.1) (-0.7,1.1) (-0.7,1.0) (-0.7,1.0) (-0.7,1.0) (-0.7,1.0) (-0.5,0.8) (-0.5,0.8) (-0.5,0.8) ...
- `level_1`: 1 faces, e.g. (-0.5,1.2)
- `level_2`: 1 faces, e.g. (-0.4,1.2)
- `level_3`: 1 faces, e.g. (-0.3,1.2)
- `level_4`: 1 faces, e.g. (-0.2,1.2)
<!-- measured:end -->
