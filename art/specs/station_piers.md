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
<!-- measured:end -->
