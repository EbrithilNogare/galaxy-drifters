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
<!-- measured:end -->
