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
**Turned for the game camera** (the turn is in the model; the game never turns a backdrop): latitude 15 N, longitude 15 E (Africa and Europe) lies on the line from Earth to the camera at the start of Sol, north up the screen (`space.earth_view`, from `art.camera` and Earth's place in `data/systems.json`; the camera looks from about 37 degrees off straight down at it, because Earth lies far below and ahead of the ship). It is a whole ball: the camera moves over a wide Sol and sees Earth from many sides, so no face is left out (Greenland's colour is kept to its own box: at 1 degree its coast joins Canada's islands).
- **Sea:** a ball of 1,280 faces (radius 3.4), shallows (`ocean_shallow`) within 4.5 degrees of a coast (also under the land, so a shelf shows round every coast), ocean (`ocean`) within 14, deep ocean (`ocean_deep`) beyond. Arctic sea ice from about 77 N (ragged edge).
- **Land:** triangles between the coast and inner points 10 degrees apart; the climate borders are edges of the triangles, so a colour never crosses them, and they wander up to 3 degrees (noise) so no desert is a box. `land` (green) by default, `land_dark` for rain forest (Amazon, Congo, South-East Asia, Central America) and the boreal belt (from about 52 N), `land_dry` for deserts (Sahara, Arabia, Gobi, Thar, Australia, Kalahari, Sonora, Patagonia, Iran, Somalia) and tundra (from about 68 N), `land_high` (grey rock) for Tibet and the Himalaya, the Andes and the Rockies, `ice` for Antarctica and Greenland.
- **Clouds:** a thin shell (radius 3.45) of patches in loose swirling bands, few over the middle of the view so Africa and Europe show, more toward the rim. The `cloud` material is mostly see-through (alpha 0.35, glTF alphaMode BLEND, single-sided), a warm white unlike the cold ice.
Triangles within the planet budget (3,000); the size stays (7 cells, the game scales backdrops to `size`).

## Never
Detail that competes with ships, glow.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.88 x 6.82 x 6.85 cells (across x along x height); lowest z -3.43, highest z 3.43.
- Triangles: 2932.
- Materials by surface area: `ocean_shallow` 32%, `ocean_deep` 20%, `ocean` 17%, `cloud` 9%, `land` 8%, `land_dry` 4%, `land_dark` 4%, `ice` 3%.
- Anchors: none.
### Top view (front = top row, one character = 0.57 x 0.57 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.43 up in steps of 0.76.
```
..56666665..
.5677777765.
367788888765
678888888775
678888888876
678888888876
678889888876
678888888876
677888888776
567788888765
.5677777765.
..56666665..
```
Paint map of what is seen from above:
```
......ab....
...aaaaae...
..eaaaaaaa..
.aecaacaaae.
.aaabaaaaae.
baaababaaff.
iaaaaaaaeff.
.aaddaeaefe.
.caaaheaeae.
..aaahhaagb.
..bdahhadd..
....daad....
```
Key: `a` = `ocean_shallow`, `b` = `land`, `c` = `land_dry`, `d` = `land_dark`, `e` = `ocean`, `f` = `ocean_deep`, `g` = `cloud`, `h` = `ice`, `i` = `land_high`.
<!-- measured:end -->
