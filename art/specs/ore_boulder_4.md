---
id: ore_boulder_4
name: Molten Boulder 4
family: ores
code: art/ores.py
---
## Job
Iron (tier 1): the first ore a new player sees, hot metal at a glance.

## Look
A round boulder of black crust, red-hot iron showing through wide cracks that slowly move (`ore_lava`), with three smaller lumps melted into its side under the same skin. The rich size: most of everything.

## Never
A perfect ball, cracks that stop where two lumps meet, plain grey stone.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 3.36 x 1.5 cells (across x along x height); lowest z -0.38, highest z 1.12.
- Triangles: 602.
- Materials by surface area: `ore_lava` 100%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.33 x 0.34 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.38 up in steps of 0.17.
```
.34340......
20444553....
435756675...
45657.7554..
57.798276530
2567888.8652
4567.8.77564
4547867754.2
3455.5653650
.2324234242.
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
aaaaaaaaaaa.
aaaaaaaaaa..
....aaa.a...
```
Key: `a` = `ore_lava`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.12)

### Lit faces (the only glow)
- `ore_lava`: 444 faces, e.g. (-1.2,1.6) (-1.2,1.6) (-1.2,1.6) (-1.1,1.6) (-1.0,1.6) (-0.9,1.6) (-0.7,1.6) (-0.7,1.6) (-1.4,1.5) (-1.3,1.5) ...
<!-- measured:end -->
