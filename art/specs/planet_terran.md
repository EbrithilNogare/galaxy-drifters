---
id: planet_terran
name: Planet Terran
family: space
code: art/space.py
---
## Job
Background: where you are. Dull and simple, so ships and rocks stand out.

## Look
Earth as it is, in flat colour patches, no textures, shaded round (normals straight out from the middle). The continents have their real shapes (Natural Earth 110 m land, public domain, kept as a 1 degree grid in `art/earth_land.py`): the coasts are traced round the grid, simplified to 0.8 degree, islands under 3 square degrees left out, and the land is its own faces lying 0.6% above the sea.
**Turned for the game camera** (the turn is in the model; the game never turns a backdrop): latitude 15 N, longitude 15 E (Africa and Europe) lies on the line from Earth to the camera at the start of Sol, north up the screen (`space.earth_view`, from `art.camera` and Earth's place in `data/systems.json`; the camera looks from about 37 degrees off straight down at it, because Earth lies far below and ahead of the ship). The far side is never seen, so faces more than about 99 degrees from that line (land: 93) are left out.
- **Sea:** a ball of 1,280 faces (radius 3.4), shallows (`ocean_shallow`) within 4.5 degrees of a coast (also under the land, so a shelf shows round every coast), ocean (`ocean`) within 14, deep ocean (`ocean_deep`) beyond. Arctic sea ice from about 77 N (ragged edge).
- **Land:** triangles between the coast and inner points 10 degrees apart; the climate borders are edges of the triangles, so a colour never crosses them, and they wander up to 3 degrees (noise) so no desert is a box. `land` (green) by default, `land_dark` for rain forest (Amazon, Congo, South-East Asia, Central America) and the boreal belt (from about 52 N), `land_dry` for deserts (Sahara, Arabia, Gobi, Thar, Australia, Kalahari, Sonora, Patagonia, Iran, Somalia) and tundra (from about 68 N), `land_high` (grey rock) for Tibet and the Himalaya, the Andes and the Rockies, `ice` for Antarctica and Greenland.
- **Clouds:** a thin shell (radius 3.45) of patches in loose swirling bands, few over the middle of the view so Africa and Europe show, more toward the rim. The `cloud` material is mostly see-through (alpha 0.35, glTF alphaMode BLEND, single-sided), a warm white unlike the cold ice.
Triangles within the planet budget (2,000); the size stays (7 cells, the game scales backdrops to `size`).

## Never
Detail that competes with ships, glow.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.9 x 6.9 x 6.9 cells (across x along x height); lowest z -3.45, highest z 3.45.
- Triangles: 1903.
- Materials by surface area: `ocean_shallow` 38%, `ocean` 15%, `ocean_deep` 12%, `ice` 9%, `land` 8%, `cloud` 8%, `land_dry` 5%, `land_dark` 4%.
- Anchors: none.
### Top view (front = top row, one character = 0.57 x 0.58 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.45 up in steps of 0.77.
```
..56666665..
.5677777765.
567788887765
678888888775
678888888876
678888988876
678888888876
678888888876
677888888775
567788887765
.5677777765.
..56666665..
```
Paint map of what is seen from above:
```
............
...aaaaad...
..daaaabaa..
.adcaacaaad.
.aaabaaaaad.
bhaaaabaagg.
iaaaeaaadgg.
.abeeadadgd.
.haaafdadaa.
..aaaffaahf.
...eafafaf..
......f.....
```
Key: `a` = `ocean_shallow`, `b` = `land`, `c` = `land_dry`, `d` = `ocean`, `e` = `land_dark`, `f` = `ice`, `g` = `ocean_deep`, `h` = `cloud`, `i` = `land_high`.
<!-- measured:end -->
