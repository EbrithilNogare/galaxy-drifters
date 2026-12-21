---
id: ore_cracks_2
name: Ore Glowing Cracks 2
family: rocks
code: art/rocks.py
---
## Job
Nexium, the one tier 5 ore: the richest rock of the year, it must glow most.

## Look
A faceted stone lump cut flat a little under its middle, split by five wide branching cracks of ore (`vein`, edged `vein_dark`), the first piece of each arm burning `vein_hot` (the chosen "Glowing cracks" look, like the pixel art). Size 1 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Nuggets (that is tier 2), thin cracks, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.9 x 1.82 x 0.7 cells (across x along x height); lowest z -0.03, highest z 0.66.
- Triangles: 838.
- Materials by surface area: `rock_dark` 43%, `rock` 36%, `vein` 6%, `vein_dark` 6%, `rock_light` 6%, `vein_hot` 3%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.16 x 0.17 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.03 up in steps of 0.08.
```
.123332111..
44445555431.
455567766542
455677876654
456778877664
467889887765
46888888.765
468888877665
358777876645
.3667666665.
.025565554..
```
Paint map of what is seen from above:
```
....caaaaa..
.dddcaaaaa..
aaddcaaacca.
ccbbebccbaa.
aabeeebaaaaa
ddbbebaaaaaa
dccabeaaaaaa
.daaabcaaaaa
.aaaaacaaaa.
..aaaabaaa..
...aabcba...
```
Key: `a` = `rock`, `b` = `vein_dark`, `c` = `vein`, `d` = `rock_light`, `e` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.66)

### Lit faces (the only glow)
- `vein`: 70 faces, e.g. (-0.2,0.8) (-0.2,0.8) (-0.2,0.8) (-0.1,0.8) (-0.1,0.8) (-0.1,0.8) (-0.1,0.8) (-0.3,0.7) (-0.2,0.7) (-0.2,0.7) ...
- `vein_dark`: 65 faces, e.g. (-0.3,0.8) (-0.3,0.8) (-0.3,0.8) (-0.2,0.8) (-0.1,0.8) (-0.0,0.8) (-0.1,0.7) (-0.3,0.6) (-0.1,0.6) (-0.1,0.5) ...
- `vein_hot`: 24 faces, e.g. (-0.2,0.3) (-0.2,0.3) (-0.4,0.2) (-0.3,0.2) (-0.2,0.2) (-0.2,0.2) (-0.1,0.2) (0.0,0.2) (0.0,0.2) (-0.3,0.1) ...
<!-- measured:end -->
