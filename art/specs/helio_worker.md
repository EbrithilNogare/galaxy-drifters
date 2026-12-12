---
id: helio_worker
name: Helio Worker
family: races
code: art/race_helio.py
---
## Job
The sun-hauler: eight larger petals cupping a cargo drum under the focus.

## Look in one line
Eight mirror petals in a bowl round a central drum with a golden focus on top.

## Size
About 7 cells across, 2.0 high. About 800 triangles.

## Layout
1. **Petals:** eight, 2.9 long and 1.4 wide, pivot radius 0.7, tilted 24 degrees, a `helio_2` frame round each.
2. **Drum:** a cylinder of radius 0.9, 1.0 high, `helio_1` with a `helio_2` band, in the middle below the petals.
3. **Focus:** a sphere 0.3 radius on a mast above the drum, glowing.

## Colour and light
As the scout.

## Anchors
`laser` at the focus; `engine` at the rear petal.

## Never
Boxes.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.7 x 6.7 x 2 cells (across x along x height); lowest z 0.1, highest z 2.1.
- Triangles: 412.
- Materials by surface area: `helio_3` 55%, `helio_2` 36%, `helio_1` 8%, `helio_glow` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.56 x 0.56 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.10 up in steps of 0.22.
```
.....77.....
..7......7..
.7..4444..7.
....4..4....
..44424444..
7.4.4894.4.7
7.4.2882.4.7
..44424444..
....4..4....
.7..4444..7.
..7......7..
.....77.....
```
Paint map of what is seen from above:
```
............
............
......a.....
...a....a...
............
..a..cc.....
.....bb..a..
............
...a....a...
.....a......
............
............
```
Key: `a` = `helio_3`, `b` = `helio_2`, `c` = `helio_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.00, 0.50)
- `laser_0` at (0.00, 0.00, 1.80)

### Lit faces (the only glow)
- `helio_glow`: 20 faces, e.g. (-0.1,0.2) (0.1,0.2) (-0.2,0.1) (-0.1,0.1) (-0.0,0.1) (0.0,0.1) (0.1,0.1) (0.2,0.1) (-0.2,0.0) (-0.1,0.0) ...
<!-- measured:end -->
