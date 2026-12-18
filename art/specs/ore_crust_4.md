---
id: ore_crust_4
name: Ore Crackle Crust 4
family: rocks
code: art/rocks.py
---
## Job
The tier 3 ores (Aurelite, Cryonite): the first alien ores; the whole rock should look about to burst.

## Look
A glowing ore core (`vein`, `vein_hot` top) under a skin of rock plates (`rock`, a few `rock_light`, `rock_dark` below) that sit a little off it, so light shows in every gap (the chosen "Crackle crust" look). Flat underside. Size 3 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Plates that touch (no light), a core seen from below, smooth shading, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.16 x 3.85 x 1.79 cells (across x along x height); lowest z -0.33, highest z 1.45.
- Triangles: 288.
- Materials by surface area: `rock` 35%, `vein` 23%, `rock_dark` 19%, `vein_hot` 19%, `rock_light` 4%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.35 x 0.35 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.33 up in steps of 0.20.
```
..13345432..
.35557.6530.
36066877653.
35678.8.8653
366.888.8705
5578.8887764
37..9.8.8763
50.7.8.87.62
345.7.776550
.3465765523.
...3555432..
```
Paint map of what is seen from above:
```
...a.a.aa...
...aa.bca...
.aabba.abaa.
.aacaaaabaa.
aaba.b.b.baa
aababaa.aaaa
aaa.abab.baa
cab.aac.baaa
.cabba.abaa.
..aaa.b.ac..
...aaa.aaa..
```
Key: `a` = `rock`, `b` = `vein_hot`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.40)

### Lit faces (the only glow)
- `vein`: 40 faces, e.g. (-0.0,1.7) (-0.6,1.6) (-0.6,1.6) (0.0,1.6) (0.6,1.6) (0.6,1.6) (-1.1,1.4) (1.1,1.4) (-1.0,1.3) (1.0,1.3) ...
- `vein_hot`: 20 faces, e.g. (0.1,1.3) (0.7,1.1) (-0.9,1.0) (-0.3,1.0) (0.9,0.6) (-1.3,0.5) (-0.2,0.5) (0.4,0.3) (1.4,0.3) (-1.1,0.0) ...
<!-- measured:end -->
