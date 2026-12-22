---
id: ore_comb_2
name: Honeycomb 2
family: ores
code: art/ores.py
---
## Job
Aurelite (tier 3): the first alien ore: far too regular to be a rock.

## Look
A dome of hexagon cells of uneven height in dark stone walls (`basalt`) with dull gold rims (`ore_comb`); most cells are full of glowing ore (`vein`, every fourth `vein_hot`), some are empty and deep. The poor size: fewest of everything.

## Never
Flat tops all at one height, a round outline, more than a third of the cells empty.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2 x 1.92 x 1.17 cells (across x along x height); lowest z -0.42, highest z 0.75.
- Triangles: 256.
- Materials by surface area: `basalt` 62%, `vein_dark` 19%, `ore_comb` 10%, `vein` 6%, `vein_hot` 3%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.17 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.42 up in steps of 0.13.
```
...7....7...
..7..77..7..
............
.77..78..77.
77.78.987.87
7..79..98..8
7..79..98..8
77.78.987.87
.77..78..77.
............
..7..77..7..
...7....7...
```
Paint map of what is seen from above:
```
...aa..aa...
............
..ab.aa.da..
...aa..aa...
.aa..aa..aa.
ab.aa.baa.ca
............
.aa..aa..aa.
...aa..aa...
..ab.aa.ca..
............
...aa..aa...
```
Key: `a` = `ore_comb`, `b` = `vein`, `c` = `vein_hot`, `d` = `basalt`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.75)

### Lit faces (the only glow)
- `vein_dark`: 42 faces, e.g. (-0.5,0.8) (-0.2,0.8) (0.2,0.8) (0.5,0.8) (-0.6,0.6) (-0.1,0.6) (0.1,0.6) (0.6,0.6) (-0.5,0.4) (-0.2,0.4) ...
- `vein`: 4 faces, e.g. (-0.3,0.6) (-0.7,0.0) (0.0,0.0) (-0.3,-0.6)
- `vein_hot`: 2 faces, e.g. (0.7,0.0) (0.3,-0.6)
<!-- measured:end -->
