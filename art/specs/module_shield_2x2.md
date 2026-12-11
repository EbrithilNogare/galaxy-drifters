---
id: module_shield_2x2
name: Module Shield 2X2
family: gear
code: art/gear.py
---
## Job
Seen only on the fit screen, inside the ship.

## Look
A shield on a square base plate of its cells; the machine wears its category colour (`mod_<category>`), the frame is gunmetal; 4 small lamps at the front edge show the level (`level_1`..`level_4`). Machine: a hexagonal emitter dish facing up in a gunmetal frame, a blue core (`shield_glow`). A bigger mark is the same machine with more of it, not scaled up.

## Never
More than 0.69 cell tall (it must fit under the deck above).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.94 x 1.94 x 0.64 cells (across x along x height); lowest z 0, highest z 0.64.
- Triangles: 552.
- Materials by surface area: `metal_dark` 38%, `deck_plate` 19%, `metal_mid` 16%, `mod_defense` 13%, `metal_light` 7%, `metal` 4%, `shield_glow` 4%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
0.22....22.0
06362..62620
.3876..3786.
.6983..6983.
0.6.6..06360
..0......0..
..0......0..
06360..626.0
.3876..3786.
.6983..6983.
026.6..26360
112......2.0
```
Paint map of what is seen from above:
```
............
............
..c......c..
..ff....ff..
............
......a.....
............
............
..f......f..
..cf....fc..
............
gi..........
```
Key: `a` = `deck_plate`, `c` = `mod_defense`, `f` = `metal`, `g` = `level_1`, `i` = `level_3`.

### Lit faces (the only glow)
- `shield_glow`: 32 faces, e.g. (-0.5,0.6) (0.5,0.6) (-0.6,0.5) (-0.6,0.5) (-0.5,0.5) (-0.5,0.5) (-0.4,0.5) (-0.4,0.5) (0.4,0.5) (0.4,0.5) ...
- `level_1`: 6 faces, e.g. (-0.9,-0.9) (-0.9,-0.9) (-0.9,-0.9) (-0.9,-0.9) (-0.9,-0.9) (-0.9,-1.0)
- `level_2`: 6 faces, e.g. (-0.8,-0.9) (-0.8,-0.9) (-0.8,-0.9) (-0.8,-0.9) (-0.8,-0.9) (-0.8,-1.0)
- `level_3`: 6 faces, e.g. (-0.8,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.7,-1.0)
- `level_4`: 6 faces, e.g. (-0.7,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.6,-0.9) (-0.7,-1.0)
<!-- measured:end -->
