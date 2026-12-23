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

- Size: 16.02 x 15.82 x 4.85 cells (across x along x height); lowest z -2.74, highest z 2.11.
- Triangles: 2185.
- Materials by surface area: `metal_dark` 24%, `hush_body` 20%, `hush_dark` 13%, `hush_light` 13%, `paint_base_dark` 12%, `paint_base` 7%, `paint_1` 3%, `metal_mid` 3%.
- Anchors:  x1, laser_0_hush_carrier_growth x1.
### Top view (front = top row, one character = 1.34 x 1.32 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -2.74 up in steps of 0.54.
```
....342.....
...2355.....
...55566....
35666666....
356666665665
456766476655
.566786666..
.56676666...
..566466556.
..66663654..
..7766.55...
..54..55....
```
Paint map of what is seen from above:
```
.....b......
....hb......
...khbck....
.fhfaaaa....
hehaaaaaacbc
.fhaa.aaa...
.fbcadagak..
.cccdaag....
..bbaaaagfh.
..hbbc.egn..
..ehc..e....
......g.....
```
Key: `a` = `hush_light`, `b` = `paint_base`, `c` = `metal_dark`, `d` = `hush_body`, `e` = `paint_1`, `f` = `paint_1_dark`, `g` = `paint_base_dark`, `h` = `metal_mid`, `k` = `hush_dark`, `n` = `metal_light`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `laser_0_hush_carrier_growth` at (0.00, 8.40, 0.30)

### Lit faces (the only glow)
- `hush_glow`: 40 faces, e.g. (-0.2,3.0) (-0.6,2.8) (0.1,2.8) (-0.2,2.6) (-0.2,2.6) (-0.6,2.4) (0.1,2.4) (-0.2,2.3) (2.4,1.4) (2.1,1.2) ...
<!-- measured:end -->
