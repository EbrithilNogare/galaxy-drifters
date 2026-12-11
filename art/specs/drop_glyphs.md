---
id: drop_glyphs
name: Drop Glyphs
family: loot
code: art/loot.py
---
## Job
What an alien leaves behind.

## Look
A tablet of nested squares, 0.4 cell, in the species accent glow.

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.4 x 0.4 x 0.17 cells (across x along x height); lowest z -0.05, highest z 0.12.
- Triangles: 48.
- Materials by surface area: `tesk_1` 65%, `tesk_2` 24%, `tesk_3` 9%, `tesk_glow` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.05 x 0.05 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.05 up in steps of 0.02.
```
....5...
....6...
....8...
56899865
....9...
....8...
....6...
....5...
```
Paint map of what is seen from above:
```
........
........
........
....a...
........
........
........
........
```
Key: `a` = `tesk_1`.

### Lit faces (the only glow)
- `tesk_glow`: 6 faces, e.g. (-0.0,0.0) (-0.0,-0.0) (0.0,0.0) (0.0,0.0) (0.0,0.0) (0.0,-0.0)
<!-- measured:end -->
