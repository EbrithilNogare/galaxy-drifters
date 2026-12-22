---
id: ore_comb_3
name: Honeycomb 3
family: ores
code: art/ores.py
---
## Job
Aurelite (tier 3): the first alien ore: far too regular to be a rock.

## Look
A dome of hexagon cells of uneven height in dark stone walls (`basalt`) with dull gold rims (`ore_comb`); most cells are full of glowing ore (`vein`, every fourth `vein_hot`), some are empty and deep. The middle size.

## Never
Flat tops all at one height, a round outline, more than a third of the cells empty.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3 x 2.77 x 1.25 cells (across x along x height); lowest z -0.38, highest z 0.87.
- Triangles: 676.
- Materials by surface area: `basalt` 54%, `vein_dark` 27%, `ore_comb` 11%, `vein` 6%, `vein_hot` 3%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.25 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.38 up in steps of 0.14.
```
..66777766..
..6.6776.6..
.7777788877.
.7.7.78.8.7.
778888899976
6.6.5778.8.3
778888899976
.7.8.88.8.7.
.7788888877.
..6.6776.6..
..66777766..
```
Paint map of what is seen from above:
```
...aaaaaa...
..ada.bada..
.aaaaaaaaaa.
.abacaacada.
aaaaaaaaaaaa
adaca.babaca
aaaaaaaaaaaa
.ababaacaba.
.aaaaaaaaaa.
..aba.baca..
...aaaaaa...
```
Key: `a` = `ore_comb`, `b` = `vein`, `c` = `basalt`, `d` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.87)

### Lit faces (the only glow)
- `vein_dark`: 114 faces, e.g. (-0.7,1.2) (-0.5,1.2) (-0.1,1.2) (0.1,1.2) (0.5,1.2) (0.7,1.2) (-0.8,1.0) (-0.4,1.0) (-0.2,1.0) (0.2,1.0) ...
- `vein`: 9 faces, e.g. (0.0,1.0) (-0.9,0.5) (0.0,0.0) (0.6,0.0) (-0.9,-0.5) (-0.3,-0.5) (0.9,-0.5) (-0.6,-1.0) (0.0,-1.0)
- `vein_hot`: 4 faces, e.g. (-0.6,1.0) (0.6,1.0) (0.9,0.5) (-1.2,0.0)
<!-- measured:end -->
