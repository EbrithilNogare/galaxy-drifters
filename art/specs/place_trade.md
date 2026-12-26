---
id: place_trade
name: Trade (Crane line)
family: places
code: art/places.py
source: the user's pick "Crane line" (Design choices, The Buy screen, b2; card #441)
---
## Job
The Trade screen's room: the modules for sale stand on platforms that hang from the dock's crane, each with a yellow freight plate for its name and price. The Sell tab's panel lies over the same room. It says: this is a working dock, and the goods are cargo being handled.

## Look in one line
The open bay door of a station, seen from inside: eight platforms on cables in two rows (the back row higher), a yellow crane with idle hooks above them, hazard blocks up the door's jambs, a side gallery with crates, and a dim planet with a thin line of air far below among stars.

## Size
Metres: the door is 156 m wide; a platform is 24 x 18 m (a 2x2 module fits), the back row 8 m higher than the front. The planet is 165 m in radius, 225 m below, and only the part the camera can see exists. In cells (x 1/7.27). Triangles: `art.budget` place.

## Objects
| Object | What |
|---|---|
| `trade_room` | the door: jambs, lintel with two light lines, work lamps, sill, side galleries |
| `trade_crane` | two rails, the trolley, three idle hooks |
| `trade_lift_<n>` (8) | one platform with its posts, cables and plate frame (the game may sway it, or pull a bought one up) |
| `trade_plate_<n>` (8) | one quad each (yellow): the freight plate's face, the game lays a canvas over it |
| `trade_planet` | the cap of the world below (the game may turn it round the line to the camera) |
| `trade_stars` | small lit squares far behind |

## Anchors
`item_<n>` (8, the top centre of each platform: the module sits there), `light_hall_<n>` (3), `light_cool_<n>` (one over each platform).

## Never
People, a ceiling, the player's paint colours, a planet brighter than the goods, cables in front of a module.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 81.89 x 53.37 x 52.15 cells (across x along x height); lowest z -41.42, highest z 10.73.
- Triangles: 6966.
- Materials by surface area: `ocean_deep` 45%, `ocean` 15%, `hull_dark` 9%, `metal_black` 6%, `ocean_shallow` 6%, `land` 3%, `metal_mid` 3%, `metal_dark` 3%.
- Anchors:  x1, item x8, light_cool x8, light_hall x3.
### Top view (front = top row, one character = 6.82 x 6.67 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -41.42 up in steps of 5.79.
```
788777757778
....4554....
...455554...
..34555543..
..34555543..
..1487784...
...299992...
....9999....
```
Paint map of what is seen from above:
```
............
....bbaa....
...aaabaa...
..mbaaaaa...
..maaaaaam..
...aaaaaa...
....dgda....
....hgdh....
```
Key: `a` = `ocean_deep`, `b` = `ocean`, `d` = `metal_black`, `g` = `hull_dark`, `h` = `deck_plate`, `m` = `light_blue`.

### Anchors (x, y, z in cells)
- `item_0` at (-6.60, -3.85, 0.01)
- `item_1` at (-2.20, -3.85, 0.01)
- `item_2` at (2.20, -3.85, 0.01)
- `item_3` at (6.60, -3.85, 0.01)
- `item_4` at (-6.60, 1.24, 1.11)
- `item_5` at (-2.20, 1.24, 1.11)
- `item_6` at (2.20, 1.24, 1.11)
- `item_7` at (6.60, 1.24, 1.11)
- `light_cool_0` at (-6.60, -4.13, 1.65)
- `light_cool_1` at (-2.20, -4.13, 1.65)
- `light_cool_2` at (2.20, -4.13, 1.65)
- `light_cool_3` at (6.60, -4.13, 1.65)
- `light_cool_4` at (-6.60, 0.96, 2.75)
- `light_cool_5` at (-2.20, 0.96, 2.75)
- `light_cool_6` at (2.20, 0.96, 2.75)
- `light_cool_7` at (6.60, 0.96, 2.75)
- `light_hall_0` at (-6.05, 2.75, 6.05)
- `light_hall_1` at (6.05, 2.75, 6.05)
- `light_hall_2` at (0.00, 3.03, 7.15)
- `` at (0.00, 0.00, 0.00)

### Lit faces (the only glow)
- `sl_glow`: 94 faces, e.g. (-40.6,45.4) (-38.6,45.4) (-37.8,45.4) (-37.7,45.4) (-36.4,45.4) (-34.3,45.4) (-33.8,45.4) (-32.0,45.4) (-29.5,45.4) (-29.0,45.4) ...
- `light_blue`: 64 faces, e.g. (-1.0,31.4) (0.4,31.4) (-2.4,31.3) (1.7,31.3) (3.1,31.2) (-3.7,31.1) (4.4,31.0) (-5.1,30.9) (5.8,30.8) (-6.4,30.6) ...
- `lamp_y`: 60 faces, e.g. (-6.1,3.1) (6.1,3.1) (-6.6,3.0) (-6.1,3.0) (-6.1,3.0) (-5.5,3.0) (5.5,3.0) (6.1,3.0) (6.1,3.0) (6.6,3.0) ...
- `trim_yellow`: 60 faces, e.g. (-9.6,3.5) (-9.6,3.5) (-8.3,3.5) (-8.3,3.5) (-8.3,3.5) (-8.3,3.5) (-6.9,3.5) (-6.9,3.5) (-6.3,3.5) (-6.3,3.5) ...
- `lamp_g`: 50 faces, e.g. (-11.7,2.3) (-11.6,2.3) (-11.6,2.3) (-11.6,2.3) (-11.4,2.3) (11.4,2.3) (11.6,2.3) (11.6,2.3) (11.6,2.3) (11.7,2.3) ...
- `trim_glow`: 16 faces, e.g. (-38.9,45.4) (-32.2,45.4) (-18.0,45.4) (-9.2,45.4) (-2.1,45.4) (0.6,45.4) (1.1,45.4) (1.8,45.4) (6.7,45.4) (16.9,45.4) ...
- `screen`: 5 faces, e.g. (3.7,4.3) (3.3,4.2) (3.7,4.2) (3.7,4.2) (4.1,4.2)
<!-- measured:end -->
