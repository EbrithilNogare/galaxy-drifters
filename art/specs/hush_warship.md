---
id: hush_warship
name: Hush Warship
family: hush
code: art/hush.py
---
## Job
The Hush: other ships stuck together.

## Look
Chunks of human and alien hulls fused by dark violet growth (`hush_body`), thin pink glow (`hush_glow`) where the pieces join. four chunks, claws to the front. No engines, no windows of its own.

## Never
Straight lines of its own, lit windows.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 12.68 x 12.55 x 6.32 cells (across x along x height); lowest z -3.64, highest z 2.68.
- Triangles: 1678.
- Materials by surface area: `metal_dark` 28%, `hush_body` 16%, `paint_base_dark` 13%, `hush_dark` 9%, `hush_light` 9%, `paint_base` 6%, `paint_1_dark` 6%, `metal_mid` 5%.
- Anchors:  x1, laser_0_hush_warship_growth x1.
### Top view (front = top row, one character = 1.06 x 1.05 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.64 up in steps of 0.70.
```
....5..5....
.66.554..5..
.665665.565.
..66665..66.
..577666556.
.555766655..
.666665555..
665565655...
6665456544..
55..4665542.
............
............
```
Paint map of what is seen from above:
```
............
.le.gggj....
.ecjbc..j...
...bdbdd.cc.
...gbdeaaeg.
.....aabaf..
.gcaaaa.b...
eecgadaaf...
.cgb..aa....
.....fmbfb..
............
............
```
Key: `a` = `hush_light`, `b` = `paint_base`, `c` = `paint_1`, `d` = `hush_body`, `e` = `paint_1_dark`, `f` = `metal_dark`, `g` = `metal_mid`, `j` = `hush_dark`, `l` = `paint_2_dark`, `m` = `metal_black`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `laser_0_hush_warship_growth` at (0.00, 6.00, 0.30)

### Lit faces (the only glow)
- `hush_glow`: 32 faces, e.g. (-0.8,2.1) (-1.0,1.9) (-0.6,1.9) (-0.8,1.8) (-0.8,1.8) (-1.0,1.7) (-0.6,1.7) (-0.8,1.6) (1.8,1.0) (1.6,0.9) ...
<!-- measured:end -->
