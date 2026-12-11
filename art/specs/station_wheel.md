---
id: station_wheel
name: Station Wheel
family: stations
code: art/stations.py
source: design/station-sprites.js
---
## Job
The harbour: safety, trade, repair, respawn. From above it reads as "land here" first.

## Look
150 cells across, under the play plane (top at z = -1.5): a ring of hab blocks on four truss spokes round a hub; the dock is the hub. Concrete grey (`station_*`), rust trim, dark runways; towers, hab blocks, cranes, tanks, radiators, solar wings made from one set of station parts.

## Never
A glowing hull, anything above the keels of ships flying over it (more than about 0.5 cell).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 150.2 x 127.69 x 3.15 cells (across x along x height); lowest z -4.1, highest z -0.95.
- Triangles: 10292.
- Materials by surface area: `station_white` 43%, `station_grey` 32%, `station_dark` 10%, `runway` 5%, `trim_orange` 3%, `metal_light` 2%, `metal_mid` 1%, `solar` 1%.
- Anchors: dock x1.
### Top view (front = top row, one character = 12.52 x 12.77 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.10 up in steps of 0.35.
```
...777777...
..777..777..
.7756996577.
.77.7997.77.
676677776676
676677776676
.77.7777.77.
.77566.6577.
..777..777..
...777777...
```
Paint map of what is seen from above:
```
...kaaaak...
..fa...eaf..
.ka.aooa.ak.
.a..ceai..a.
caaaggagccac
caccegbgaaac
.a..iggc..a.
.ka.al.a.ak.
..fae...af..
...kaaaak...
```
Key: `a` = `station_white`, `b` = `runway`, `c` = `station_dark`, `e` = `metal_light`, `f` = `trim_orange`, `g` = `hazard`, `i` = `furn_yellow`, `k` = `window`, `l` = `metal_mid`, `o` = `window_cool`.

### Anchors (x, y, z in cells)
- `dock_0` at (0.00, 0.00, -1.50)

### Lit faces (the only glow)
- `window`: 312 faces, e.g. (-3.1,61.7) (3.1,61.7) (-4.5,61.6) (4.5,61.6) (-5.9,61.5) (5.9,61.5) (-7.4,61.3) (7.4,61.3) (-8.8,61.1) (8.8,61.1) ...
- `lamp_y`: 216 faces, e.g. (-3.2,21.4) (3.2,21.4) (-3.3,21.3) (-3.2,21.3) (-3.2,21.3) (-3.1,21.3) (3.1,21.3) (3.2,21.3) (3.2,21.3) (3.3,21.3) ...
- `window_cool`: 36 faces, e.g. (0.0,27.3) (-0.2,27.0) (0.0,27.0) (0.0,27.0) (0.2,27.0) (0.0,26.8) (-1.3,26.5) (1.3,26.5) (-1.6,26.3) (-1.3,26.3) ...
- `glass_dark`: 7 faces, e.g. (0.0,27.0) (-1.3,26.2) (1.3,26.2) (0.0,25.5) (-1.3,24.8) (1.3,24.8) (0.0,24.0)
- `lamp_r`: 6 faces, e.g. (-0.1,25.5) (0.0,25.5) (0.0,25.5) (0.0,25.5) (0.0,25.5) (0.1,25.5)
<!-- measured:end -->
