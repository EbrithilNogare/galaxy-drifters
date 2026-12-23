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

- Size: 8.62 x 6.71 x 3.45 cells (across x along x height); lowest z -1.83, highest z 1.62.
- Triangles: 1342.
- Materials by surface area: `metal_dark` 27%, `hush_body` 17%, `paint_base_dark` 13%, `hush_dark` 10%, `hush_light` 9%, `paint_base` 8%, `paint_1` 5%, `paint_1_dark` 4%.
- Anchors:  x1, laser_0_hush_worker_growth x1.
### Top view (front = top row, one character = 0.72 x 0.75 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.83 up in steps of 0.38.
```
.....55.....
.....555....
......54444.
.26..5555454
..6655665554
..2555.555..
..66545.....
..5554......
..444.......
```
Paint map of what is seen from above:
```
.....ff.....
............
.....cc.....
..d..c.aa...
..d.aaaaa...
...baaa.....
...bbc......
..jee.......
...h........
```
Key: `a` = `hush_light`, `b` = `paint_base`, `c` = `hush_body`, `d` = `metal_dark`, `e` = `metal_mid`, `f` = `hush_dark`, `h` = `paint_1_dark`, `j` = `hazard`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `laser_0_hush_worker_growth` at (0.00, 3.70, 0.30)

### Lit faces (the only glow)
- `hush_glow`: 16 faces, e.g. (1.1,0.6) (0.9,0.5) (1.2,0.5) (0.9,0.4) (1.1,0.4) (1.1,0.4) (1.2,0.4) (1.1,0.3) (-1.1,-0.3) (-1.2,-0.4) ...
<!-- measured:end -->
