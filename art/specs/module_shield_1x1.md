---
id: module_shield_1x1
name: Shield M1
family: gear
code: art/gear.py
---
## Job
Takes hits first and recharges itself. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a gunmetal plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top), a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.3 x 0.1 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: a round dome with three arms. A low emitter dome (0.58 across, top at 0.44) in the middle: nine `mod_defense` blue facets, a pale steel crown, a small glowing cap and a thin seam of light round its foot (both `shield_glow`). Three capacitor pylons (0.12 x 0.1, 0.46 tall, blue tops) at 120 degrees, one at the back and two at the front sides, each with a dark arm to the dome.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.5 cells (across x along x height); lowest z 0, highest z 0.5.
- Triangles: 276.
- Materials by surface area: `metal_dark` 38%, `deck_plate` 18%, `metal_mid` 15%, `mod_defense` 14%, `shield_glow` 12%, `metal_light` 2%, `metal_black` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
00...99...00
00...99...00
...1..4..1..
....466.4...
.11.6..6....
..4.677.641.
...6677.6...
..94666649..
9.9.4....9.9
.9..1.41..9.
22220..1..00
22220.....00
```
Paint map of what is seen from above:
```
f..........f
......d.....
......b.....
.....d.d....
...d.ee.d...
....e.be....
...deeaed...
...bdee.b...
.d...d.d..d.
............
............
.gfj.......f
```
Key: `a` = `deck_plate`, `b` = `metal_dark`, `d` = `mod_defense`, `e` = `metal_light`, `f` = `metal_black`, `g` = `level_1`, `j` = `level_4`.

### Lit faces (the only glow)
- `shield_glow`: 12 faces, e.g. (-0.1,0.3) (0.1,0.3) (-0.2,0.2) (0.3,0.1) (-0.3,-0.0) (0.0,0.0) (0.0,0.0) (0.0,-0.0) (0.3,-0.1) (-0.2,-0.2) ...
- `level_1`: 1 faces, e.g. (-0.4,-0.4)
- `level_2`: 1 faces, e.g. (-0.3,-0.4)
- `level_3`: 1 faces, e.g. (-0.3,-0.4)
- `level_4`: 1 faces, e.g. (-0.2,-0.4)
<!-- measured:end -->
