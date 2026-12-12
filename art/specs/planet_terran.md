---
id: planet_terran
name: Planet Terran
family: space
code: art/space.py
---
## Job
Background: where you are. Dull and simple, so ships and rocks stand out.

## Look
A faceted ball of 1,280 small faces with flat colour patches, no textures. The land comes from two layers of noise (big continents, small bays and ranges), so coasts are ragged:
- **Sea:** deep ocean in the middle of the water, ocean, then a band of shallows along every coast.
- **Land:** a dry beach strip on the coast, green lowland, dark forest and hills higher up, a dry desert patch or two near the equator, snow on the highest peaks.
- **Ice caps:** both poles, with a ragged edge (never a clean circle).
- **Clouds:** a second thin shell just above the ground (0.18 cell), made of patches in loose swirling bands at mid latitudes and a broken belt at the equator, about a fifth of what you see covered. The `cloud` material is mostly see-through, a warm white unlike the cold ice (alpha 0.35, glTF alphaMode BLEND, single-sided), so the land and sea show through.
More detail than the other planets on purpose (user, 2026-12-11): it is Earth, the planet the player sees from the start.

## Never
Detail that competes with ships, glow.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 7.16 x 7.16 x 7.16 cells (across x along x height); lowest z -3.58, highest z 3.58.
- Triangles: 1538.
- Materials by surface area: `land` 23%, `cloud` 18%, `ocean_deep` 15%, `ocean_shallow` 11%, `ocean` 10%, `ice` 9%, `land_dry` 8%, `land_dark` 6%.
- Anchors: none.
### Top view (front = top row, one character = 0.6 x 0.6 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.58 up in steps of 0.80.
```
..56666665..
.5667777765.
567788887765
677888888775
678888888876
678888988876
678888888876
678888888876
677888888775
567788887765
.5667777765.
..56666665..
```
Paint map of what is seen from above:
```
......c.....
...bbbcca...
..cbaaaaaa..
.cbeaaaaaag.
.bdaaffeeaa.
.bdefdbcccac
.bddebcbbcac
.bbdfcbbbba.
.bbaaedbbea.
..baacbbbe..
...faaeaa...
............
```
Key: `a` = `land`, `b` = `ocean_deep`, `c` = `cloud`, `d` = `ocean`, `e` = `ocean_shallow`, `f` = `land_dry`, `g` = `land_dark`.
<!-- measured:end -->
