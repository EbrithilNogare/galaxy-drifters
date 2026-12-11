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
<!-- measured:end -->
