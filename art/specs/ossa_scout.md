---
id: ossa_scout
name: Ossa Scout
family: races
code: art/race_ossa.py
---
## Job
The smallest Ossa ship: a skull with a short spine, a hunter that bites.

## Look in one line
A bone skull with a hooked snout, two glowing eye sockets and a toothed jaw, trailing four vertebrae.

## Size
About 4 cells long, 1.8 wide, 0.9 high. About 350 triangles.

## Layout
1. **Skull:** a wedge 1.7 long, 1.5 wide at the back, narrowing to a hooked snout, 0.55 high, with a ridge crest on top.
2. **Eye sockets:** two small hexagonal glowing pits (radius 0.18) at x +-0.4, 0.5 from the skull back.
3. **Jaw:** a lower plate under the skull with five small tooth blades along each side, pointing forward.
4. **Spine:** four vertebrae behind the skull, discs of radius 0.4, 0.35, 0.3 and 0.22, 0.15 apart, each with a small spike on top.

## Colour and light
Skull `ossa_3`, jaw and teeth `ossa_3`, vertebrae `ossa_2` with `ossa_3` spikes, shadows `ossa_1`; the only light is `ossa_glow` in the eyes and the last vertebra.

## Anchors
`laser` at the snout (0, 2.0, 0.2); `engine` at the last vertebra (0, -2.0, 0.2).

## Never
Windows, metal plates, any smooth round hull: it is bone.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.5 x 4.2 x 1.12 cells (across x along x height); lowest z -0.27, highest z 0.85.
- Triangles: 400.
- Materials by surface area: `ossa_3` 47%, `ossa_2` 41%, `ossa_1` 9%, `ossa_glow` 3%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.38 x 0.35 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.27 up in steps of 0.12.
```
2882
6..6
2..2
6666
6886
....
5994
.88.
.78.
.67.
.66.
.44.
```
Paint map of what is seen from above:
```
b..b
b..b
b.ab
c..c
....
....
.aa.
.ad.
.aa.
.aa.
.aa.
..c.
```
Key: `a` = `ossa_2`, `b` = `ossa_3`, `c` = `ossa_glow`, `d` = `ossa_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -2.00, 0.20)
- `laser_0` at (0.00, 2.00, 0.20)

### Lit faces (the only glow)
- `ossa_glow`: 24 faces, e.g. (-0.5,1.1) (0.5,1.1) (-0.6,1.0) (-0.3,1.0) (0.3,1.0) (0.6,1.0) (-0.5,0.9) (-0.4,0.9) (0.4,0.9) (0.5,0.9) ...
<!-- measured:end -->
