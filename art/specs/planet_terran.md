---
id: planet_terran
name: Planet Terran
family: space
code: art/space.py
---
## Job
Background: where you are. Dull and simple, so ships and rocks stand out.

## Look
A faceted ball with flat colour patches, no textures: ocean with land patches, ice caps and a cloud band.

## Never
Detail that competes with ships, glow.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 7.24 x 7.24 x 7.24 cells (across x along x height); lowest z -3.62, highest z 3.62.
- Triangles: 356.
- Materials by surface area: `ocean` 18%, `land` 15%, `ocean_shallow` 14%, `ice` 13%, `land_dark` 12%, `land_dry` 12%, `cloud` 11%, `ocean_deep` 4%.
- Anchors: none.
### Top view (front = top row, one character = 0.6 x 0.6 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.62 up in steps of 0.80.
```
...545665...
.5656767645.
.657.71.754.
5671.88.7665
4618.08.8764
67788.988876
577.8..00125
4618.08.8764
5671.88.7665
.657.71.754.
.5656767645.
...545665...
```
Paint map of what is seen from above:
```
............
.....bdb....
..aecaaadb..
.a.ca.ga.b..
..e.gg.ge.b.
.edcagaaddd.
.f.f.fffcec.
.fb.fd.fc.c.
.b.bb.ef.cf.
..bddcaaac..
.....gga....
............
```
Key: `a` = `ocean`, `b` = `land_dry`, `c` = `ocean_shallow`, `d` = `land_dark`, `e` = `land`, `f` = `cloud`, `g` = `ocean_deep`.
<!-- measured:end -->
