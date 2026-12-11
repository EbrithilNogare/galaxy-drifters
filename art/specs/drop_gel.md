---
id: drop_gel
name: Drop Gel
family: loot
code: art/loot.py
---
## Job
What an alien leaves behind.

## Look
A blob in a membrane, 0.4 cell, in the species accent glow.

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.27 x 0.28 x 0.26 cells (across x along x height); lowest z -0.1, highest z 0.15.
- Triangles: 40.
- Materials by surface area: `oolm_3` 60%, `oolm_glow` 21%, `oolm_2` 19%.
- Anchors: none.
### Top view (front = top row, one character = 0.05 x 0.05 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.10 up in steps of 0.03.
```
52571
.7.5.
259.7
.757.
5...2
.1.5.
```
Paint map of what is seen from above:
```
.....
.aba.
a.bb.
...a.
.a...
.....
```
Key: `a` = `oolm_3`, `b` = `oolm_glow`.

### Lit faces (the only glow)
- `oolm_glow`: 20 faces, e.g. (-0.0,0.1) (0.0,0.1) (0.0,0.1) (0.0,0.1) (0.0,0.1) (0.1,0.1) (-0.0,0.0) (-0.0,-0.0) (-0.0,0.0) (0.0,-0.0) ...
<!-- measured:end -->
