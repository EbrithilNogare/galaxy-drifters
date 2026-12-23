---
id: ore_boulder_2
name: Molten Boulder 2
family: ores
code: art/ores.py
---
## Job
Iron (tier 1): the first ore a new player sees, hot metal at a glance.

## Look
A round boulder of black crust, red-hot iron showing through wide cracks that slowly move (`ore_lava`), with one smaller lump melted into its side under the same skin. The poor size: fewest of everything.

## Never
A perfect ball, cracks that stop where two lumps meet, plain grey stone.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2 x 1.51 x 0.75 cells (across x along x height); lowest z -0.19, highest z 0.56.
- Triangles: 398.
- Materials by surface area: `ore_lava` 100%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.17 x 0.17 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.19 up in steps of 0.08.
```
..244553....
.35756675...
456.8.7554..
57.798276530
2567888.8652
4567.8.77564
4537867754.2
..55.5652650
...24244242.
```
Paint map of what is seen from above:
```
...aa.a.....
.aaaaaaaa...
aaaa.a.aaa..
aaaaaaaaaa..
aaaaaaaaaaaa
aaa.aaaaaaaa
.aaaaaaaaaa.
.aaaaaaaaa..
....aaa.a...
```
Key: `a` = `ore_lava`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.56)

### Lit faces (the only glow)
- `ore_lava`: 308 faces, e.g. (-0.5,0.7) (-0.5,0.7) (-0.4,0.7) (-0.4,0.7) (-0.4,0.7) (-0.3,0.7) (-0.2,0.7) (-0.2,0.7) (-0.2,0.7) (-0.1,0.7) ...
<!-- measured:end -->
