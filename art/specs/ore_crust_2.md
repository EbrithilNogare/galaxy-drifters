---
id: ore_crust_2
name: Ore Crackle Crust 2
family: rocks
code: art/rocks.py
---
## Job
The tier 3 ores (Aurelite, Cryonite): the first alien ores; the whole rock should look about to burst.

## Look
A glowing ore core (`vein`, `vein_hot` top) under a skin of rock plates (`rock`, a few `rock_light`, `rock_dark` below) that sit a little off it, so light shows in every gap (the chosen "Crackle crust" look). Flat underside. Size 1 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Plates that touch (no light), a core seen from below, smooth shading, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.07 x 2.02 x 0.88 cells (across x along x height); lowest z -0.17, highest z 0.71.
- Triangles: 288.
- Materials by surface area: `rock` 34%, `vein` 23%, `rock_dark` 19%, `vein_hot` 19%, `rock_light` 4%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.17 x 0.17 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.17 up in steps of 0.10.
```
...323554...
..355606550.
.35667.7605.
356..8776503
25.78.8.8653
567.88.....4
36.888987765
5.688.8.8765
546.87776503
.447.6776052
.35556.6553.
...3135432..
```
Paint map of what is seen from above:
```
......b.....
...bbbb.b...
...cbbabab..
.bbaab.bbbb.
bba.ba..a...
bbbb...abab.
.ca.ab.ababc
.babba..abc.
.b.b.b.bbcc.
.bbaabababc.
...bbbbbbc..
....bb.b....
```
Key: `a` = `vein_hot`, `b` = `rock`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.70)

### Lit faces (the only glow)
- `vein`: 40 faces, e.g. (-0.0,0.9) (-0.3,0.8) (-0.3,0.8) (0.0,0.8) (0.3,0.8) (0.3,0.8) (-0.5,0.7) (-0.5,0.7) (0.5,0.7) (0.5,0.7) ...
- `vein_hot`: 20 faces, e.g. (0.1,0.7) (0.4,0.6) (-0.5,0.5) (-0.2,0.5) (-0.6,0.3) (0.4,0.3) (-0.1,0.2) (0.2,0.2) (0.7,0.2) (-0.6,0.0) ...
<!-- measured:end -->
