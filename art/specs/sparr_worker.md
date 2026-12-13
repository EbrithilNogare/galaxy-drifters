---
id: sparr_worker
name: Sparr Worker
family: races
code: art/race_sparr.py
---
## Job
The beam hauler: a long truss with four cargo pods hung on cables.

## Look in one line
A long truss beam of five frames with four pods slung beside and below it on cables.

## Size
About 7 cells long, 3.8 wide, 1.6 high. About 900 triangles.

## Layout
1. **Beam:** five triangular frames of radius 0.8 at y 3.2, 1.6, 0, -1.6, -3.2, struts and diagonals as the scout.
2. **Pods:** four faceted ellipsoids (0.7 x 1.2) at x +-1.7, y 1.6 and -1.6 (z -0.2), each hung from the beam by two cables.
3. **Node lights:** a bead on every node of the end frames.

## Colour and light
As the scout.

## Anchors
`laser` at the front frame; `engine` at the rear frame.

## Never
Walls.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.73 x 6.61 x 2.43 cells (across x along x height); lowest z -0.5, highest z 1.93.
- Triangles: 809.
- Materials by surface area: `sparr_1` 58%, `sparr_2` 40%, `sparr_3` 1%, `sparr_glow` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.53 x 0.55 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.50 up in steps of 0.27.
```
.24494.2.
343...343
442484242
454494354
343...343
.24494.2.
.2.484.2.
343...343
454494354
443484243
332...333
.24494.2.
```
Paint map of what is seen from above:
```
....b....
aa.bbb.aa
aaa...aaa
aaa.b.aaa
aa.bbb.aa
....b....
.a.....a.
aa.bbb.aa
aaa.b.aaa
aaa...aaa
aa.bbb.aa
....b....
```
Key: `a` = `sparr_1`, `b` = `sparr_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.20, 1.00)
- `laser_0` at (0.00, 3.20, 1.80)

### Lit faces (the only glow)
- `sparr_glow`: 36 faces, e.g. (-0.7,3.2) (-0.7,3.2) (-0.7,3.2) (-0.7,3.2) (-0.7,3.2) (-0.7,3.2) (-0.0,3.2) (-0.0,3.2) (-0.0,3.2) (-0.0,3.2) ...
<!-- measured:end -->
