---
id: piece_ore
name: Piece Ore
family: rocks
code: art/rocks.py
---
## Job
What flies to the ship when a rock breaks.

## Look
A single crystal shard, 0.3 cell, in the `vein` colour.

## Never
Anything bigger than 0.4 cell.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.21 x 0.21 x 0.28 cells (across x along x height); lowest z -0.12, highest z 0.16.
- Triangles: 8.
- Materials by surface area: `vein` 100%.
- Anchors: none.
### Top view (front = top row, one character = 0.05 x 0.05 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.12 up in steps of 0.03.
```
3..3
..9.
....
3..3
```
Paint map of what is seen from above:
```
..a.
a..a
....
..a.
```
Key: `a` = `vein`.

### Lit faces (the only glow)
- `vein`: 8 faces, e.g. (0.0,0.1) (0.0,0.1) (-0.1,0.0) (-0.1,0.0) (0.1,0.0) (0.1,0.0) (0.0,-0.1) (0.0,-0.1)
<!-- measured:end -->
