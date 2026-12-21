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

- Size: 15.78 x 15.55 x 4.83 cells (across x along x height); lowest z -2.73, highest z 2.1.
- Triangles: 2017.
- Materials by surface area: `hush_body` 21%, `metal_dark` 20%, `hush_dark` 14%, `hush_light` 14%, `paint_base_dark` 13%, `paint_base` 8%, `paint_1` 3%, `metal_mid` 3%.
- Anchors:  x1, laser_0_hush_carrier_growth x1.
### Top view (front = top row, one character = 1.31 x 1.3 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -2.73 up in steps of 0.54.
```
....342.....
....456.....
...66566....
3.6666776...
346566676666
4567684766.2
.566766565..
.56676666...
..566466556.
..66663654..
..7766.55...
..54..55....
```
Paint map of what is seen from above:
```
.....b......
....gbe.....
....gbel....
.fgcaaaa....
ecga.aaaacbj
.fcaa.aaad..
.nbeaaaga...
.eegadaag...
..bbaaaagfc.
..gbbe.bcg..
..cge..c....
.......j....
```
Key: `a` = `hush_light`, `b` = `paint_base`, `c` = `paint_1`, `d` = `hush_body`, `e` = `metal_dark`, `f` = `paint_1_dark`, `g` = `metal_mid`, `j` = `paint_base_dark`, `l` = `hush_dark`, `n` = `metal_light`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `laser_0_hush_carrier_growth` at (0.00, 8.40, 0.30)

### Lit faces (the only glow)
- `hush_glow`: 40 faces, e.g. (-0.2,3.0) (-0.6,2.8) (0.1,2.8) (-0.2,2.6) (-0.2,2.6) (-0.6,2.4) (0.1,2.4) (-0.2,2.3) (2.4,1.4) (2.1,1.2) ...
<!-- measured:end -->
