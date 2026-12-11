---
id: module_shield_1x2
name: Module Shield 1X2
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

- Size: 0.94 x 1.94 x 0.64 cells (across x along x height); lowest z 0, highest z 0.64.
- Triangles: 320.
- Materials by surface area: `metal_dark` 41%, `deck_plate` 20%, `mod_defense` 14%, `metal_mid` 9%, `metal_light` 7%, `metal` 4%, `shield_glow` 4%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
0.22.0
062620
.3886.
.6983.
0.6.60
..0...
...0..
0626.0
.3886.
.6983.
026.60
112..0
```
Paint map of what is seen from above:
```
......
......
..db..
..ff..
......
...a..
......
......
...f..
..db..
......
ig....
```
Key: `a` = `deck_plate`, `b` = `mod_defense`, `d` = `metal_dark`, `f` = `metal`, `g` = `level_3`, `i` = `level_1`.

### Lit faces (the only glow)
- `shield_glow`: 16 faces, e.g. (0.0,0.6) (-0.1,0.5) (-0.1,0.5) (0.0,0.5) (0.0,0.5) (0.1,0.5) (0.1,0.5) (0.0,0.4) (0.0,-0.4) (-0.1,-0.5) ...
- `level_1`: 6 faces, e.g. (-0.4,-0.9) (-0.4,-0.9) (-0.4,-0.9) (-0.4,-0.9) (-0.4,-0.9) (-0.4,-1.0)
- `level_2`: 6 faces, e.g. (-0.3,-0.9) (-0.3,-0.9) (-0.3,-0.9) (-0.3,-0.9) (-0.3,-0.9) (-0.3,-1.0)
- `level_3`: 6 faces, e.g. (-0.3,-0.9) (-0.2,-0.9) (-0.2,-0.9) (-0.2,-0.9) (-0.2,-0.9) (-0.2,-1.0)
- `level_4`: 6 faces, e.g. (-0.2,-0.9) (-0.2,-0.9) (-0.2,-0.9) (-0.2,-0.9) (-0.1,-0.9) (-0.2,-1.0)
<!-- measured:end -->
