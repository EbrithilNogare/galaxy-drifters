---
id: module_generator_2x2
name: Module Generator 2X2
family: gear
code: art/gear.py
---
## Job
Seen only on the fit screen, inside the ship.

## Look
A generator on a square base plate of its cells; the machine wears its category colour (`mod_<category>`), the frame is gunmetal; 4 small lamps at the front edge show the level (`level_1`..`level_4`). Machine: an upright hexagonal reactor drum with radiator fins, an amber core (`mod_power_glow`). A bigger mark is the same machine with more of it, not scaled up.

## Never
More than 0.69 cell tall (it must fit under the deck above).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.94 x 1.94 x 0.67 cells (across x along x height); lowest z 0, highest z 0.67.
- Triangles: 760.
- Materials by surface area: `metal_dark` 50%, `metal_mid` 17%, `deck_plate` 14%, `mod_power` 13%, `metal_light` 5%, `mod_power_glow` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
01..1..1..10
778877778877
789987789987
779977779977
1.88.11.88.1
.1..1..1..1.
.1..1..1..1.
1.88.11.88.1
779977779977
789987789987
778877778877
111.1..1..10
```
Paint map of what is seen from above:
```
............
..c......c..
eca.c..c.ace
cc..c..c..cc
..c......c..
......b.....
............
..c......c..
ec..c..c..ce
cca.c..c.acc
..c......c..
fh..........
```
Key: `a` = `metal_dark`, `b` = `deck_plate`, `c` = `metal_mid`, `e` = `metal_light`, `f` = `level_1`, `h` = `level_3`.

### Lit faces (the only glow)
- `mod_power_glow`: 32 faces, e.g. (-0.5,0.6) (0.5,0.6) (-0.6,0.5) (-0.6,0.5) (-0.5,0.5) (-0.5,0.5) (-0.4,0.5) (-0.4,0.5) (0.4,0.5) (0.4,0.5) ...
- `level_1`: 6 faces, e.g. (-0.9,-0.9) (-0.9,-0.9) (-0.9,-0.9) (-0.9,-0.9) (-0.9,-0.9) (-0.9,-1.0)
- `level_2`: 6 faces, e.g. (-0.8,-0.9) (-0.8,-0.9) (-0.8,-0.9) (-0.8,-0.9) (-0.8,-0.9) (-0.8,-1.0)
- `level_3`: 6 faces, e.g. (-0.8,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.7,-1.0)
- `level_4`: 6 faces, e.g. (-0.7,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.6,-0.9) (-0.7,-1.0)
<!-- measured:end -->
