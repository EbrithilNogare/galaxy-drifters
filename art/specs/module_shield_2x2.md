---
id: module_shield_2x2
name: Shield M3
family: gear
code: art/gear.py
---
## Job
Takes hits first and recharges itself. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a gunmetal plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top), a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.3 x 0.1 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: a round dome with three arms. One projector dome 1.2 cells across (twelve blue facets, steel crown, glowing cap, seam of light at its foot) on a stepped foot 1.6 across. Three large pylons (0.2 x 0.17, 0.56 tall, blue tops, two pale cooling fins each) with dark arms to the dome. A capacitor can in each back corner. Along the front a service walkway with a hazard-yellow handrail on three posts.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.94 x 1.94 x 0.6 cells (across x along x height); lowest z 0, highest z 0.6.
- Triangles: 720.
- Materials by surface area: `metal_dark` 39%, `deck_plate` 17%, `metal_mid` 13%, `mod_defense` 12%, `shield_glow` 12%, `metal_light` 7%, `metal` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
77...99...77
77..2992..77
..2.2552.2..
...5.77.5...
.22.7..7.22.
..5.7887.5..
.2567887652.
696677776696
9.95....59.9
.91.2552.19.
....2..2..1.
22..3..2..30
```
Paint map of what is seen from above:
```
ff...fd...ff
fd....e...df
...e..b.e...
..e.d.dd.e..
...d.ff.d...
.e.dfcafd.e.
....f..f....
.f.d.ff.d.f.
.de.d.dd.ed.
...e....e...
......e.....
jh..b..g..bh
```
Key: `a` = `deck_plate`, `b` = `metal_dark`, `c` = `shield_glow`, `d` = `mod_defense`, `e` = `metal_mid`, `f` = `metal_light`, `g` = `metal`, `h` = `metal_black`, `j` = `level_1`.

### Lit faces (the only glow)
- `shield_glow`: 15 faces, e.g. (-0.3,0.6) (0.0,0.6) (0.3,0.6) (-0.5,0.3) (0.5,0.3) (-0.6,0.0) (-0.0,0.0) (0.0,0.0) (0.0,0.0) (0.6,0.0) ...
- `level_1`: 1 faces, e.g. (-0.9,-0.9)
- `level_2`: 1 faces, e.g. (-0.8,-0.9)
- `level_3`: 1 faces, e.g. (-0.8,-0.9)
- `level_4`: 1 faces, e.g. (-0.7,-0.9)
<!-- measured:end -->
