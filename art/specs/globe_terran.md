---
id: globe_terran
name: Globe Terran
family: space
code: art/space.py
---
## Job
The Earth outside the bay door in Trade, where the whole ball fills the picture.

## Look
The Earth of `planet_terran` from the same side with the same colours, made finer: a sea ball of 5,120 faces so the outline is round, coasts simplified to 0.35 degree, islands from 1 square degree on, and the land bent round the ball in steps of 5 degrees.

## Never
Another turn or other colours than `planet_terran`.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.87 x 6.82 x 6.86 cells (across x along x height); lowest z -3.43, highest z 3.43.
- Triangles: 8855.
- Materials by surface area: `ocean_shallow` 32%, `ocean_deep` 20%, `ocean` 17%, `cloud` 9%, `land` 8%, `land_dry` 4%, `land_dark` 4%, `ice` 3%.
- Anchors: none.
### Top view (front = top row, one character = 0.57 x 0.57 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.43 up in steps of 0.76.
```
..56666665..
.5677777765.
567788888765
678888888876
678888888876
678888888876
678888988876
678888888876
677888888776
567788888765
.5677777765.
..56666665..
```
Paint map of what is seen from above:
```
.....baa....
...aaaaae...
.geaaaaaaae.
.aaaaaaacae.
baacaaaaaae.
gaaabaaaaehh
gaaaaaaaehhh
.aadaaaeehe.
.aaaafeaeaa.
.baafffaaab.
..daaffaag..
....daaa....
```
Key: `a` = `ocean_shallow`, `b` = `land`, `c` = `land_dry`, `d` = `land_dark`, `e` = `ocean`, `f` = `ice`, `g` = `cloud`, `h` = `ocean_deep`.
<!-- measured:end -->
