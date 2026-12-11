---
id: module_cargo_2x2
name: Module Cargo 2X2
family: gear
code: art/gear.py
---
## Job
Seen only on the fit screen, inside the ship.

## Look
A cargo on a square base plate of its cells; the machine wears its category colour (`mod_<category>`), the frame is gunmetal; 4 small lamps at the front edge show the level (`level_1`..`level_4`). Machine: a stack of containers held by a gantry, no glow. A bigger mark is the same machine with more of it, not scaled up.

## Never
More than 0.69 cell tall (it must fit under the deck above).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.94 x 1.94 x 0.68 cells (across x along x height); lowest z 0, highest z 0.68.
- Triangles: 664.
- Materials by surface area: `mod_cargo` 26%, `metal_dark` 23%, `metal_mid` 22%, `deck_plate` 15%, `metal` 12%, `metal_light` 3%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.08.
```
9...8998...9
.77.4..7.74.
.44.4..4.44.
.44.4..4.44.
977.8998.749
9...8998...9
9...8998...9
977.8998.749
.44.4..4.44.
.44.4..4.44.
.77.4..7.74.
911.8998...9
```
Paint map of what is seen from above:
```
f.f..ff..f.f
.e.b....e.b.
.d......d...
.b.e....b.e.
............
f.f..fa..f.f
f.f..ff..f.f
............
.e.b....e.b.
.d......d...
.b.e....b.e.
fif..ff..f.f
```
Key: `a` = `deck_plate`, `b` = `mod_cargo`, `d` = `metal_dark`, `e` = `metal_light`, `f` = `metal`, `i` = `level_3`.

### Lit faces (the only glow)
- `level_1`: 6 faces, e.g. (-0.9,-0.9) (-0.9,-0.9) (-0.9,-0.9) (-0.9,-0.9) (-0.9,-0.9) (-0.9,-1.0)
- `level_2`: 6 faces, e.g. (-0.8,-0.9) (-0.8,-0.9) (-0.8,-0.9) (-0.8,-0.9) (-0.8,-0.9) (-0.8,-1.0)
- `level_3`: 6 faces, e.g. (-0.8,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.7,-1.0)
- `level_4`: 6 faces, e.g. (-0.7,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.7,-0.9) (-0.6,-0.9) (-0.7,-1.0)
<!-- measured:end -->
