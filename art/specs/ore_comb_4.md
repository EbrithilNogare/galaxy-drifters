---
id: ore_comb_4
name: Honeycomb 4
family: ores
code: art/ores.py
---
## Job
Aurelite (tier 3): the first alien ore: far too regular to be a rock.

## Look
A dome of hexagon cells of uneven height in dark stone walls (`basalt`) with dull gold rims (`ore_comb`); most cells are full of glowing ore (`vein`, every fourth `vein_hot`), some are empty and deep. The rich size: most of everything.

## Never
Flat tops all at one height, a round outline, more than a third of the cells empty.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 3.08 x 1.53 cells (across x along x height); lowest z -0.42, highest z 1.11.
- Triangles: 820.
- Materials by surface area: `basalt` 53%, `vein_dark` 29%, `ore_comb` 11%, `vein` 5%, `vein_hot` 3%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.33 x 0.34 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.42 up in steps of 0.17.
```
...667766...
3.76877866.3
337788886633
367888987773
.6688997777.
366888987773
336688887733
3.66866867.3
...666666...
```
Paint map of what is seen from above:
```
...aaaaaa...
...daacab...
cabadaacabac
aaaaaaaaaaaa
.dacaacadab.
aaaaaaaaaaaa
bacacaacabad
...baabab...
...aaaaaa...
```
Key: `a` = `ore_comb`, `b` = `basalt`, `c` = `vein`, `d` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.11)

### Lit faces (the only glow)
- `vein_dark`: 138 faces, e.g. (-0.8,1.4) (-0.5,1.4) (-0.1,1.4) (0.1,1.4) (0.5,1.4) (0.8,1.4) (-0.9,1.2) (-0.4,1.2) (-0.2,1.2) (0.2,1.2) ...
- `vein`: 9 faces, e.g. (0.0,1.2) (-1.7,0.6) (0.3,0.6) (1.7,0.6) (-0.7,-0.0) (0.0,-0.0) (-1.0,-0.6) (-0.3,-0.6) (0.3,-0.6)
- `vein_hot`: 5 faces, e.g. (-0.7,1.2) (-0.3,0.6) (-1.3,-0.0) (0.7,-0.0) (1.7,-0.6)
<!-- measured:end -->
