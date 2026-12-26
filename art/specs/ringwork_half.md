---
id: ringwork_half
name: Ringwork Half
family: space
code: art/aliens.py
---
## Job
What the Tesk are building round the star of Tessar, and what the toll pays for. A player who flies in sees a huge work in progress and who does it: patient, exact people who measure everything before they build it.

## Look
Not a circle: a square turned on its corner, the Tesk shape, far wider than the star. Its four sides are rows of equal square blocks, each block a stepped pyramid of squares inside squares, every second square turned on its corner. A taller stepped tower stands on each finished corner.
The work reads from left to right in three states. The north-west side and the corners at its ends are finished: dark blocks with pale tops and a row of small square lights toward the star. Both ends go on as bare frames: thin pale outlines of the same squares, exactly where the next blocks will lie. The rest is only marked: four small lit pegs and a thin line between them round every block that is still to come.
The next block hangs beside each open end, parallel to its place, and spare plates wait outside in an exact grid.

## Never
Torn edges, drifting splinters, anything crooked: nothing here is broken, it is only not finished (the broken ring is `ringwork_broken`, the Sunlighters'). No round shapes, human windows, hazard stripes or hexagon sockets.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 89.06 x 89.06 x 5.2 cells (across x along x height); lowest z -3, highest z 2.2.
- Triangles: 2916.
- Materials by surface area: `tesk_1` 66%, `tesk_2` 28%, `tesk_3` 5%.
- Anchors: none.
### Top view (front = top row, one character = 7.42 x 7.42 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.00 up in steps of 0.58.
```
.....88.....
....6886.5..
...36666595.
..364..40522
.664....3330
886......300
886......000
.664....0000
..503..0.0..
.59533000...
..523000....
...20000....
```
Paint map of what is seen from above:
```
.....aa.....
....aaaa.c..
...aaaaaaac.
..aaa..acac.
.aaa....cac.
aaa......ccc
aaa......ccc
.aaa....ccc.
..acc..ccc..
.caaacccc...
..cccccc....
.....cc.....
```
Key: `a` = `tesk_2`, `c` = `tesk_3`.

### Lit faces (the only glow)
- `tesk_glow`: 63 faces, e.g. (0.0,36.8) (5.0,34.7) (3.5,33.2) (2.1,31.7) (-2.9,29.0) (2.9,29.0) (-4.4,27.5) (4.4,27.5) (-5.9,26.0) (5.9,26.0) ...
<!-- measured:end -->
