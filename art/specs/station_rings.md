---
id: station_rings
name: Station Rings
family: stations
code: art/stations.py
source: design/station-sprites.js
---
## Job
The harbour: safety, trade, repair, respawn. From above it reads as "land here" first.

## Look
150 cells across, under the play plane (top at z = -1.5): two rings side by side, joined by a long dock in the middle (Twin Ring). Concrete grey (`station_*`), rust trim, dark runways; towers, hab blocks, cranes, tanks, radiators, solar wings made from one set of station parts.

## Never
A glowing hull, anything above the keels of ships flying over it (more than about 0.5 cell).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 152.29 x 148 x 2.85 cells (across x along x height); lowest z -4, highest z -1.15.
- Triangles: 13368.
- Materials by surface area: `station_white` 37%, `station_grey` 29%, `station_dark` 15%, `solar` 5%, `runway` 4%, `trim_orange` 3%, `metal_light` 2%, `metal_mid` 2%.
- Anchors: dock x1.
### Top view (front = top row, one character = 12.69 x 12.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.00 up in steps of 0.32.
```
.....66.....
.....66.....
.....66.....
.7777667777.
777778877777
769678876967
769678876967
777778877777
.7777667777.
.....66.....
.....66.....
.....66.....
```
Paint map of what is seen from above:
```
.....cc.....
.....cc.....
.....cc.....
.faafccfaaf.
aa.aaddaa.aa
acacahbacaca
acncahhacnca
aa.aaddaa.aa
.faafccfaaf.
.....cc.....
.....cc.....
.....cc.....
```
Key: `a` = `station_white`, `b` = `runway`, `c` = `station_dark`, `d` = `solar`, `f` = `trim_orange`, `h` = `hazard`, `n` = `window_cool`.

### Anchors (x, y, z in cells)
- `dock_0` at (0.00, 0.00, -1.50)

### Lit faces (the only glow)
- `window`: 256 faces, e.g. (-43.6,31.7) (-40.4,31.7) (40.4,31.7) (43.6,31.7) (-44.9,31.6) (-39.1,31.6) (39.1,31.6) (44.9,31.6) (-46.2,31.5) (-37.8,31.5) ...
- `lamp_y`: 168 faces, e.g. (-4.8,21.1) (-1.6,21.1) (1.6,21.1) (4.8,21.1) (-4.9,21.0) (-4.8,21.0) (-4.8,21.0) (-4.7,21.0) (-1.7,21.0) (-1.6,21.0) ...
- `window_cool`: 72 faces, e.g. (-42.0,1.8) (42.0,1.8) (-42.2,1.5) (-42.0,1.5) (-42.0,1.5) (-41.8,1.5) (41.8,1.5) (42.0,1.5) (42.0,1.5) (42.2,1.5) ...
- `glass_dark`: 14 faces, e.g. (-42.0,1.5) (42.0,1.5) (-43.3,0.7) (-40.7,0.7) (40.7,0.7) (43.3,0.7) (-42.0,0.0) (42.0,0.0) (-43.3,-0.7) (-40.7,-0.7) ...
- `lamp_r`: 12 faces, e.g. (-42.0,0.1) (42.0,0.1) (-42.0,0.0) (-42.0,0.0) (-42.0,0.0) (-42.0,0.0) (42.0,0.0) (42.0,0.0) (42.0,0.0) (42.0,0.0) ...
<!-- measured:end -->
