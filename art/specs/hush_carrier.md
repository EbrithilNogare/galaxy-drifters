---
id: hush_carrier
name: Hush Carrier
family: hush
code: art/hush.py
---
## Job
The Hush: other ships stuck together.

## Look
Chunks of human and alien hulls fused by dark violet growth (`hush_body`), thin pink glow (`hush_glow`) where the pieces join. a growth shell with drones stuck on it. No engines, no windows of its own.

## Never
Straight lines of its own, lit windows.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 16.8 x 15.11 x 4.98 cells (across x along x height); lowest z -2.66, highest z 2.32.
- Triangles: 1705.
- Materials by surface area: `hush_body` 21%, `krett_1` 19%, `tesk_1` 18%, `hush_dark` 14%, `hush_light` 13%, `krett_2` 6%, `krett_3` 3%, `tesk_2` 2%.
- Anchors:  x1, laser_0_hush_carrier_growth x1.
### Top view (front = top row, one character = 1.4 x 1.37 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -2.66 up in steps of 0.55.
```
....444.....
..34545553..
..45666663..
..555666654.
..667667665.
..66557665..
..256766544.
...56656544.
...466365...
...456..54..
........5...
```
Paint map of what is seen from above:
```
.....cd.....
....kcck....
..gbaaahgg..
..bbaeaabhh.
..baaaaaaeb.
..bbaaaaaa..
...jaaeac.d.
...cdd.acj..
...fdf.ccc..
...ddc......
............
```
Key: `a` = `hush_light`, `b` = `tesk_1`, `c` = `krett_2`, `d` = `krett_1`, `e` = `hush_body`, `f` = `krett_3`, `g` = `tesk_2`, `h` = `tesk_3`, `j` = `metal_black`, `k` = `hush_dark`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `laser_0_hush_carrier_growth` at (0.00, 8.40, 0.30)

### Lit faces (the only glow)
- `hush_glow`: 40 faces, e.g. (-0.2,3.0) (-0.6,2.8) (0.1,2.8) (-0.2,2.6) (-0.2,2.6) (-0.6,2.4) (0.1,2.4) (-0.2,2.3) (2.4,1.4) (2.1,1.2) ...
<!-- measured:end -->
