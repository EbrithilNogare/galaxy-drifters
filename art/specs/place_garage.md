---
id: place_garage
name: Garage (Dry dock)
family: places
code: art/places.py
source: the user's pick "Dry dock" (proposals round 6, #1) with their change: the ship keeps its front-left 3/4 turn, the room faces the camera (a back wall and two side walls 45 degrees back), huge data monitors on the back wall; the paint rack (#301): the user's own idea, a rack at 45 degrees with the canisters lying on it, colours on the caps, name and price on the wall
---
## Job
The Garage screen's room (card garage-3d): the focused ship rests in a dock, seen from the front and above; the back wall's monitors compare it with the ship you fly. It must read as a working shipyard at a glance (clamps, crane, hazard paint), and leave the ship and the monitors as the two brightest, cleanest things.

## Look in one line
A hangar open to the camera: dark steel floor plates round a dock marked by hazard stripes, four yellow clamp cradles, a yellow gantry crane on two short rails at its back, a ribbed back wall carrying three huge black-framed monitors, two side walls turned 45 degrees back (a control booth with lit windows on the left, the paint rack and its monitor on the right), tool carts, crates and hose reels by the walls; nobody in it.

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
| `garage_rack` | the paint rack at (104, 2): two triangular ends in hazard yellow, two rails under each of two rows, open cradles for 8 canisters | no |
| `garage_canister_<n>` (8) | paint n's canister, lying at 45 degrees, its cap toward the camera: pale steel body, band and valve `paint_2`, cap `paint_1` (the game paints it as it paints a ship); row by row from the front, left to right | shown or not |
| `garage_seal_<n>`, `garage_lock_<n>`, `garage_ring_<n>` | on its cap: a steel strap with a yellow tag (for sale), crossed bars with a padlock (not earned), a light round it (shown on the ship) | shown or not |
| `garage_screen_paint` | the paint monitor's face on the right wall, 46 x 24 m | no |

## Anchors
`ship_dock` (the dock's centre on the cradles' pads), `robot_arm_<n>` (4, the dock's corners), `robot_drone_<n>` (2, in the air beside the dock), `light_hall_<n>` (high on the walls, kind `hall`), `light_warm_0` (the booth).

## Never
People, a ceiling (the camera looks in from above), glow brighter than the monitors, the player's paint colours anywhere but on the canisters.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 44.05 x 22.97 x 8.87 cells (across x along x height); lowest z -0.07, highest z 8.8.
- Triangles: 4574.
- Materials by surface area: `runway` 31%, `furn_dark` 27%, `metal_black` 9%, `metal_dark` 9%, `deck_plate` 8%, `hazard` 8%, `window_glass` 3%, `hull_light` 2%.
- Anchors:  x1, light_hall x5, light_warm x1, robot_arm x4, robot_drone x2, ship_dock x1.
### Top view (front = top row, one character = 3.67 x 3.83 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.07 up in steps of 0.99.
```
088888888880
8831.00.0.88
8.88898888.8
0..0111100.0
0..700007..0
000000000000
```
Paint map of what is seen from above:
```
.eecccccced.
ee.e.cc.c.fe
e..ecdace..e
cccccccccccc
...cccdcc...
......c.....
```
Key: `a` = `runway`, `c` = `metal_black`, `d` = `hazard`, `e` = `metal_dark`, `f` = `furn_dark`.

### Anchors (x, y, z in cells)
- `light_hall_0` at (-8.25, 9.08, 7.43)
- `light_hall_1` at (8.25, 9.08, 7.43)
- `light_hall_2` at (-17.90, 3.56, 7.43)
- `light_hall_3` at (17.90, 3.56, 7.43)
- `light_hall_4` at (0.00, 9.08, 7.43)
- `light_warm_0` at (-15.97, 5.49, 3.03)
- `` at (0.00, 0.00, 0.00)
- `robot_arm_0` at (-8.12, -6.05, 0.01)
- `robot_arm_1` at (8.12, -6.05, 0.01)
- `robot_arm_2` at (-8.12, 6.05, 0.01)
- `robot_arm_3` at (8.12, 6.05, 0.01)
- `robot_drone_0` at (-5.23, -4.13, 3.03)
- `robot_drone_1` at (5.50, 2.75, 3.85)
- `ship_dock` at (0.00, 0.00, 0.61)

### Lit faces (the only glow)
- `lamp_y`: 55 faces, e.g. (-10.6,9.3) (-10.3,9.3) (-10.3,9.3) (-10.3,9.3) (-10.1,9.3) (-7.1,9.3) (-6.9,9.3) (-6.9,9.3) (-6.9,9.3) (-6.6,9.3) ...
- `light_red`: 25 faces, e.g. (4.7,8.3) (4.7,8.2) (4.7,8.2) (4.7,8.2) (4.8,8.2) (-7.0,8.0) (-7.0,8.0) (-7.0,8.0) (-6.9,8.0) (-7.0,7.9) ...
- `trim_glow`: 15 faces, e.g. (-12.0,9.6) (0.0,9.6) (0.0,9.6) (0.0,9.6) (12.0,9.6) (-12.6,9.4) (12.6,9.4) (-16.5,5.5) (-16.5,5.5) (-16.5,5.5) ...
- `lamp_g`: 15 faces, e.g. (-10.7,9.1) (-10.6,9.1) (-10.6,9.1) (-10.6,9.1) (-10.5,9.1) (-4.9,9.1) (-4.8,9.1) (-4.8,9.1) (-4.8,9.1) (-4.7,9.1) ...
- `light_orange`: 5 faces, e.g. (-10.0,0.8) (-9.9,0.8) (-9.9,0.8) (-9.9,0.8) (-9.8,0.8)
- `trim_yellow`: 2 faces, e.g. (-9.8,0.6) (9.8,0.6)
- `window`: 1 faces, e.g. (-15.7,4.2)
<!-- measured:end -->
