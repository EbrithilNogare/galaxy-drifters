---
id: ore_tree_4
name: Copper Tree 4
family: ores
code: art/ores.py
---
## Job
Copper (tier 2): the first ore that looks grown, not broken.

## Look
A low, small lump of dark stone (`basalt`) that short copper trees grow out of on all sides: bare metal branches (`ore_copper`), every branch forking twice, the tips turned green-blue (`vein`, ends `vein_hot`). The user: less rock, shorter trees than the example. The rich size: most of everything.

## Never
Long bare trunks, more stone than tree, round branches.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 3.96 x 2.28 cells (across x along x height); lowest z -0.18, highest z 2.1.
- Triangles: 888.
- Materials by surface area: `ore_copper` 44%, `vein` 33%, `basalt` 22%, `vein_hot` 1%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.33 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.18 up in steps of 0.25.
```
...66766.4..
.5.75556455.
.66554..444.
6543.4103455
443322223445
5.0024880354
.65225981365
665422223565
.66.01134565
.64643.5556.
...4444666..
...5554.55..
```
Paint map of what is seen from above:
```
...d.bb.....
..bbb.b.bb..
.bbbaa..abb.
dba.cac..abd
b.aacccaa.bb
bb.c.cccaaab
.b.acccccaab
.baaaccac.bb
.bba.a.caab.
.dbbaa..abd.
...baabbbd..
....bbb.....
```
Key: `a` = `ore_copper`, `b` = `vein`, `c` = `basalt`, `d` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 2.10)

### Lit faces (the only glow)
- `vein`: 192 faces, e.g. (-0.4,1.7) (-0.1,1.7) (-0.1,1.7) (0.0,1.7) (0.0,1.7) (-0.4,1.6) (-0.3,1.6) (-0.3,1.6) (0.2,1.6) (0.2,1.6) ...
- `vein_hot`: 48 faces, e.g. (-0.1,1.9) (-0.3,1.8) (-0.9,1.7) (0.6,1.7) (-0.9,1.6) (0.4,1.6) (1.2,1.6) (-0.8,1.5) (-1.6,1.4) (1.5,1.4) ...
<!-- measured:end -->
