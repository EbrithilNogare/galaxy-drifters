---
id: ringed_gas
name: Ringed Gas
family: space
code: art/space.py
---
## Job
Background: where you are. Dull and simple, so ships and rocks stand out.

## Look
The gas giant (radius 3.8, bands as `planet_gas`, 320 faces) tilted inside a ring system: six separate rings of flat plates (24 segments, edges a little ragged) in the three ring colours (`ring_1` to `ring_3`) from radius 4.8 to 7.8, with gaps between them, tilted 28 degrees toward the camera and turned 18 degrees.

## Never
Detail that competes with ships, glow.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 15.29 x 14.01 x 7.6 cells (across x along x height); lowest z -3.8, highest z 3.8.
- Triangles: 1472.
- Materials by surface area: `ring_2` 21%, `ring_1` 20%, `ring_3` 15%, `sand_4` 13%, `sand_3` 13%, `sand_1` 9%, `sand_2` 9%.
- Anchors: none.
### Top view (front = top row, one character = 1.27 x 1.27 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.80 up in steps of 0.84.
```
....00.11...
.0011111222.
.11155653233
122677876344
233788886445
333789887555
.44688886666
455677776777
55666677778.
.6677.7888..
...78.88....
```
Paint map of what is seen from above:
```
...b.acabc..
..acbbbbbac.
.acba..aabac
bcb.ddfd.abb
abaededffaba
abadegeddaba
abaeefdeeab.
cba.fdde.bcc
.abba.aabca.
.ba.bbbbaa..
..cbaaa.b...
```
Key: `a` = `ring_2`, `b` = `ring_1`, `c` = `ring_3`, `d` = `sand_4`, `e` = `sand_3`, `f` = `sand_1`, `g` = `sand_2`.
<!-- measured:end -->
