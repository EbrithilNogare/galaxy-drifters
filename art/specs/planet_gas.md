---
id: planet_gas
name: Planet Gas
family: space
code: art/space.py
---
## Job
Background: where you are. Dull and simple, so ships and rocks stand out.

## Look
A banded gas giant on 1,280 small faces, flat colour patches, no textures. Fourteen bands in the four sands (`sand_1` to `sand_4`, neighbours always differ) round the axis along +Y, so the camera from above sees stripes; the band edges are wavy (noise moves the edge a little), and one oval storm (about 30 by 16 degrees, a light `sand_4` core with a dark `sand_3` rim) sits south of the middle.

## Never
Detail that competes with ships, glow.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 8.4 x 8.4 x 8.4 cells (across x along x height); lowest z -4.2, highest z 4.2.
- Triangles: 1280.
- Materials by surface area: `sand_4` 29%, `sand_3` 29%, `sand_1` 21%, `sand_2` 21%.
- Anchors: none.
### Top view (front = top row, one character = 0.7 x 0.7 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.20 up in steps of 0.93.
```
..56666665..
.5667777765.
567788887765
677888888775
678888888876
678888988876
678888888876
678888888876
677888888775
567788887765
.5667777765.
..56666665..
```
Paint map of what is seen from above:
```
......c.....
...bccccb...
..aaabbbba..
.cccaccacac.
.bcbbbbbbbb.
.abaaaaaaaab
.ddddbddddda
.ababaabaaa.
.bbbcaacbcb.
..ccbbbbcb..
...aaaaab...
......a.....
```
Key: `a` = `sand_4`, `b` = `sand_3`, `c` = `sand_1`, `d` = `sand_2`.
<!-- measured:end -->
