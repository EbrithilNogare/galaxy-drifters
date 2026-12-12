---
id: helio_scout
name: Helio Scout
family: races
code: art/race_helio.py
---
## Job
The smallest Helio ship: a six-petal mirror flower around one bright point.

## Look in one line
Six flat mirror petals tilted up round a small golden focus on a short mast.

## Size
About 4 cells across, 1.3 high. About 300 triangles.

## Layout
1. **Petals:** six elongated flat plates 1.6 long and 0.9 wide, pivoting at radius 0.35 from the centre, each tilted up 28 degrees at its outer end, 0.06 thick, turned 60 degrees apart.
2. **Frame:** a thin ring (radius 0.35) under the pivots, `helio_1`.
3. **Focus:** a faceted sphere of radius 0.2 on a mast 0.9 high, glowing.

## Colour and light
Petals `helio_3` with `helio_2` backs, frame and mast `helio_1`; the only light is `helio_glow` at the focus.

## Anchors
`laser` at the focus (0, 0, 1.0); `engine` at the rear petal (0, -1.2, 0.2).

## Never
Hard rectangular plates.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.32 x 3.53 x 1.05 cells (across x along x height); lowest z 0.15, highest z 1.2.
- Triangles: 296.
- Materials by surface area: `helio_3` 60%, `helio_2` 33%, `helio_1` 6%, `helio_glow` 2%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.3 x 0.29 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.15 up in steps of 0.12.
```
....8.8....
...........
87.44.44.78
8..4...4..8
....222....
.44.698.44.
.44.282.44.
....222....
8..4...4..8
87.44.44.78
...........
....8.8....
```
Paint map of what is seen from above:
```
...........
...........
.....a.....
...........
..a.....a..
.....c.....
.....b.....
..a.....a..
...........
.....a.....
...........
...........
```
Key: `a` = `helio_3`, `b` = `helio_1`, `c` = `helio_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.20, 0.20)
- `laser_0` at (0.00, 0.00, 1.00)

### Lit faces (the only glow)
- `helio_glow`: 20 faces, e.g. (-0.1,0.1) (-0.1,0.1) (-0.0,0.1) (-0.0,0.1) (0.0,0.1) (0.0,0.1) (0.1,0.1) (0.1,0.1) (-0.2,0.0) (-0.1,0.0) ...
<!-- measured:end -->
