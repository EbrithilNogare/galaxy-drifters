---
id: base_sunlighter
name: Base Sunlighter
family: stations
code: art/stations.py
---
## Job
The Sunlighter base: a system too perfect to be natural.

## Look
The only perfect geometry: nested hexagonal rings and long flat monolith slabs, aligned, floating apart with exact gaps, a dark well in a dais in the middle. Pale weathered stone (`sl_stone*`), one cold white line of light (`sl_glow`) through it. 200 cells.

## Never
Windows, doors, anything at human size, any imperfection.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 194.4 x 200 x 3.22 cells (across x along x height); lowest z -3.2, highest z 0.02.
- Triangles: 360.
- Materials by surface area: `sl_stone_dark` 55%, `sl_stone` 29%, `sl_stone_light` 15%, `sl_glow` 1%.
- Anchors: dock x1.
### Top view (front = top row, one character = 16.2 x 16.67 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.20 up in steps of 0.36.
```
..22.88.22..
...2....2...
...558855...
....5885....
..88877888..
255779977552
255779977552
..88877888..
....5885....
...558855...
...2....2...
..22.88.22..
```
Paint map of what is seen from above:
```
............
......a.....
......a.....
.a....b...b.
...a..a.b...
....aaab....
....baba....
...b..a.a...
.b....b...a.
......a.....
......a.....
............
```
Key: `a` = `sl_stone`, `b` = `sl_stone_light`.

### Anchors (x, y, z in cells)
- `dock_0` at (0.00, 0.00, 0.00)

### Lit faces (the only glow)
- `sl_glow`: 6 faces, e.g. (0.0,100.0) (-0.3,0.0) (0.0,0.0) (0.0,0.0) (0.3,0.0) (0.0,-100.0)
<!-- measured:end -->
