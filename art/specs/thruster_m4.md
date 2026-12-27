---
id: thruster_m4
name: Thruster M4
family: gear
code: art/gear.py
---
## Job
The inside of a mark 4 engine, placed in Fit behind the grid.

## Look
The ring drive: a lying ring of eight copper coils round a glowing core, its duct and pipes to the stern wall.

## Never
A gap between the engine and the stern wall.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.84 x 1.28 x 0.39 cells (across x along x height); lowest z 0, highest z 0.39.
- Triangles: 368.
- Materials by surface area: `metal_dark` 40%, `metal_mid` 16%, `lab_copper` 16%, `deck_plate` 14%, `metal_light` 5%, `mod_power` 4%, `mod_engine` 2%, `engine_glow` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.1 x 0.11 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.04.
```
23666630
326666.3
66455466
66599566
66.99.66
66455466
3.6666.3
.366663.
0......0
33....33
33....33
20344302
```
Paint map of what is seen from above:
```
i.......
k.d.bd..
.b..g.b.
..g.eg..
..g.ag..
.b..g.b.
..d.bd..
........
........
..e.fe..
.h....h.
....c...
```
Key: `a` = `deck_plate`, `b` = `metal_mid`, `c` = `metal_dark`, `d` = `lab_copper`, `e` = `metal_light`, `f` = `mod_engine`, `g` = `engine_glow`, `h` = `mod_power`, `i` = `metal_black`, `k` = `level_2`.

### Lit faces (the only glow)
- `engine_glow`: 14 faces, e.g. (0.0,0.2) (-0.1,0.1) (-0.0,0.1) (0.0,0.1) (0.0,0.1) (0.0,0.1) (0.0,0.1) (0.1,0.1) (-0.1,-0.0) (-0.0,0.0) ...
- `level_1`: 1 faces, e.g. (-0.3,0.3)
- `level_2`: 1 faces, e.g. (-0.3,0.4)
- `level_3`: 1 faces, e.g. (-0.3,0.4)
- `level_4`: 1 faces, e.g. (-0.3,0.5)
<!-- measured:end -->
