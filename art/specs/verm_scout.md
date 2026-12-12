---
id: verm_scout
name: Verm Scout
family: races
code: art/race_verm.py
---
## Job
The smallest Verm ship: a young worm, six segments and a jaw.

## Look in one line
Six rounded segments shrinking toward the tail, a head with two curved jaws, glowing joints.

## Size
About 4 cells long, 1.6 wide, 0.8 high. About 450 triangles.

## Layout
1. **Segments:** six barrels, 0.55 long each, radius 0.7 at the head, 0.25 at the tail, alternating `verm_2` and `verm_3`.
2. **Joints:** a thin glowing ring of the segment's radius between every two segments.
3. **Head:** the first segment is bigger (radius 0.75) with two curved mandible blades, 0.9 long, in front.

## Colour and light
Segments `verm_2`/`verm_3`, head and jaws `verm_1`/`verm_3`; the only light is `verm_glow` in the joints.

## Anchors
`laser` between the jaws (0, 2.2, 0.3); `engine` at the tail (0, -2.0, 0.3).

## Never
Straight rods, windows.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.7 x 4.24 x 1.5 cells (across x along x height); lowest z -0.35, highest z 1.15.
- Triangles: 552.
- Materials by surface area: `verm_2` 36%, `verm_glow` 30%, `verm_3` 29%, `verm_1` 5%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.34 x 0.35 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.35 up in steps of 0.17.
```
.5.5.
53.35
77977
7.9.7
47874
47874
47874
46764
.676.
.666.
.666.
.555.
```
Paint map of what is seen from above:
```
.....
.b.b.
.a.a.
.a.a.
.b.b.
.b.b.
.a.a.
.aba.
.bbb.
..a..
..a..
..b..
```
Key: `a` = `verm_2`, `b` = `verm_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -2.00, 0.30)
- `laser_0` at (0.00, 2.20, 0.30)

### Lit faces (the only glow)
- `verm_glow`: 60 faces, e.g. (-0.0,1.2) (-0.5,1.1) (-0.5,1.1) (-0.2,1.1) (-0.2,1.1) (0.0,1.1) (0.2,1.1) (0.2,1.1) (0.5,1.1) (0.5,1.1) ...
<!-- measured:end -->
