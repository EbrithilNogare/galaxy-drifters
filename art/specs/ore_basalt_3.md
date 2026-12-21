---
id: ore_basalt_3
name: Ore Basalt Columns 3
family: rocks
code: art/rocks.py
---
## Job
The tier 4 ores (Pyrax, Voidglass): far, rare ore that looks grown, not broken.

## Look
Packed hexagonal columns, tallest in the middle, sloped a little; a quarter of them are ore (`vein` / `vein_dark` sides, `vein_hot` tops) and stand higher than the stone ones (`rock`, `rock_dark`, some `rock_light` tops) (the chosen "Basalt columns" look). Size 2 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Even heights, a regular outline, ore columns lower than the stone, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3 x 2.71 x 1.75 cells (across x along x height); lowest z -0.36, highest z 1.39.
- Triangles: 740.
- Materials by surface area: `rock` 45%, `rock_dark` 29%, `vein` 12%, `vein_dark` 12%, `rock_light` 2%, `vein_hot` 1%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.25 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.36 up in steps of 0.19.
```
..33665533..
.0536665340.
.5.666655.4.
066677996666
566677996766
56.777767.75
556588767766
555588777766
.5.667777.6.
.0536677360.
..33665533..
```
Paint map of what is seen from above:
```
...a.cb.a...
............
..a.c.cb.b..
.c.a.ac.a.a.
............
b.b.c.ba.a.b
............
.b.a.ba.c.a.
..b.a.bc.b..
............
...a.ca.a...
```
Key: `a` = `rock`, `b` = `rock_light`, `c` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.40)

### Lit faces (the only glow)
- `vein_dark`: 27 faces, e.g. (-0.1,1.3) (-0.4,1.1) (-0.1,1.0) (-0.4,0.9) (0.1,0.9) (-0.6,0.8) (-0.2,0.8) (-0.4,0.6) (0.1,0.6) (-1.0,0.5) ...
- `vein`: 27 faces, e.g. (-0.3,1.3) (-0.0,1.1) (-0.3,1.0) (-0.5,0.9) (-0.1,0.9) (-0.3,0.8) (0.2,0.8) (-0.5,0.6) (-0.1,0.6) (-1.2,0.5) ...
- `vein_hot`: 9 faces, e.g. (-0.2,1.1) (-0.4,0.8) (0.0,0.8) (-1.1,0.4) (0.2,0.4) (-0.4,-0.0) (0.7,-0.4) (0.4,-0.8) (-0.2,-1.1)
<!-- measured:end -->
