---
id: bruum_scout
name: Bruum Scout
family: races
code: art/race_bruum.py
---
## Job
The smallest Bruum ship: three wax cells grown together, enough to carry one builder.

## Look in one line
Three flat-topped hexagonal wax cells joined in a triangle, each open at the top with a honey glow inside.

## Size
About 4 cells long, 3.7 wide, 0.7 high. About 300 triangles.

## Layout
1. **Cells:** three hexagons of radius 1.15 (flat-topped, a vertex on +x), centres 1.15 from the middle at 90, 210 and 330 degrees, touching edge to edge. Wall 0.18 thick and 0.6 high, a floor 0.12 thick.
2. **Rims:** the wall tops are the lightest colour; the front cell's wall is 0.15 higher.
3. **Honey:** a flat glowing hexagon (radius 0.55, the rest of the floor stays wax) sits just above the floor of every cell.

## Colour and light
Floors `bruum_1`, walls `bruum_2`, rims `bruum_3`; the honey is `bruum_glow`, the only light.

## Anchors
`laser` at the front cell (0, 1.2, 0.5); `engine` between the two rear cells (0, -1.5, 0.1).

## Never
Round parts, struts, windows: a Bruum ship is nothing but hexagonal cells.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.29 x 3.72 x 0.75 cells (across x along x height); lowest z 0, highest z 0.75.
- Triangles: 264.
- Materials by surface area: `bruum_2` 61%, `bruum_1` 23%, `bruum_glow` 10%, `bruum_3` 5%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.36 x 0.37 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.08.
```
....9..9....
.....11.....
..991..199..
............
.7..9119..7.
.71.9..9.17.
............
71..1771..17
..1.1..1.1..
.7..7..7..7.
```
Paint map of what is seen from above:
```
......b.....
...b....b...
......a.....
...b....b...
...b....b...
......b.....
b....bb....b
...a....a...
b....bb....b
...b....b...
```
Key: `a` = `bruum_2`, `b` = `bruum_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.50, 0.10)
- `laser_0` at (0.00, 1.20, 0.50)

### Lit faces (the only glow)
- `bruum_glow`: 24 faces, e.g. (0.0,1.6) (-0.4,1.4) (0.4,1.4) (0.0,1.2) (0.0,1.1) (-0.4,0.9) (0.4,0.9) (0.0,0.7) (-1.0,-0.1) (1.0,-0.1) ...
<!-- measured:end -->
