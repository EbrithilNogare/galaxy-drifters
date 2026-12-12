---
id: pyrrh_warship
name: Pyrrh Warship
family: races
code: art/race_pyrrh.py
---
## Job
The war crust: a huge cracked plate field with four obsidian spires that fire.

## Look in one line
Twenty-six slabs in a cracked ellipse, four tall obsidian spires on the front slabs with glowing tips.

## Size
About 12 cells long, 9 wide, 2.4 high. About 1,200 triangles.

## Layout
1. **Plate field:** twenty-six slabs in an ellipse 12 x 9, 0.5 to 1.3 high, gaps 0.1.
2. **Spires:** four hexagonal spires 2.2 tall on the four front slabs, `pyrrh_3`, glowing at the tip.
3. **Lava plate:** as the scout.

## Colour and light
Slabs `pyrrh_1` to `pyrrh_3`; `pyrrh_glow` in the gaps and on the spire tips.

## Anchors
`laser` x4 at the spire tips; `engine` at the rear (0, -5.6, 0).

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 12 x 9 x 3.3 cells (across x along x height); lowest z -0.1, highest z 3.2.
- Triangles: 572.
- Materials by surface area: `pyrrh_1` 51%, `pyrrh_glow` 36%, `pyrrh_3` 9%, `pyrrh_2` 4%.
- Anchors: engine x1, laser x4.
### Top view (front = top row, one character = 1 x 1 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.10 up in steps of 0.37.
```
..2.338821..
.32899882.1.
..2333771...
3....171...2
3333.2233.32
3..2.......2
...23333.3..
.3........3.
..1.33.333..
```
Paint map of what is seen from above:
```
.......d....
...dba......
......a..b..
c.c.b..b....
......a.....
.cb.d.b.d.b.
............
...b.c..c...
......c.....
```
Key: `a` = `pyrrh_glow`, `b` = `pyrrh_1`, `c` = `pyrrh_3`, `d` = `pyrrh_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -5.60, 0.00)
- `laser_0` at (1.02, 3.56, 2.97)
- `laser_1` at (-0.97, 2.78, 3.20)
- `laser_2` at (-2.77, 2.76, 3.08)
- `laser_3` at (0.93, 1.59, 2.77)

### Lit faces (the only glow)
- `pyrrh_glow`: 26 faces, e.g. (-0.9,4.4) (0.9,4.4) (-2.7,4.0) (2.7,4.0) (1.0,3.6) (-4.2,3.1) (4.2,3.1) (-2.8,2.8) (-1.0,2.8) (-5.3,2.0) ...
<!-- measured:end -->
