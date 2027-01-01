---
id: thruster_m4
name: Thruster M4
family: gear
code: art/gear.py
---
## Job
The inside of a mark 4 engine, placed in Fit behind the grid.

## Look
The ring drive: a lying ring of eight copper coils round a glowing core, its duct and pipes to the stern wall. The duct carries the four level lamps.

## Never
A gap between the engine and the stern wall.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.84 x 1.25 x 0.39 cells (across x along x height); lowest z 0, highest z 0.39.
- Triangles: 372.
- Materials by surface area: `mod_engine` 26%, `metal_dark` 23%, `lab_copper` 16%, `deck_plate` 14%, `metal_mid` 10%, `metal_light` 5%, `mod_power` 4%, `metal_black` 2%.
- Anchors: none.
### Top view (front = top row, one character = 0.1 x 0.1 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.04.
```
13666631
6.6666.6
66.55.66
46599564
66.99.66
66455466
.366663.
..3663..
1..44..1
33.44.33
33.44.33
20344302
```
Paint map of what is seen from above:
```
b.e.be.b
....c...
.c..h.c.
..h.fh..
bch.ahcb
....h...
..e.ce..
........
b...b..b
..f.gf..
.i..l.i.
....d...
```
Key: `a` = `deck_plate`, `b` = `mod_engine`, `c` = `metal_mid`, `d` = `metal_dark`, `e` = `lab_copper`, `f` = `metal_light`, `g` = `metal_black`, `h` = `engine_glow`, `i` = `mod_power`, `l` = `level_2`.

### Lit faces (the only glow)
- `engine_glow`: 14 faces, e.g. (0.0,0.2) (-0.1,0.1) (-0.0,0.1) (0.0,0.1) (0.0,0.1) (0.0,0.1) (0.0,0.1) (0.1,0.1) (-0.1,-0.0) (-0.0,0.0) ...
- `level_1`: 1 faces, e.g. (0.0,-0.7)
- `level_2`: 1 faces, e.g. (0.0,-0.6)
- `level_3`: 1 faces, e.g. (0.0,-0.5)
- `level_4`: 1 faces, e.g. (0.0,-0.4)
<!-- measured:end -->
