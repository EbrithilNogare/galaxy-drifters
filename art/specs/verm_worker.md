---
id: verm_worker
name: Verm Worker
family: races
code: art/race_verm.py
---
## Job
The burrow hauler: nine segments, the middle five swollen into cargo bulbs.

## Look in one line
Nine segments in a line, the five middle ones swelling like beads, the head with short jaws.

## Size
About 7 cells long, 2.4 wide, 1.2 high. About 700 triangles.

## Layout
1. **Segments:** nine barrels 0.8 long, radius 0.5 at the ends and 1.1 in the swollen middle five, alternating colours.
2. **Joints:** a glowing ring between the segments.
3. **Head:** a bigger first segment with two short jaws.

## Colour and light
Segments `verm_2`/`verm_3`, head `verm_1`; `verm_glow` in the joints.

## Anchors
`laser` at the jaws; `engine` at the tail.

## Never
Boxes.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.2 x 7.79 x 2.2 cells (across x along x height); lowest z -0.55, highest z 1.65.
- Triangles: 816.
- Materials by surface area: `verm_2` 35%, `verm_glow` 32%, `verm_3` 32%, `verm_1` 2%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.73 x 0.65 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.55 up in steps of 0.24.
```
444
666
676
676
787
797
797
797
797
787
676
464
```
Paint map of what is seen from above:
```
b.b
.a.
.a.
.b.
.a.
bbb
aba
bab
.b.
.a.
.b.
.a.
```
Key: `a` = `verm_2`, `b` = `verm_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.30, 0.50)
- `laser_0` at (0.00, 3.90, 0.50)

### Lit faces (the only glow)
- `verm_glow`: 90 faces, e.g. (0.0,2.7) (-0.4,2.6) (-0.4,2.6) (-0.2,2.6) (-0.2,2.6) (0.0,2.6) (0.2,2.6) (0.2,2.6) (0.4,2.6) (0.4,2.6) ...
<!-- measured:end -->
