---
id: fold_scout
name: Fold Scout
family: races
code: art/race_fold.py
---
## Job
The smallest Fold ship: a folded paper dart.

## Look in one line
A sharp V-folded dart: two flat planes meeting at a crease down the middle, the crease lit.

## Size
About 4 cells long, 1.8 wide, 0.6 high. About 60 triangles.

## Layout
1. **Wings:** two flat triangles meeting along the centre crease: nose (0, 2.0, 0), tail (0, -2.0, 0), edge points (+-0.9, -2.0, 0.55); the crease is the lowest line.
2. **Keel:** a small vertical triangle under the crease: (0, 1.2, 0), (0, -1.6, 0), (0, -1.6, -0.4).
3. **Crease light:** a thin glowing bar along the centre crease, 0.04 wide.

## Colour and light
Wings `fold_2` (left) and `fold_3` (right), keel `fold_1`; the only light is `fold_glow` on the crease.

## Anchors
`laser` at the nose (0, 2.0, 0.05); `engine` at the tail (0, -2.0, 0.1).

## Never
Curves: every face is a flat triangle or quad and every edge is a crease.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.8 x 4 x 0.95 cells (across x along x height); lowest z -0.4, highest z 0.55.
- Triangles: 16.
- Materials by surface area: `fold_2` 54%, `fold_3` 27%, `fold_glow` 12%, `fold_1` 8%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.36 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.11.
```
..4..
.....
..3..
.....
.....
.....
.....
.....
.....
.....
.....
9.4.9
```
Paint map of what is seen from above:
```
.....
.....
.....
.....
.....
..b..
.....
.....
.a...
.....
.....
.....
```
Key: `a` = `fold_2`, `b` = `fold_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -2.00, 0.10)
- `laser_0` at (0.00, 2.00, 0.05)

### Lit faces (the only glow)
- `fold_glow`: 6 faces, e.g. (0.0,2.0) (-0.0,0.0) (0.0,0.0) (0.0,0.0) (0.0,0.0) (0.0,-2.0)
<!-- measured:end -->
