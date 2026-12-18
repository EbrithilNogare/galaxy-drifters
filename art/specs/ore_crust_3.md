---
id: ore_crust_3
name: Ore Crackle Crust 3
family: rocks
code: art/rocks.py
---
## Job
The tier 3 ores (Aurelite, Cryonite): the first alien ores; the whole rock should look about to burst.

## Look
A glowing ore core (`vein`, `vein_hot` top) under a skin of rock plates (`rock`, a few `rock_light`, `rock_dark` below) that sit a little off it, so light shows in every gap (the chosen "Crackle crust" look). Flat underside. Size 2 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Plates that touch (no light), a core seen from below, smooth shading, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.08 x 2.95 x 1.35 cells (across x along x height); lowest z -0.25, highest z 1.1.
- Triangles: 288.
- Materials by surface area: `rock` 33%, `vein` 23%, `rock_dark` 19%, `vein_hot` 19%, `rock_light` 5%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.26 x 0.27 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.25 up in steps of 0.15.
```
..03545431..
.34556.6431.
0456677.7650
5568788.7.63
37..8.88...5
557888888765
36.78.9.7.74
356888787563
.466.6776050
..5056.6053.
...355343...
```
Paint map of what is seen from above:
```
.....aaaa...
..aaacb.aa..
.aabbaaab.c.
aabaabaabaa.
a.aa.aababaa
.cb.bac.aaa.
aaba.b.b.ba.
aaa.aaaabaac
.aabbaa.bc..
..caaab.aa..
......a.c...
```
Key: `a` = `rock`, `b` = `vein_hot`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.05)

### Lit faces (the only glow)
- `vein`: 40 faces, e.g. (-0.0,1.3) (-0.4,1.2) (-0.4,1.2) (0.0,1.2) (0.4,1.2) (0.4,1.2) (-0.8,1.1) (-0.8,1.0) (0.8,1.0) (0.8,1.0) ...
- `vein_hot`: 20 faces, e.g. (0.1,1.0) (0.5,0.9) (-0.7,0.8) (-0.3,0.7) (0.7,0.5) (-1.0,0.4) (-0.1,0.4) (0.3,0.2) (1.0,0.2) (-0.8,0.0) ...
<!-- measured:end -->
