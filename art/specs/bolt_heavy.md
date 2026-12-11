---
id: bolt_heavy
name: Bolt Heavy
family: gear
code: art/gear.py
---
## Job
A shot in flight.

## Look
A long thin hexagonal prism of pure glow (`laser_glow`, the game sets the side colour); 1.6 cells long and thicker.

## Never
Any other colour than `laser_glow`.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.17 x 1.6 x 0.17 cells (across x along x height); lowest z -0.09, highest z 0.09.
- Triangles: 24.
- Materials by surface area: `laser_glow` 100%.
- Anchors: none.
### Top view (front = top row, one character = 0.17 x 0.13 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.09 up in steps of 0.02.
```
4
.
9
.
.
.
.
.
.
.
9
4
```
Paint map of what is seen from above:
```
.
a
.
.
.
.
a
.
.
.
a
.
```
Key: `a` = `laser_glow`.

### Lit faces (the only glow)
- `laser_glow`: 18 faces, e.g. (-0.1,0.6) (-0.0,0.6) (-0.0,0.6) (0.0,0.6) (0.0,0.6) (0.1,0.6) (-0.1,-0.0) (-0.1,-0.0) (-0.0,-0.0) (0.0,-0.0) ...
<!-- measured:end -->
