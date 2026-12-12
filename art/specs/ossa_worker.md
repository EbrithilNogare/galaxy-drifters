---
id: ossa_worker
name: Ossa Worker
family: races
code: art/race_ossa.py
---
## Job
The hauler: a long spine with a rib cage cradling a bone cargo crate.

## Look in one line
A long spine of vertebrae, three pairs of curved ribs closed round a crate of stacked bone blocks, a small skull in front.

## Size
About 7 cells long, 2.8 wide, 1.2 high. About 900 triangles.

## Layout
1. **Spine:** nine vertebrae from y 3 to -3.2, radius 0.35 in the middle, 0.2 at the ends, each with a spike on top.
2. **Ribs:** three pairs at y 0.9, 0 and -0.9, each a curve of five bone segments from the spine out to x +-1.4 and back under, 1.0 high.
3. **Crate:** a stack of four bone blocks (0.7 x 0.7) inside the cage.
4. **Head:** a small skull 1.0 long at the front, with eye glows.

## Colour and light
Bone `ossa_2` and `ossa_3`, shadows `ossa_1`; `ossa_glow` in the eyes and one seam in the crate.

## Anchors
`laser` at the head (0, 3.6, 0.2); `engine` at the rear (0, -3.3, 0.2).

## Never
Flat plates, boxes made of metal.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.88 x 7.02 x 1.24 cells (across x along x height); lowest z -0.27, highest z 0.97.
- Triangles: 1212.
- Materials by surface area: `ossa_2` 50%, `ossa_3` 38%, `ossa_1` 10%, `ossa_glow` 3%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.58 x 0.58 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.27 up in steps of 0.14.
```
.262.
.565.
..6..
.474.
78987
76767
78987
78987
78787
.474.
..6..
..6..
```
Paint map of what is seen from above:
```
.aaa.
.cbc.
..b..
..b..
aa.aa
aab.a
aacaa
.aba.
aa..a
..b..
..b..
..b..
```
Key: `a` = `ossa_3`, `b` = `ossa_2`, `c` = `ossa_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.30, 0.20)
- `laser_0` at (0.00, 3.60, 0.20)

### Lit faces (the only glow)
- `ossa_glow`: 22 faces, e.g. (-0.4,3.0) (-0.3,3.0) (-0.2,3.0) (0.2,3.0) (0.3,3.0) (0.4,3.0) (-0.3,2.9) (-0.3,2.9) (0.3,2.9) (0.3,2.9) ...
<!-- measured:end -->
