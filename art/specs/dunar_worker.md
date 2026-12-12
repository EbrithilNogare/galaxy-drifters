---
id: dunar_worker
name: Dunar Worker
family: races
code: art/race_dunar.py
---
## Job
The sand hauler: a big dune carrying a smaller one, the cargo buried between their horns.

## Look in one line
A large crescent dune with a smaller dune riding in its lee, a flat sand lid between the horns.

## Size
About 7 cells long, 6.5 wide, 1.0 high. About 600 triangles.

## Layout
1. **Big dune:** the scout's crescent scaled to 7 long and 6.5 wide, four terraces up to 1.0.
2. **Small dune:** a crescent 3 long, 3 wide, 0.7 high, sitting in the notch.
3. **Lid:** a flat sand-coloured plate (2.2 x 1.2, 0.1 thick) in the lee hollow, `dunar_2`, with a glowing seam.

## Colour and light
Terraces `dunar_1` to `dunar_3`; `dunar_glow` on both crests and the lid seam.

## Anchors
`laser` at the nose (0, 3.5, 0.4); `engine` between the horns (0, -1.0, 0.3).

## Never
Boxes, windows.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.5 x 7 x 1.26 cells (across x along x height); lowest z 0, highest z 1.26.
- Triangles: 556.
- Materials by surface area: `dunar_2` 44%, `dunar_1` 29%, `dunar_3` 25%, `dunar_glow` 2%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.59 x 0.58 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.14.
```
.....7.....
..7.....7..
...........
...........
57...7...75
..77.8.77..
...88088...
.7.88888.7.
7...838..77
.738...937.
7..6...6..7
0.........0
```
Paint map of what is seen from above:
```
....b.b....
...........
...........
.b.......b.
....d.d....
....b.b....
bd.bbabb.db
..b.d.d.b..
.d.bbbbb.d.
b..b...b..b
.b.......b.
...........
```
Key: `a` = `dunar_2`, `b` = `dunar_1`, `d` = `dunar_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.00, 0.30)
- `laser_0` at (0.00, 3.20, 0.40)

### Lit faces (the only glow)
- `dunar_glow`: 90 faces, e.g. (0.0,0.7) (0.0,0.7) (-0.8,0.5) (0.8,0.5) (-0.8,0.4) (-0.8,0.4) (-0.8,0.4) (0.8,0.4) (0.8,0.4) (0.8,0.4) ...
<!-- measured:end -->
