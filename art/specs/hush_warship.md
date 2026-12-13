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

- Size: 12.56 x 12.59 x 6 cells (across x along x height); lowest z -3.35, highest z 2.65.
- Triangles: 1705.
- Materials by surface area: `metal_dark` 30%, `hush_body` 15%, `paint_base_dark` 13%, `hush_dark` 9%, `hush_light` 8%, `paint_base` 6%, `paint_1_dark` 6%, `metal_mid` 5%.
- Anchors:  x1, laser_0_hush_warship_growth x1.
### Top view (front = top row, one character = 1.05 x 1.05 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.35 up in steps of 0.67.
```
....5..5....
.66.554..5..
.665655.565.
..66665..66.
..577655556.
.555665655..
.666664555..
665555655...
666447.544..
55..676544..
............
............
```
Paint map of what is seen from above:
```
............
.hd.fffk....
.dckbc..kd..
...bebee.hc.
...fbedaadf.
.....aabad..
.dcaaaa.bc..
dgcabeaal...
.cgbbcaa.b..
.....dbccf..
............
............
```
Key: `a` = `hush_light`, `b` = `paint_base`, `c` = `paint_1`, `d` = `paint_1_dark`, `e` = `hush_body`, `f` = `metal_mid`, `g` = `metal_dark`, `h` = `paint_2`, `k` = `hush_dark`, `l` = `paint_base_dark`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `laser_0_hush_warship_growth` at (0.00, 6.00, 0.30)

### Lit faces (the only glow)
- `hush_glow`: 32 faces, e.g. (-0.8,2.1) (-1.0,1.9) (-0.6,1.9) (-0.8,1.8) (-0.8,1.8) (-1.0,1.7) (-0.6,1.7) (-0.8,1.6) (1.8,1.0) (1.6,0.9) ...
<!-- measured:end -->
