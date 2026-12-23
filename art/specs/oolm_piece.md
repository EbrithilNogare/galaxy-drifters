---
id: oolm_piece
name: Torn Gel
family: aliens
code: art/aliens.py
---
## Job
A piece of Ullo, the Oolm boss, torn off by a strong hit. It swims back to him and heals him unless you burn it, so it must be told from an Oolm scout at a glance: hurt, not hunting.

## Look
A lopsided dark bell with two smaller buds on its flanks. Its front is an open wound: light runs out between ragged splinters of skin. Behind it hang four tatters of uneven length.

## Never
Guns. A clean, even bell like the scouts. More than 900 triangles.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.13 x 6.47 x 2.16 cells (across x along x height); lowest z -0.85, highest z 1.31.
- Triangles: 667.
- Materials by surface area: `oolm_1` 38%, `oolm_2` 33%, `oolm_3` 22%, `oolm_glow` 7%.
- Anchors: none.
### Top view (front = top row, one character = 0.52 x 0.54 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.85 up in steps of 0.24.
```
.4..3.4.
30465443
.4575644
.5377352
2579975.
35479741
35527553
23355331
.333333.
.33333..
..33333.
.223223.
```
Paint map of what is seen from above:
```
..a.a.a.
..b.bb..
ab.cc.ba
..aa.a..
.b.aaaa.
aaaaabab
.aaa.aa.
......ab
..bb.bb.
.b.bbb..
..bb.bb.
........
```
Key: `a` = `oolm_3`, `b` = `oolm_2`, `c` = `oolm_glow`.

### Lit faces (the only glow)
- `oolm_glow`: 38 faces, e.g. (-0.0,2.2) (-0.2,2.0) (-0.1,2.0) (0.1,2.0) (0.1,2.0) (0.2,2.0) (-0.1,1.9) (-0.4,1.6) (-0.3,1.6) (0.1,1.6) ...
<!-- measured:end -->
