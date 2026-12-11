---
id: gun_heavy
name: Gun Heavy
family: gear
code: art/gear.py
---
## Job
A gun on a ship slot, seen all the time.

## Look
The same housing, taller, one thick barrel with cooling rings, a radiator box at the back.

## Never
Reaching further than 1.2 cells from its origin (the ship swing check).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.6 x 1.48 x 0.3 cells (across x along x height); lowest z 0, highest z 0.3.
- Triangles: 172.
- Materials by surface area: `metal_dark` 52%, `metal_mid` 41%, `metal_light` 6%, `laser_glow` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.12 x 0.12 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.03.
```
.574.
.....
.687.
.....
.687.
.687.
.687.
.989.
.....
9...9
.888.
.989.
```
Paint map of what is seen from above:
```
.....
.....
.cc..
..a..
.cc..
.....
.cc..
..a..
.....
..a..
.....
.bbb.
```
Key: `a` = `metal_mid`, `b` = `metal_light`, `c` = `metal_dark`.

### Lit faces (the only glow)
- `laser_glow`: 1 faces, e.g. (-0.0,1.2)
<!-- measured:end -->
