---
id: pyrrh_scout
name: Pyrrh Scout
family: races
code: art/race_pyrrh.py
---
## Job
The smallest Pyrrh ship: a few slabs of cooled crust held apart by the lava under them.

## Look in one line
Six dark slabs of crust floating a hand's width apart over a glowing lava plate, the gaps lit orange.

## Size
About 4 cells long, 3 wide, 0.7 high. About 250 triangles.

## Layout
1. **Slabs:** six irregular polygons (a cracked ellipse 4 long, 3 wide, cut by six seed points), each pulled in 0.07 from its neighbours, 0.3 to 0.7 high, flat topped (slivers are left out).
2. **Lava plate:** one glowing plate under them, 0.1 thick, at z -0.1; only the gaps show it.

## Colour and light
Slabs `pyrrh_1`, `pyrrh_2` and `pyrrh_3` by height; the only light is `pyrrh_glow` in the gaps.

## Anchors
`laser` on the front slab (0, 1.8, 0.7); `engine` at the rear (0, -1.7, 0).

## Never
Smooth round shapes, windows.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 3 x 0.7 cells (across x along x height); lowest z -0.1, highest z 0.6.
- Triangles: 232.
- Materials by surface area: `pyrrh_1` 46%, `pyrrh_glow` 41%, `pyrrh_2` 13%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.33 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.10 up in steps of 0.08.
```
..1.9.99.1..
.18......99.
88..89....8.
7..8...9...8
7......58..8
7..8.......8
.7.....88.8.
.88......81.
..1.88.881..
```
Paint map of what is seen from above:
```
............
...b...b....
............
............
.....ca.....
.b........b.
............
.....b......
............
```
Key: `a` = `pyrrh_glow`, `b` = `pyrrh_2`, `c` = `pyrrh_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.70, 0.00)
- `laser_0` at (0.00, 1.80, 0.70)

### Lit faces (the only glow)
- `pyrrh_glow`: 22 faces, e.g. (-0.3,1.5) (0.3,1.5) (-0.9,1.3) (0.9,1.3) (-1.4,1.0) (1.4,1.0) (-1.8,0.7) (1.8,0.7) (-2.0,0.2) (2.0,0.2) ...
<!-- measured:end -->
