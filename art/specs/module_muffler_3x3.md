---
id: module_muffler_3x3
name: Muffler
family: gear
code: art/gear.py
---
## Job
An Umbra silencer: it swallows the sound of your engines, so those who hunt by ear notice you later. Seen on the Fit screen from nearly straight above, in the shop on its pedestal, and as a small picture in the module list. It is a stair of five cells, which no other module is.

## Look
The shared skid of every module (a plate with its sides and edge in the category's colour, dark locks, the desk with the four large level lamps), cut to the stair. A flared horn at the upper left takes the sound in, with a broad ring of light in its mouth. From it one thick body winds down the stair through three swollen chambers, each wrapped in pale folds like a throat that closes. A ring of light lies between the chambers, each thinner than the one before; the last chamber has none, and the tail ends in folded lids, shut tight. The opposite of the Echo Dish: that one opens, this one closes.

## Never
A straight metal exhaust pipe. Light at the tail. Three chambers of one size. Hexagon sockets on the grown part. More than 0.65 cell tall. More than 800 triangles.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.94 x 2.94 x 0.55 cells (across x along x height); lowest z 0, highest z 0.55.
- Triangles: 792.
- Materials by surface area: `mod_boost` 37%, `deck_plate` 28%, `umbra_3` 13%, `umbra_2` 12%, `umbra_1` 7%, `umbra_glow` 1%, `metal_mid` 1%, `metal_black` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.25 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
0980........
9559........
9559........
098.........
0775.0.0....
5787665.....
05777760....
0.40566.....
.....664...0
....06764430
.....4664431
....0.000222
```
Paint map of what is seen from above:
```
bcdb........
dedd........
dddc........
cee.........
.bb..c.g....
.bbbbb......
.bdbbabc....
g.c..bb.....
.....bb..c.g
....cbbbddde
......bbdddc
....g...cjgi
```
Key: `a` = `deck_plate`, `b` = `umbra_3`, `c` = `mod_boost`, `d` = `umbra_2`, `e` = `umbra_1`, `g` = `metal_black`, `i` = `level_4`, `j` = `level_1`.

### Lit faces (the only glow)
- `umbra_glow`: 27 faces, e.g. (-1.1,1.2) (-0.9,1.2) (-1.2,1.1) (-1.2,1.1) (-0.8,1.1) (-0.8,1.1) (-1.2,0.9) (-1.2,0.9) (-0.8,0.9) (-0.8,0.9) ...
- `level_1`: 1 faces, e.g. (0.9,-1.4)
- `level_2`: 1 faces, e.g. (1.0,-1.4)
- `level_3`: 1 faces, e.g. (1.2,-1.4)
- `level_4`: 1 faces, e.g. (1.3,-1.4)
<!-- measured:end -->
