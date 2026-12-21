---
id: place_trade
name: Trade (Pedestal hall)
family: places
code: art/places.py
source: the user's pick "Pedestal hall" (proposals round 6, #10), with the "Assay lab" scanner ring they also liked (#4)
---
## Job
The Trade screen's room (card trade-3d): the modules for sale stand on lit pedestals as their real 3D models, each with a plate for its name and price; ore you sell is weighed under the scanner ring at the back. A showroom, cleaner and darker than the Garage, so the modules glow as the goods.

## Look in one line
A dark showroom open to the camera, the Garage's plan (a back wall, two side walls 45 degrees back): eight hexagonal pedestals in two rows (the back row a step higher) with a cyan rim line and a lit price plate toward the camera; behind them on a round platform a big ring scanner over an ore tray with screens round it; a price board on the back wall; posts with ropes, floor rings and display banners.

## Size
Metres as the Garage: back wall 150 m wide at y = 60, side walls 70 m at 45 degrees, walls 45 m high, floor to y = -70. A pedestal is 16 m across (a 2x2 module fits), 2.5 m high (the back row on a 2 m step). In cells (x 1/7.27). Triangles: `art.budget` place.

## Objects
| Object | What |
|---|---|
| `trade_room` | shell, step, pedestal bodies, platform, decor |
| `trade_scanner` | the ring scanner and its ore tray (the game may turn the ring) |
| `trade_plate_<n>` (8) | one quad each (dark glass): the price plate's face, the game lays a canvas over it |
| `trade_screen_main` | the price board's face on the back wall |

## Anchors
`item_<n>` (8, the top centre of each pedestal: the module sits there), `sell_ore` (the scanner's tray), `light_hall_<n>`, `light_cool_<n>` (one over each pedestal).

## Never
People, a ceiling, the player's paint colours, decor that glows in a module's colour.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 37 x 18.84 x 6.53 cells (across x along x height); lowest z -0.07, highest z 6.46.
- Triangles: 4346.
- Materials by surface area: `deck` 37%, `hull_dark` 30%, `metal_black` 13%, `metal_dark` 6%, `runway` 5%, `metal_mid` 3%, `deck_plate` 1%, `window_glass` 1%.
- Anchors:  x1, item x8, light_cool x8, light_hall x3, sell_ore x1.
### Top view (front = top row, one character = 3.08 x 3.14 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.07 up in steps of 0.73.
```
009888888970
88..2662..88
8.01000010.8
0.00111100.0
0.00000000.0
000000000000
```
Paint map of what is seen from above:
```
.hccckfccc..
.f..cdjc..f.
c..ccgacc..c
cccccccccccc
..lggccggl..
......c.....
```
Key: `a` = `deck`, `c` = `metal_black`, `d` = `metal_mid`, `f` = `hull_dark`, `g` = `trim_glow`, `h` = `metal_dark`, `j` = `metal`, `k` = `light_orange`, `l` = `mod_laser`.

### Anchors (x, y, z in cells)
- `item_0` at (-6.60, -3.85, 0.35)
- `item_1` at (-2.20, -4.40, 0.35)
- `item_2` at (2.20, -4.40, 0.35)
- `item_3` at (6.60, -3.85, 0.35)
- `item_4` at (-7.43, 0.55, 0.63)
- `item_5` at (-3.58, 0.28, 0.63)
- `item_6` at (3.58, 0.28, 0.63)
- `item_7` at (7.43, 0.55, 0.63)
- `light_cool_0` at (-6.60, -4.13, 1.72)
- `light_cool_1` at (-2.20, -4.68, 1.72)
- `light_cool_2` at (2.20, -4.68, 1.72)
- `light_cool_3` at (6.60, -4.13, 1.72)
- `light_cool_4` at (-7.43, 0.28, 1.99)
- `light_cool_5` at (-3.58, 0.00, 1.99)
- `light_cool_6` at (3.58, 0.00, 1.99)
- `light_cool_7` at (7.43, 0.28, 1.99)
- `light_hall_0` at (-6.19, 7.70, 5.50)
- `light_hall_1` at (6.19, 7.70, 5.50)
- `light_hall_2` at (0.00, 7.70, 5.50)
- `` at (0.00, 0.00, 0.00)
- `sell_ore` at (0.00, 4.13, 0.67)

### Lit faces (the only glow)
- `trim_glow`: 736 faces, e.g. (0.0,8.3) (-10.0,8.2) (0.0,8.2) (0.0,8.2) (10.0,8.2) (-10.6,8.0) (10.6,8.0) (-13.7,4.8) (-13.7,4.8) (-13.7,4.8) ...
- `light_blue`: 129 faces, e.g. (-0.1,4.8) (0.1,4.8) (-0.4,4.7) (0.4,4.7) (-0.6,4.5) (0.6,4.5) (-0.7,4.3) (0.7,4.3) (-1.5,4.2) (-1.5,4.2) ...
- `lamp_y`: 121 faces, e.g. (-3.5,3.9) (3.1,3.9) (-2.8,2.9) (2.5,2.9) (-11.6,-6.8) (-11.6,-6.8) (-11.5,-6.8) (-11.5,-6.8) (-9.7,-6.8) (-9.7,-6.8) ...
- `light_orange`: 96 faces, e.g. (-0.3,6.9) (0.3,6.9) (-0.8,6.8) (-0.3,6.8) (-0.3,6.8) (0.3,6.8) (0.3,6.8) (0.8,6.8) (-0.8,6.7) (-0.8,6.7) ...
- `lamp_g`: 9 faces, e.g. (-3.8,7.7) (-3.7,7.7) (-3.7,7.7) (-3.7,7.7) (-3.6,7.7) (-3.6,3.9) (3.0,3.9) (-2.9,2.9) (2.4,2.9)
- `screen`: 4 faces, e.g. (-3.3,3.9) (3.3,3.9) (-2.7,2.9) (2.7,2.9)
<!-- measured:end -->
