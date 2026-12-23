---
id: ore_boulder_3
name: Molten Boulder 3
family: ores
code: art/ores.py
---
## Job
Iron (tier 1): the first ore a new player sees, hot metal at a glance.

## Look
A round boulder of black crust, red-hot iron showing through wide cracks that slowly move (`ore_lava`), with two smaller lumps melted into its side under the same skin. The middle size.

## Never
A perfect ball, cracks that stop where two lumps meet, plain grey stone.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3 x 2.52 x 1.13 cells (across x along x height); lowest z -0.29, highest z 0.84.
- Triangles: 502.
- Materials by surface area: `ore_lava` 100%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.25 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.29 up in steps of 0.13.
```
.34340......
20444553....
435756675...
45657.7554..
57.798276530
2567888.8652
4567.8.77564
4537867754.2
..55.5653650
...24234242.
```
Paint map of what is seen from above:
```
..aaa.......
.a.aaaa.....
.aaaaaaaa...
aaaaaa.aaa..
aaaaaaaaaa..
aaaaaaaaaaaa
aaa.aaaaaaaa
.aaaaaaaaaa.
.aaaaaaaaa..
....aaa.a...
```
Key: `a` = `ore_lava`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.84)

### Lit faces (the only glow)
- `ore_lava`: 377 faces, e.g. (-1.0,1.2) (-0.9,1.2) (-0.9,1.2) (-0.9,1.2) (-0.8,1.2) (-0.7,1.2) (-0.7,1.2) (-0.5,1.2) (-0.5,1.2) (-0.4,1.2) ...
<!-- measured:end -->
