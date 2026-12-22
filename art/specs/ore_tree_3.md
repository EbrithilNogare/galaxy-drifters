---
id: ore_tree_3
name: Copper Tree 3
family: ores
code: art/ores.py
---
## Job
Copper (tier 2): the first ore that looks grown, not broken.

## Look
A low, small lump of dark stone (`basalt`) that short copper trees grow out of on all sides: bare metal branches (`ore_copper`), every branch forking twice, the tips turned green-blue (`vein`, ends `vein_hot`). The user: less rock, shorter trees than the example. The middle size.

## Never
Long bare trunks, more stone than tree, round branches.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.91 x 3 x 1.68 cells (across x along x height); lowest z -0.14, highest z 1.55.
- Triangles: 788.
- Materials by surface area: `ore_copper` 41%, `vein` 34%, `basalt` 24%, `vein_hot` 2%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.24 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.14 up in steps of 0.19.
```
....66.5.5..
.5665564454.
.66555.3444.
.6554013.66.
544122322556
543024881455
543235981457
54.132820066
.55.42233.6.
.56555.3345.
..666564455.
....66545...
```
Paint map of what is seen from above:
```
....dd.bb...
..dbbbbbbb..
..baaa.aab..
..baaaaa..b.
.b..cccc..bb
baac.cccaaab
baaacccdcaab
bb.ccc.cc.b.
....aaca....
..baa..aabb.
..dbbbbabb..
....d.bb....
```
Key: `a` = `ore_copper`, `b` = `vein`, `c` = `basalt`, `d` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.55)

### Lit faces (the only glow)
- `vein`: 168 faces, e.g. (0.3,1.3) (0.3,1.3) (0.4,1.3) (0.4,1.3) (0.4,1.3) (0.5,1.3) (0.5,1.3) (-0.4,1.2) (-0.4,1.2) (-0.3,1.2) ...
- `vein_hot`: 42 faces, e.g. (0.4,1.5) (0.4,1.4) (-0.3,1.3) (-0.2,1.3) (-0.1,1.3) (-0.7,1.2) (0.8,1.2) (0.9,1.2) (0.1,1.1) (-1.0,1.0) ...
<!-- measured:end -->
