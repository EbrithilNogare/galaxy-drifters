---
id: hush_worker
name: Hush Worker
family: hush
code: art/hush.py
---
## Job
The Hush: other ships stuck together.

## Look
Chunks of human and alien hulls fused by dark violet growth (`hush_body`), thin pink glow (`hush_glow`) where the pieces join. two chunks round a growth sac. No engines, no windows of its own.

## Never
Straight lines of its own, lit windows.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 7.14 x 5.94 x 2.1 cells (across x along x height); lowest z -1.23, highest z 0.87.
- Triangles: 399.
- Materials by surface area: `krett_1` 30%, `hush_body` 24%, `hush_dark` 14%, `hush_light` 13%, `krett_2` 11%, `krett_3` 8%, `hush_glow` 1%.
- Anchors:  x1, laser_0_hush_worker_growth x1.
### Top view (front = top row, one character = 0.59 x 0.59 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.23 up in steps of 0.23.
```
.....6.6....
.....6.6....
.....33..3..
..66.347545.
...755656655
..6546478646
..5774866665
.6767463.4..
..6643......
...65.......
```
Paint map of what is seen from above:
```
............
.....e.e....
............
.....c.c..b.
...b.c.aa.d.
......aaabd.
...daa.a...g
..daaa......
...b.c......
...dg.......
```
Key: `a` = `hush_light`, `b` = `krett_2`, `c` = `hush_body`, `d` = `krett_3`, `e` = `hush_dark`, `g` = `krett_1`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `laser_0_hush_worker_growth` at (0.00, 3.70, 0.30)

### Lit faces (the only glow)
- `hush_glow`: 16 faces, e.g. (1.1,0.6) (0.9,0.5) (1.2,0.5) (0.9,0.4) (1.1,0.4) (1.1,0.4) (1.2,0.4) (1.1,0.3) (-1.1,-0.3) (-1.2,-0.4) ...
<!-- measured:end -->
