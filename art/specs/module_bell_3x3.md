---
id: module_bell_3x3
name: Bell
family: gear
code: art/gear.py
---
## Job
An Umbra weapon without a shot: ring it, and the engines of enemies near you go dead for a moment. Seen on the Fit screen from nearly straight above, in the shop on its pedestal, and as a small picture in the module list. It is a corner of five cells, which no other module is.

## Look
The shared skid of every module (gunmetal plate, dark locks, the desk with the four level lamps), cut to the corner. In the corner stands the bell: a tall dome in pleats that flares to a scalloped skirt, pale seams from its crown to its hem, one ring of light under the crown. Up the one leg lies a sinewy arm: a thick coiled root at the far end, two joints, and a heavy pale hammer drawn back a hand's breadth from the bell. Along the other leg the sound runs out: a flat horn that widens to the end of the plate, with three arcs of light across it, each longer than the one before.

## Never
A church bell of metal, a yoke or a rope. A cup that opens upward (that is the Muffler). A fan of ribs (that is the Echo Dish). Hexagon sockets on the grown part. More than 0.65 cell tall. More than 800 triangles.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.94 x 2.94 x 0.6 cells (across x along x height); lowest z 0, highest z 0.6.
- Triangles: 792.
- Materials by surface area: `metal_dark` 34%, `deck_plate` 30%, `umbra_3` 14%, `umbra_2` 12%, `umbra_1` 8%, `umbra_glow` 1%, `metal_mid` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.25 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
4664........
4664........
4550........
.44.........
.54.........
............
.87.........
.77.........
1331...0.233
59932..3.444
59932..3.444
15510.22.233
```
Paint map of what is seen from above:
```
fccf........
.cc.........
.dd.........
.bb.........
.cc.........
.bb.........
.cc..a......
.cc.........
.bb........f
bccbb.bebec.
bccbb.bebec.
fbb...fk..cf
```
Key: `a` = `deck_plate`, `b` = `umbra_2`, `c` = `umbra_3`, `d` = `umbra_1`, `e` = `umbra_glow`, `f` = `metal_black`, `k` = `level_4`.

### Lit faces (the only glow)
- `umbra_glow`: 32 faces, e.g. (-1.0,-0.4) (0.9,-0.6) (0.3,-0.7) (-1.1,-0.8) (-1.0,-0.8) (-1.0,-0.8) (-0.9,-0.8) (-0.3,-0.8) (0.3,-0.8) (0.9,-0.8) ...
- `level_1`: 1 faces, e.g. (0.1,-1.4)
- `level_2`: 1 faces, e.g. (0.2,-1.4)
- `level_3`: 1 faces, e.g. (0.2,-1.4)
- `level_4`: 1 faces, e.g. (0.3,-1.4)
<!-- measured:end -->
