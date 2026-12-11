---
id: station_piers
name: Station Piers
family: stations
code: art/stations.py
source: design/station-sprites.js
---
## Job
The harbour: safety, trade, repair, respawn. From above it reads as "land here" first.

## Look
150 cells across, under the play plane (top at z = -1.5): a long spine with piers to both sides, berths between them, cranes over the berths; the dock is the spine middle (Open Docks). Concrete grey (`station_*`), rust trim, dark runways; towers, hab blocks, cranes, tanks, radiators, solar wings made from one set of station parts.

## Never
A glowing hull, anything above the keels of ships flying over it (more than about 0.5 cell).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 144.3 x 150 x 2.95 cells (across x along x height); lowest z -3.9, highest z -0.95.
- Triangles: 13988.
- Materials by surface area: `station_grey` 42%, `station_white` 28%, `station_dark` 11%, `runway` 7%, `trim_orange` 3%, `metal_light` 2%, `furn_yellow` 2%, `metal_mid` 1%.
- Anchors: dock x1.
### Top view (front = top row, one character = 12.03 x 12.5 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.90 up in steps of 0.33.
```
565656656565
565655556565
565655556565
565655556565
555579975555
...577775...
...577775...
555577775555
565655556565
565655556565
565655556565
565656656565
```
Paint map of what is seen from above:
```
aaadaaacdadc
daadadacdaad
adacdcaadadd
cdadaaacaadd
...efaafe...
...cffbfc...
...ckffkc...
...efaffe.i.
dcadaddddaad
adaaaaadaadd
caaaaadddaad
cdaadaaacadd
```
Key: `a` = `station_white`, `b` = `runway`, `c` = `station_dark`, `d` = `metal_light`, `e` = `solar`, `f` = `hazard`, `i` = `station_grey`, `k` = `metal_mid`.

### Anchors (x, y, z in cells)
- `dock_0` at (0.00, 0.00, -1.50)

### Lit faces (the only glow)
- `lamp_y`: 216 faces, e.g. (-12.8,21.1) (-9.6,21.1) (-6.4,21.1) (-3.2,21.1) (0.0,21.1) (3.2,21.1) (6.4,21.1) (9.6,21.1) (12.8,21.1) (-12.9,21.0) ...
- `lamp_r`: 102 faces, e.g. (-72.0,72.2) (72.0,72.2) (-72.2,72.0) (-72.0,72.0) (-72.0,72.0) (-71.8,72.0) (71.8,72.0) (72.0,72.0) (72.0,72.0) (72.2,72.0) ...
- `window`: 40 faces, e.g. (-3.0,74.0) (-2.3,74.0) (-1.6,74.0) (-0.8,74.0) (-0.1,74.0) (0.6,74.0) (1.3,74.0) (2.0,74.0) (2.8,74.0) (3.5,74.0) ...
- `window_cool`: 36 faces, e.g. (0.0,23.3) (-0.2,23.0) (0.0,23.0) (0.0,23.0) (0.2,23.0) (0.0,22.8) (-1.3,22.5) (1.3,22.5) (-1.6,22.3) (-1.3,22.3) ...
- `glass_dark`: 7 faces, e.g. (0.0,23.0) (-1.3,22.2) (1.3,22.2) (0.0,21.5) (-1.3,20.8) (1.3,20.8) (0.0,20.0)
<!-- measured:end -->
