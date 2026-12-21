---
id: planet_moon
name: Planet Moon
family: space
code: art/space.py
---
## Job
Background: where you are. Dull and simple, so ships and rocks stand out.

## Look
A small grey Moon-like ball on 1,280 small faces (jitter 5 %), flat colour patches, no textures. Three greys (`moon_1`, `moon_2`, `moon_3`) from noise, three big dark plains (maria, `moon_2`), twelve craters with a dark floor and a light rim (`moon_3`, 6 to 14 degrees wide).

## Never
Detail that competes with ships, glow.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.44 x 2.47 x 2.49 cells (across x along x height); lowest z -1.24, highest z 1.25.
- Triangles: 1280.
- Materials by surface area: `moon_2` 45%, `moon_1` 36%, `moon_3` 19%.
- Anchors: none.
### Top view (front = top row, one character = 0.2 x 0.21 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.24 up in steps of 0.28.
```
...5666553..
.4667767663.
557788887653
677788888766
678888888776
678888888876
678888988775
678888888776
677788888765
.6677877766.
.4667777765.
..5556666...
```
Paint map of what is seen from above:
```
....bbb.....
...ccabaa...
.aaaaabbaa..
acabaabbaab.
bcaaaabaccab
baccccaaccaa
acbbccbbcaab
aacbcbbbbca.
.bbbbbbbacc.
.bcabbbbaaa.
..aaaabbb...
......cb....
```
Key: `a` = `moon_1`, `b` = `moon_2`, `c` = `moon_3`.
<!-- measured:end -->
