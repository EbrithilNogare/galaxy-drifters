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

- Size: 8.88 x 6.65 x 3.47 cells (across x along x height); lowest z -1.78, highest z 1.69.
- Triangles: 1050.
- Materials by surface area: `hush_body` 20%, `paint_base_dark` 16%, `metal_dark` 15%, `hush_dark` 12%, `hush_light` 11%, `paint_base` 10%, `paint_1` 6%, `paint_1_dark` 5%.
- Anchors:  x1, laser_0_hush_worker_growth x1.
### Top view (front = top row, one character = 0.74 x 0.74 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.78 up in steps of 0.39.
```
.....55.....
.....555....
......44444.
.26..5554444
..654566555.
..23555555..
..66545.....
..5554......
..444.......
```
Paint map of what is seen from above:
```
.....ff.....
............
.....cc.....
..d..c.a....
..d..aaaa...
...baaa.....
..hbbc......
..heeb......
...h........
```
Key: `a` = `hush_light`, `b` = `paint_base`, `c` = `hush_body`, `d` = `paint_1`, `e` = `metal_mid`, `f` = `hush_dark`, `h` = `paint_1_dark`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `laser_0_hush_worker_growth` at (0.00, 3.70, 0.30)

### Lit faces (the only glow)
- `hush_glow`: 16 faces, e.g. (1.1,0.6) (0.9,0.5) (1.2,0.5) (0.9,0.4) (1.1,0.4) (1.1,0.4) (1.2,0.4) (1.1,0.3) (-1.1,-0.3) (-1.2,-0.4) ...
<!-- measured:end -->
