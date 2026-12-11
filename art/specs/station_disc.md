---
id: station_disc
name: Earth Station
family: stations
code: art/stations.py -> disc()
source: design/station-sprites.js -> DESIGNS.disc (the pixel picture it follows)
---
## Job
The harbour of the first system: safety, trade, repair, respawn. From above it must read as "land here" before anything else.

## Look in one line
A round white-grey stepped disc like an oil-rig deck, 16 dark landing bays notched into its rim, a glass dome in the middle.

## Size
150 cells across (radius 74.5). Top at z = TOP (-1.5), the dome peak at most 0.5 above it. Lies under the play plane; ships fly over it. About 11k triangles.

## Layout, from the rim to the middle (cells from the centre; heights below TOP)
1. **Base slab** r 74.5, dark (`station_dark`, top `runway`), 1.8 thick. Its top is the floor of the bays.
2. **Rim ring** r 54 to 74.5: 16 piers (`station_grey`, white roof, sloped edge) 1.5 tall, with 16 bays cut between them. A bay is 13 wide and 16 deep, centred at angles k * 22.5 deg (one points along +x).
   - Bay: dark floor, 4 yellow centre dashes (`lamp_y`), 5 yellow edge lamps per side, one cyan stop bar (`light_blue`) at the inner end.
   - Pier (the part between two bays): 3 cyan window dashes (`window_cool`) near the outer edge, one silo (r 1.25) at r 69, one flat roof unit (3.2 x 2.2) at r 65.
3. **Middle step** r 54, top 2.9 above the pier tops, white roof, sloped edge. An orange ring (`trim_orange`, r 50.7 to 51.7, 0.14 high) near its edge, with a short dotted arc of 7 cyan dashes outside it between every two bays.
   - 8 big hab blocks (9.5 x 6.5, 0.8 tall, a dark vent grille on the roof) at r 41, with a small block (4 x 3.6) on each side at r 42.6, 8.6 to the side.
   - 8 comm dishes (r 2.6) at r 45.5, between the hab blocks; 8 small roof units at r 46.5.
4. **Dark band** r 35 to 37.3, `station_dark`, 24 small yellow marks along it.
5. **Inner disc** r 35, white roof. 12 silos (r 1.8, 1.1 tall) at r 30.2, between the hab blocks' angles.
6. **Glass dome** r 24.4: two faceted tiers (24 facets each) with white frame bars along the facet edges. Outer tier `glass` (bright), inner tier `glass_dark`, a white frame ring between them at r 15, a white hub r 6.9, an orange eye (`trim_orange`) r 2.9 in its middle.

## Colour and light
Concrete greys (`station_*`), rust trim, dark runways, no neon. Light only where it has a job: bay lamps and stop bars, window dashes, dome glass.

## Anchors
`dock` in the middle, on top of the hub (the dock is the middle of the roof; the 16 bays are for show).

## Never
Hexagons (this one is round), towers, a bright glowing hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 149 x 149 x 11.75 cells (across x along x height); lowest z -11.8, highest z -0.05.
- Triangles: 10964.
- Materials by surface area: `station_dark` 31%, `station_white` 23%, `station_grey` 23%, `runway` 19%, `trim_orange` 1%, `glass` 1%, `glass_dark` 1%.
- Anchors: dock x1.
### Top view (front = top row, one character = 12.42 x 12.42 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -11.80 up in steps of 1.31.
```
..55666655..
.4666666664.
566677776665
566778877665
667788887766
667889988766
667889988766
667788887766
566778877665
566677776665
.4666666664.
..55666655..
```
Paint map of what is seen from above:
```
...jajjaj...
.jaaiffiaaj.
.aiffaaffia.
jafaggggafaj
aifgaddagfia
jfagdcedgafj
jfagdabdgafj
aifgaddagfia
jafaggggafaj
.aiffaaffia.
.jaaiffiaaj.
...jajjaj...
```
Key: `a` = `station_white`, `b` = `runway`, `c` = `station_dark`, `d` = `glass`, `e` = `glass_dark`, `f` = `trim_orange`, `g` = `station_grey`, `i` = `light_blue`, `j` = `lamp_y`.

### Anchors (x, y, z in cells)
- `dock_0` at (0.00, 0.00, -0.05)

### Lit faces (the only glow)
- `lamp_y`: 1216 faces, e.g. (-5.8,72.2) (5.8,72.2) (-5.9,72.1) (-5.8,72.1) (-5.8,72.1) (-5.7,72.1) (5.7,72.1) (5.8,72.1) (5.8,72.1) (5.9,72.1) ...
- `window_cool`: 160 faces, e.g. (-12.5,70.4) (12.5,70.4) (-13.9,70.1) (13.9,70.1) (-15.4,69.8) (15.4,69.8) (-38.5,60.3) (38.5,60.3) (-39.7,59.5) (39.7,59.5) ...
- `glass`: 24 faces, e.g. (-2.5,19.4) (2.5,19.4) (-7.5,18.0) (7.5,18.0) (-11.9,15.5) (11.9,15.5) (-15.5,11.9) (15.5,11.9) (-18.0,7.5) (18.0,7.5) ...
- `glass_dark`: 24 faces, e.g. (-1.4,10.5) (1.4,10.5) (-4.0,9.8) (4.0,9.8) (-6.4,8.4) (6.4,8.4) (-8.4,6.4) (8.4,6.4) (-9.8,4.0) (9.8,4.0) ...
- `light_blue`: 16 faces, e.g. (-0.0,59.2) (-22.7,54.7) (22.7,54.7) (-41.9,41.9) (41.9,41.9) (-54.7,22.7) (54.7,22.7) (-59.2,-0.0) (59.2,0.0) (-54.7,-22.7) ...
<!-- measured:end -->
