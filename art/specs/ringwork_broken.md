---
id: ringwork_broken
name: Ringwork Broken
family: space
code: art/space.py
---
## Job
The ring the Sunlighters built round the black hole of the Leaving, broken long ago. It tells the player, before any word does, that somebody came this way and left.

## Look
A ring of twelve exact sides, far wider than the hole, of the pale stone of the Sunlighter base (`sl_stone*`). Each side is a dark slab with a broad pale terrace outside and a narrow one inside; between them, sunk, one cold white line of light (`sl_glow`) runs from side to side. A thin slab floats outside each side with an exact gap, and from the middle of each a monolith points at the hole.
Three sides are gone from the south-east. The two beside the gap hang loose and dark with torn ends, the pieces of the lost ones drift outward among splinters, and one falls toward the hole.

## Never
Windows, doors, rust, hexagon sockets, or any damage on the sides that still stand: they are perfect, which makes the gap strange.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 73.58 x 80.19 x 9.18 cells (across x along x height); lowest z -8.53, highest z 0.66.
- Triangles: 1628.
- Materials by surface area: `sl_stone_dark` 60%, `sl_stone` 29%, `sl_stone_light` 9%, `sl_glow` 2%.
- Anchors: none.
### Top view (front = top row, one character = 6.69 x 6.68 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -8.53 up in steps of 1.02.
```
...88.8....
.8.8888887.
..88.8888..
888.....8.8
88.......88
.88.....777
888.....177
.88...67145
.888.144687
.7.8.75189.
...8.86075.
.....150...
```
Paint map of what is seen from above:
```
..c.aaac...
..bacccab..
cbac.cccac.
.ac.....ca.
ac.......a.
acc.....cab
acc.....cbb
cac...abcca
.bac.bcc...
..ca.bccca.
......ab...
.....bc....
```
Key: `a` = `sl_stone_dark`, `b` = `sl_stone_light`, `c` = `sl_stone`.

### Lit faces (the only glow)
- `sl_glow`: 42 faces, e.g. (0.0,28.6) (-7.2,28.5) (0.0,28.5) (0.0,28.5) (7.2,28.5) (-8.0,28.2) (0.0,28.2) (8.0,28.2) (-14.3,24.8) (14.3,24.8) ...
<!-- measured:end -->
