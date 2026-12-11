---
id: astation_oolm
name: Oolm Station
family: aliens
code: art/aliens.py
---
## Job
The station of one species: sell, buy, save, respawn.

## Look
The species' shape rule at station size (150 cells) with a dock in the middle: a bell colony, soft jellies that pulse and split: faceted hexagonal bells with a skirt and trailing strips, a dim accent core inside.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 148.62 x 146.3 x 13.43 cells (across x along x height); lowest z -13.09, highest z 0.34.
- Triangles: 1928.
- Materials by surface area: `oolm_1` 51%, `oolm_2` 26%, `oolm_3` 22%, `oolm_glow` 1%.
- Anchors: dock x1.
### Top view (front = top row, one character = 12.38 x 12.19 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -13.09 up in steps of 1.49.
```
...44565....
..076586660.
.4446732670.
176.68585355
.45756275586
66366..68765
68576..68775
256866.65597
288358375554
17745722684.
.0.77376561.
...44266....
```
Paint map of what is seen from above:
```
...acaba....
...bbabaaa..
.aabaacabba.
abb.ababacaa
.aabaa.baabb
bbcac..abaaa
bbca.a..baba
.acbaa.baaba
cbbcabcbacac
abaaaaa.bba.
...bbabaaac.
...aaaba....
```
Key: `a` = `oolm_2`, `b` = `oolm_3`, `c` = `oolm_1`.

### Anchors (x, y, z in cells)
- `dock_0` at (0.00, 0.00, -3.30)

### Lit faces (the only glow)
- `oolm_glow`: 144 faces, e.g. (7.7,60.4) (6.9,60.0) (8.5,60.0) (7.7,59.5) (7.7,59.5) (6.9,59.0) (8.5,59.0) (7.7,58.6) (-25.7,55.0) (-26.4,54.6) ...
<!-- measured:end -->
