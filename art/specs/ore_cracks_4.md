---
id: ore_cracks_4
name: Ore Glowing Cracks 4
family: rocks
code: art/rocks.py
---
## Job
Nexium, the one tier 5 ore: the richest rock of the year, it must glow most.

## Look
A faceted stone lump cut flat a little under its middle, split by five wide branching cracks of ore (`vein`, edged `vein_dark`), the first piece of each arm burning `vein_hot` (the chosen "Glowing cracks" look, like the pixel art). Size 3 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Nuggets (that is tier 2), thin cracks, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.92 x 3.95 x 1.41 cells (across x along x height); lowest z -0.07, highest z 1.34.
- Triangles: 838.
- Materials by surface area: `rock` 44%, `rock_dark` 38%, `vein_dark` 8%, `vein` 7%, `vein_hot` 2%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.33 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.07 up in steps of 0.16.
```
....5542210.
..555765431.
.55567897430
555567887641
555567877544
556667776554
556667776554
355666766543
144566665430
.22455665410
..134455430.
...0023442..
```
Paint map of what is seen from above:
```
....a.acaa..
...aaaccaaa.
.caaaabbaaa.
.bcaaacaaaa.
aaacbbdaaaa.
aaaaddbaaaaa
aaabdddbaaaa
aaacdaacbaaa
accbaaaacaaa
.bcaaaaaaba.
..aaaaaaaab.
.......aa...
```
Key: `a` = `rock`, `b` = `vein_dark`, `c` = `vein`, `d` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.32)

### Lit faces (the only glow)
- `vein_dark`: 80 faces, e.g. (-0.0,2.0) (-0.2,1.9) (-0.2,1.9) (-0.0,1.9) (-0.2,1.7) (0.1,1.7) (0.3,1.7) (0.3,1.7) (0.6,1.7) (0.1,1.6) ...
- `vein`: 79 faces, e.g. (-0.1,2.0) (-0.1,2.0) (0.3,1.9) (0.3,1.9) (0.5,1.9) (-0.0,1.8) (-0.0,1.8) (0.5,1.8) (0.4,1.7) (0.0,1.6) ...
- `vein_hot`: 26 faces, e.g. (0.0,0.6) (-0.1,0.5) (-0.6,0.4) (-0.2,0.4) (-0.2,0.3) (-0.1,0.3) (-0.6,0.2) (-0.5,0.2) (-0.4,0.1) (-0.3,0.1) ...
<!-- measured:end -->
