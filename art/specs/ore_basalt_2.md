---
id: ore_basalt_2
name: Ore Basalt Columns 2
family: rocks
code: art/rocks.py
---
## Job
The tier 4 ores (Pyrax, Voidglass): far, rare ore that looks grown, not broken.

## Look
Packed hexagonal columns, tallest in the middle, sloped a little; a quarter of them are ore (`vein` / `vein_dark` sides, `vein_hot` tops) and stand higher than the stone ones (`rock`, `rock_dark`, some `rock_light` tops) (the chosen "Basalt columns" look). Size 1 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Even heights, a regular outline, ore columns lower than the stone, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2 x 1.81 x 1.1 cells (across x along x height); lowest z -0.24, highest z 0.86.
- Triangles: 740.
- Materials by surface area: `rock` 46%, `rock_dark` 29%, `vein_dark` 11%, `vein` 11%, `rock_light` 2%, `vein_hot` 1%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.17 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.24 up in steps of 0.12.
```
..33554444..
.0536567450.
.5.666677.5.
667777677755
667787787755
46.887788.65
467799886655
067799886655
.6.886677.5.
.0638567350.
..33556633..
```
Paint map of what is seen from above:
```
...a.ca.c...
............
..a.b.ac.a..
.a.a.ab.b.b.
............
a.a.b.bc.b.a
............
.c.b.cc.b.a.
..a.c.ba.a..
............
...a.ac.a...
```
Key: `a` = `rock`, `b` = `rock_light`, `c` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.87)

### Lit faces (the only glow)
- `vein_dark`: 27 faces, e.g. (-0.1,0.9) (0.5,0.9) (-0.3,0.8) (0.3,0.8) (-0.1,0.7) (0.5,0.7) (0.3,0.6) (0.2,0.5) (0.3,0.4) (0.3,0.1) ...
- `vein`: 27 faces, e.g. (-0.2,0.9) (0.4,0.9) (-0.0,0.8) (0.5,0.8) (-0.2,0.7) (0.4,0.7) (0.2,0.6) (0.4,0.5) (0.2,0.4) (0.2,0.1) ...
- `vein_hot`: 9 faces, e.g. (-0.1,0.8) (0.4,0.8) (0.3,0.5) (0.3,0.0) (-0.7,-0.3) (-0.1,-0.3) (0.1,-0.3) (-0.3,-0.5) (0.1,-0.8)
<!-- measured:end -->
