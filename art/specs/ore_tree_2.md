---
id: ore_tree_2
name: Copper Tree 2
family: ores
code: art/ores.py
---
## Job
Copper (tier 2): the first ore that looks grown, not broken.

## Look
A low, small lump of dark stone (`basalt`) that short copper trees grow out of on all sides: bare metal branches (`ore_copper`), every branch forking twice, the tips turned green-blue (`vein`, ends `vein_hot`). The user: less rock, shorter trees than the example. The poor size: fewest of everything.

## Never
Long bare trunks, more stone than tree, round branches.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.78 x 2 x 1.06 cells (across x along x height); lowest z -0.09, highest z 0.98.
- Triangles: 588.
- Materials by surface area: `vein` 37%, `ore_copper` 34%, `basalt` 27%, `vein_hot` 2%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.16 x 0.17 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.09 up in steps of 0.12.
```
...5555....
..544445...
..4.43.....
56.0001.66.
65.12202556
65422982457
65323882457
56.12221066
.5..1010.6.
....434....
..4544454..
....5554...
```
Paint map of what is seen from above:
```
....aaa....
...aabaa...
...abb.....
...ccb.....
aa..ccc..ad
abbb.ccbbba
abbcccccbba
.a.ccccc.aa
.....b.....
....bbb....
...a.baa...
....aaa....
```
Key: `a` = `vein`, `b` = `ore_copper`, `c` = `basalt`, `d` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.98)

### Lit faces (the only glow)
- `vein`: 120 faces, e.g. (-0.2,0.9) (-0.1,0.9) (-0.1,0.9) (-0.0,0.9) (-0.0,0.9) (0.0,0.9) (0.0,0.9) (0.1,0.9) (0.2,0.9) (-0.3,0.8) ...
- `vein_hot`: 30 faces, e.g. (0.0,1.0) (0.2,1.0) (-0.3,0.9) (-0.2,0.9) (0.4,0.8) (-0.5,0.7) (-0.7,0.4) (0.6,0.4) (-0.9,0.2) (0.8,0.2) ...
<!-- measured:end -->
