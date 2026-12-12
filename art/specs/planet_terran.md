---
id: planet_terran
name: Planet Terran
family: space
code: art/space.py
---
## Job
Background: where you are. Dull and simple, so ships and rocks stand out.

## Look
Earth as it is, on 1,280 small faces with flat colour patches, no textures. The land and sea are the real continents (Natural Earth 110 m land, public domain, kept as a 1 degree grid in `art/earth_land.py`); the middle of the game camera looks at Africa and Europe (longitude 20 E), north up. A face is land when its middle is on land, and its colour comes from the place:
- **Sea:** shallows (`ocean_shallow`) within 4.5 degrees of a coast, ocean (`ocean`) within 14, deep ocean (`ocean_deep`) beyond. Arctic sea ice from about 77 N (ragged edge).
- **Land:** `land` (green) by default, `land_dark` for rain forest (Amazon, Congo, South-East Asia, Central America) and the boreal belt (52 to 68 N), `land_dry` for deserts (Sahara, Arabia, Gobi, Thar, Australia, Kalahari, Sonora, Patagonia, Iran) and tundra (above 68 N), `land_high` (grey rock) for Tibet and the Himalaya, the Andes and the Rockies, `ice` for Antarctica and Greenland.
- **Clouds:** a second thin shell just above the ground (0.18 cell), 258 patches in loose swirling bands, about a fifth of what you see, a little thinner over the middle of the game view so Africa shows. The `cloud` material is mostly see-through (alpha 0.35, glTF alphaMode BLEND, single-sided), a warm white unlike the cold ice.
Size and triangle count are the same as the first detailed version (user, 2026-12-12: "keep size and vert count, just make the colours match the real continents and seas").

## Never
Detail that competes with ships, glow.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 7.16 x 7.16 x 7.16 cells (across x along x height); lowest z -3.58, highest z 3.58.
- Triangles: 1539.
- Materials by surface area: `ocean_deep` 23%, `ocean` 20%, `cloud` 18%, `ocean_shallow` 14%, `land` 10%, `land_dry` 5%, `land_dark` 5%, `ice` 3%.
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
............
...aeccdc...
..dacdccff..
.baffffffcf.
.becfffffae.
.daeaggceaa.
.ddaaegceab.
.dbbdccccab.
.dbbbaceebb.
..dbbaaaad..
...dbbbbd...
............
```
Key: `a` = `ocean`, `b` = `ocean_deep`, `c` = `land`, `d` = `cloud`, `e` = `ocean_shallow`, `f` = `land_dry`, `g` = `land_dark`.
<!-- measured:end -->
