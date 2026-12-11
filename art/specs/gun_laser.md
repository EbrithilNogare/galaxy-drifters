---
id: gun_laser
name: Gun Laser
family: gear
code: art/gear.py
---
## Job
A gun on a ship slot, seen all the time.

## Look
The twin cannon of the ship recipe on a hexagonal mount that turns 360 degrees.

## Never
Reaching further than 1.2 cells from its origin (the ship swing check).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.6 x 1.46 x 0.22 cells (across x along x height); lowest z 0, highest z 0.22.
- Triangles: 36.
- Materials by surface area: `metal_mid` 54%, `metal_dark` 46%.
- Anchors: none.
### Top view (front = top row, one character = 0.12 x 0.12 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.02.
```
.757.
.....
.....
.....
.....
.....
.....
.0.0.
.9.9.
97579
.....
.9.9.
```
Paint map of what is seen from above:
```
.....
.....
.....
.....
.a.a.
.....
.....
.....
.....
..a..
.....
.....
```
Key: `a` = `metal_mid`.

### Lit faces (the only glow)
- `laser_glow`: 2 faces, e.g. (-0.1,1.2) (0.1,1.2)
<!-- measured:end -->
