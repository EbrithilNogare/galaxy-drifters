---
id: ringed_gas
name: Ringed Gas
family: space
code: art/space.py
---
## Job
Background: where you are. Dull and simple, so ships and rocks stand out.

## Look
A faceted ball with flat colour patches, no textures: bands round a faceted ball.

## Never
Detail that competes with ships, glow.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 15.44 x 13.94 x 7.55 cells (across x along x height); lowest z -3.78, highest z 3.78.
- Triangles: 884.
- Materials by surface area: `ring_1` 24%, `ring_2` 18%, `sand_2` 16%, `ring_3` 14%, `sand_4` 13%, `sand_1` 13%, `sand_3` 1%.
- Anchors: none.
### Top view (front = top row, one character = 1.29 x 1.27 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.78 up in steps of 0.84.
```
..0.00.11...
.00111.1222.
.11156663233
12.477764344
223688877445
333689807555
344688877666
455477766.77
55656667788.
.6667.77888.
...78.88.8..
```
Paint map of what is seen from above:
```
...c.aa.c...
..ca.bba.ac.
.aabb...ba..
c.b.ffef.bac
.ab.eeee..ba
ab.d.dddd.ba
ab..ffff.ba.
cab.eefe.bac
..ab...bbac.
.ca.abb.ac..
...c.aa.c...
```
Key: `a` = `ring_1`, `b` = `ring_2`, `c` = `ring_3`, `d` = `sand_2`, `e` = `sand_4`, `f` = `sand_1`.
<!-- measured:end -->
