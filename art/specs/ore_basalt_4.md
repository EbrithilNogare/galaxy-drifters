---
id: ore_basalt_4
name: Ore Basalt Columns 4
family: rocks
code: art/rocks.py
---
## Job
The tier 4 ores (Pyrax, Voidglass): far, rare ore that looks grown, not broken.

## Look
Packed hexagonal columns, tallest in the middle, sloped a little; a quarter of them are ore (`vein` / `vein_dark` sides, `vein_hot` tops) and stand higher than the stone ones (`rock`, `rock_dark`, some `rock_light` tops) (the chosen "Basalt columns" look). Size 3 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Even heights, a regular outline, ore columns lower than the stone, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 3.62 x 2.24 cells (across x along x height); lowest z -0.48, highest z 1.76.
- Triangles: 740.
- Materials by surface area: `rock` 45%, `rock_dark` 29%, `vein_dark` 12%, `vein` 12%, `rock_light` 1%, `vein_hot` 1%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.33 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.48 up in steps of 0.25.
```
..33665544..
.053666647..
.5.666667.7.
557777998855
557777998855
47.777777.75
667777888855
667777888855
.5.666666.6.
.0536566360.
..33554433..
```
Paint map of what is seen from above:
```
...a.ca.c...
............
..a.a.bb.c..
.b.c.ac.c.a.
............
a.a.c.aa.b.a
............
.a.a.cc.a.a.
..b.b.aa.b..
............
...a.aa.b...
```
Key: `a` = `rock`, `b` = `rock_light`, `c` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.76)

### Lit faces (the only glow)
- `vein_dark`: 27 faces, e.g. (-0.2,1.7) (1.0,1.7) (-0.5,1.5) (0.6,1.5) (-0.2,1.3) (1.0,1.3) (1.3,1.2) (0.9,1.0) (1.3,0.8) (-0.8,0.7) ...
- `vein`: 27 faces, e.g. (-0.4,1.7) (0.8,1.7) (-0.1,1.5) (1.1,1.5) (-0.4,1.3) (0.8,1.3) (1.0,1.2) (1.4,1.0) (1.0,0.8) (-1.0,0.7) ...
- `vein_hot`: 9 faces, e.g. (-0.3,1.5) (0.9,1.5) (1.2,1.0) (-0.9,0.5) (0.3,0.5) (0.9,0.5) (-0.6,0.0) (-0.3,-0.5) (0.3,-0.5)
<!-- measured:end -->
