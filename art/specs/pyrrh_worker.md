---
id: pyrrh_worker
name: Pyrrh Worker
family: races
code: art/race_pyrrh.py
---
## Job
The crust hauler: a bigger plate field with one great slab in the middle as the hold.

## Look in one line
Twelve slabs round one big central slab, the gaps glowing, a ridge of dark cargo blocks on the big slab.

## Size
About 7 cells long, 5.2 wide, 1.0 high. About 600 triangles.

## Layout
1. **Plate field:** twelve irregular slabs inside an ellipse 7 x 5.2, 0.4 to 0.9 high; the middle slab is the biggest (about 2 x 2.6), 0.9 high.
2. **Cargo:** three dark blocks (0.6) on the middle slab.
3. **Lava plate:** as the scout.

## Colour and light
Slabs `pyrrh_1` to `pyrrh_3`; `pyrrh_glow` in the gaps.

## Anchors
`laser` at the front slab; `engine` at the rear.

## Never
Smooth shapes.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 7 x 5.2 x 1.7 cells (across x along x height); lowest z -0.1, highest z 1.6.
- Triangles: 300.
- Materials by surface area: `pyrrh_1` 53%, `pyrrh_glow` 39%, `pyrrh_3` 7%, `pyrrh_2` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.58 x 0.58 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.10 up in steps of 0.19.
```
..4.4403.3..
.2........4.
............
2..299995..4
2...99..5..4
2..5.9995..4
2....99....5
.2........5.
..2.23.3.5..
```
Paint map of what is seen from above:
```
............
....c..b....
............
.b...d....c.
......a.....
.....d......
.........c..
...b...b....
............
```
Key: `a` = `pyrrh_glow`, `b` = `pyrrh_1`, `c` = `pyrrh_3`, `d` = `pyrrh_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.20, 0.00)
- `laser_0` at (0.00, 3.20, 0.70)

### Lit faces (the only glow)
- `pyrrh_glow`: 22 faces, e.g. (-0.5,2.5) (0.5,2.5) (-1.6,2.3) (1.6,2.3) (-2.4,1.8) (2.4,1.8) (-3.1,1.2) (3.1,1.2) (-3.4,0.4) (3.4,0.4) ...
<!-- measured:end -->
