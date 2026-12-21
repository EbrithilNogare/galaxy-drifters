---
id: ore_cracks_3
name: Ore Glowing Cracks 3
family: rocks
code: art/rocks.py
---
## Job
Nexium, the one tier 5 ore: the richest rock of the year, it must glow most.

## Look
A faceted stone lump cut flat a little under its middle, split by five wide branching cracks of ore (`vein`, edged `vein_dark`), the first piece of each arm burning `vein_hot` (the chosen "Glowing cracks" look, like the pixel art). Size 2 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Nuggets (that is tier 2), thin cracks, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.34 x 2.87 x 0.89 cells (across x along x height); lowest z -0.05, highest z 0.84.
- Triangles: 838.
- Materials by surface area: `rock_dark` 38%, `rock` 34%, `vein` 10%, `vein_dark` 9%, `rock_light` 7%, `vein_hot` 2%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.28 x 0.29 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.05 up in steps of 0.10.
```
...6666550..
.5666777666.
.66677777763
666778887763
677788988753
667888888650
36788888653.
.5678887530.
..46777552..
....66531...
```
Paint map of what is seen from above:
```
...ddbca....
.acdabcaaa..
.aababaaadbb
.aaddeaabbaa
.aaaeeedbaa.
caaaeeaaabc.
ccabddaaaaa.
.bbacbaaaaa.
...adabaaa..
....b.......
```
Key: `a` = `rock`, `b` = `vein`, `c` = `rock_light`, `d` = `vein_dark`, `e` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.99)

### Lit faces (the only glow)
- `vein`: 98 faces, e.g. (-0.3,1.3) (-0.3,1.3) (-0.2,1.3) (-0.2,1.3) (-0.2,1.3) (-0.2,1.3) (-0.8,1.2) (-0.6,1.2) (-0.6,1.2) (-0.5,1.2) ...
- `vein_dark`: 93 faces, e.g. (-0.3,1.3) (-0.3,1.3) (-0.7,1.2) (-0.6,1.2) (-0.5,1.2) (-0.5,1.2) (-0.4,1.2) (-0.4,1.2) (-0.9,1.1) (-0.8,1.1) ...
- `vein_hot`: 28 faces, e.g. (-0.2,0.4) (-0.1,0.4) (-0.5,0.3) (-0.1,0.3) (-0.4,0.2) (-0.4,0.2) (-0.2,0.2) (-0.2,0.2) (-0.3,0.1) (-0.2,0.1) ...
<!-- measured:end -->
