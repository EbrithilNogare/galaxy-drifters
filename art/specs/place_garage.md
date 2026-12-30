---
id: place_garage
name: Garage (Dry dock)
family: places
code: art/places.py
source: the user's pick "Dry dock" (proposals round 6, #1) with their change: the ship keeps its front-left 3/4 turn, the room faces the camera (a back wall and two side walls 45 degrees back), huge data monitors on the back wall; the paint wall (#486): the user's pick "Sprayed on the wall" (2026-12-30), every paint sprayed on a board with drips and a stripe of its second colour
---
## Job
The Garage screen's room (card garage-3d): the focused ship rests in a dock, seen from the front and above; the back wall's monitors compare it with the ship you fly. It must read as a working shipyard at a glance (clamps, crane, hazard paint), and leave the ship and the monitors as the two brightest, cleanest things.

## Look in one line
A hangar open to the camera: dark steel floor plates round a dock marked by hazard stripes, four yellow clamp cradles, a yellow gantry crane on two short rails at its back, a ribbed back wall carrying three huge black-framed monitors, two side walls turned 45 degrees back (a control booth with lit windows on the left, the paint wall and its monitor on the right), tool carts, crates and hose reels by the walls; nobody in it.

## Size
Metres, x right, y toward the back wall, floor at z = 0, the dock's centre at 0: back wall 180 m wide at y = 70, side walls from its ends 85 m long toward the camera at 45 degrees, walls 60 m high, the floor reaching y = -90. The dock 130 x 100 m fits every ship turned 35 degrees (the biggest, the Max Transporter, is 105 m). In cells like every model (x 1/7.27). Triangles: `art.budget` place.

## Objects (the game finds them by name)
| Object | What | Moves |
|---|---|---|
| `garage_room` | shell and everything fixed: floor, dock stripes, walls, booth, door, monitor frames, rails and their pylons, decor | no |
| `garage_screen_main`, `garage_screen_left`, `garage_screen_right` | one quad each, the monitors' faces: dark glass (`window_glass`); the game lays a canvas of its bounds over each | no |
| `garage_cradle_<n>` (4) | a clamp cradle each (base block, two clamp arms, rubber pads), placed for a Mid Speed; origin at its foot; the game moves them under any ship | yes |
| `garage_crane` | the crane's bridge across the rails; origin at its middle | along y |
| `garage_trolley`, `garage_hook` | the trolley on the bridge and the hook block on its cable, children of the crane | trolley along x |
| `garage_paint_wall` | the paint wall at (114.5, -25), well in front of its monitor so it never covers it: a dark board 82 x 46 m on two feet, leaning back 17 degrees, a yellow edge on top; 18 places a finger tells apart on a phone: three rows of four, beside them two more columns | no |
| `garage_splash_<n>` (18) | paint n sprayed on the board: a ragged blot with drops and runs in `paint_1`, a wide stroke across it in `paint_2` (the game paints them as it paints a ship); 0 to 11 the rows of four from the top, left to right, 12 to 17 the two columns at the right | shown or not |
| `garage_sale_<n>`, `garage_own_<n>`, `garage_lock_<n>`, `garage_ring_<n>` | at its place: a yellow price tag (for sale), a small green lamp (yours), a short steel bar with a padlock under the stroke (not earned), a square of light round it (shown on the ship) | shown or not |
| `garage_screen_paint` | the paint monitor's face on the right wall, 46 x 24 m | no |

## Anchors
`ship_dock` (the dock's centre on the cradles' pads), `robot_arm_<n>` (2, the dock's two corners at the back wall), `robot_drone_<n>` (2, in the air beside the dock), `light_warm_0` (the booth). The hall itself is lit by the Showroom, so no lamp hangs on its walls: a lamp that close to a wall leaves a bright spot.

## Never
People, a ceiling (the camera looks in from above), glow brighter than the monitors, the player's paint colours anywhere but on the paint wall.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 44.05 x 22.97 x 8.9 cells (across x along x height); lowest z -0.1, highest z 8.8.
- Triangles: 13712.
- Materials by surface area: `runway` 28%, `furn_dark` 25%, `metal_black` 15%, `metal_dark` 8%, `deck_plate` 7%, `hazard` 7%, `window_glass` 3%, `paint_1` 2%.
- Anchors:  x1, light_warm x1, robot_arm x2, robot_drone x2, ship_dock x1.
### Top view (front = top row, one character = 3.67 x 3.83 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.10 up in steps of 0.99.
```
088889888880
888889888888
8..011116668
0..011111466
0..000000..0
000000000000
```
Paint map of what is seen from above:
```
.eeecccceec.
ee.ecddce.fe
e..d.da.dede
cccccccccccc
...cccdcc...
......c.....
```
Key: `a` = `runway`, `c` = `metal_black`, `d` = `hazard`, `e` = `metal_dark`, `f` = `furn_dark`.

### Anchors (x, y, z in cells)
- `light_warm_0` at (-15.97, 5.49, 3.03)
- `` at (0.00, 0.00, 0.00)
- `robot_arm_0` at (-8.12, 6.05, 0.01)
- `robot_arm_1` at (8.12, 6.05, 0.01)
- `robot_drone_0` at (-5.23, -4.13, 3.03)
- `robot_drone_1` at (5.50, 2.75, 3.85)
- `ship_dock` at (0.00, 0.00, 0.61)

### Lit faces (the only glow)
- `trim_glow`: 267 faces, e.g. (-12.0,9.6) (0.0,9.6) (0.0,9.6) (0.0,9.6) (12.0,9.6) (-12.6,9.4) (12.6,9.4) (-16.5,5.5) (-16.5,5.5) (-16.5,5.5) ...
- `lamp_g`: 182 faces, e.g. (-10.7,9.1) (-10.6,9.1) (-10.6,9.1) (-10.6,9.1) (-10.5,9.1) (-4.9,9.1) (-4.8,9.1) (-4.8,9.1) (-4.8,9.1) (-4.7,9.1) ...
- `lamp_y`: 55 faces, e.g. (-10.6,9.3) (-10.3,9.3) (-10.3,9.3) (-10.3,9.3) (-10.1,9.3) (-7.1,9.3) (-6.9,9.3) (-6.9,9.3) (-6.9,9.3) (-6.6,9.3) ...
- `light_red`: 15 faces, e.g. (4.7,8.3) (4.7,8.2) (4.7,8.2) (4.7,8.2) (4.8,8.2) (-7.0,8.0) (-7.0,8.0) (-7.0,8.0) (-6.9,8.0) (-7.0,7.9) ...
- `light_orange`: 5 faces, e.g. (-10.0,5.8) (-9.9,5.8) (-9.9,5.8) (-9.8,5.8) (-9.9,5.7)
- `trim_yellow`: 2 faces, e.g. (-9.8,0.6) (9.8,0.6)
- `window`: 1 faces, e.g. (-15.7,4.2)
<!-- measured:end -->
