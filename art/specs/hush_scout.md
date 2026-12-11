---
id: hush_scout
name: Hush Scout
family: hush
code: art/hush.py
---
## Job
The Hush: other ships stuck together.

## Look
Chunks of human and alien hulls fused by dark violet growth (`hush_body`), thin pink glow (`hush_glow`) where the pieces join. the Drone: one chunk, growth and three claws. No engines, no windows of its own.

## Never
Straight lines of its own, lit windows.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.36 x 3.76 x 3.22 cells (across x along x height); lowest z -2.12, highest z 1.1.
- Triangles: 244.
- Materials by surface area: `metal_dark` 45%, `hush_body` 24%, `hush_dark` 12%, `hush_light` 8%, `paint_base_dark` 4%, `paint_1_dark` 3%, `paint_1` 1%, `paint_base` 1%.
- Anchors:  x1, laser_0_hush_scout_growth x1.
### Top view (front = top row, one character = 0.3 x 0.31 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -2.12 up in steps of 0.36.
```
.6.6...6
...76..3
.7.7.77.
....8.4.
..6776..
..7775..
.57776..
..6565..
.6426...
.566....
5.5.....
444.....
```
Paint map of what is seen from above:
```
........
.g.g..gb
.....b..
..ccbb..
...cbb..
...aa...
..ada...
...aa...
..c.....
..e.....
........
.d......
```
Key: `a` = `hush_light`, `b` = `metal_dark`, `c` = `hush_body`, `d` = `paint_1_dark`, `e` = `paint_1`, `g` = `hush_dark`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `laser_0_hush_scout_growth` at (0.00, 2.10, 0.30)

### Lit faces (the only glow)
- `hush_glow`: 8 faces, e.g. (0.0,0.1) (-0.1,0.0) (-0.1,-0.0) (-0.0,0.0) (0.0,0.0) (0.1,0.0) (0.1,-0.0) (0.0,-0.1)
<!-- measured:end -->
