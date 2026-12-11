---
id: max
name: Max
family: ships
code: art/fleet2.py
source: design/ship-sprites.js (the plan, via art/plan.js)
---
## Job
The line ship: the all-rounder of the Max class, a lot of guns on two long pods.

## Look in one line
A long body with a spine, two big gun pods on struts (four guns in a column on each), two more guns on the nose shoulders.

## Size
13 cells (95 m) across over the pods, 13 long; two decks; grid 5 x 8, 4 engine slots (2 per deck), 10 laser slots. About 1,600 triangles for hull, guns and thrusters.

## Layout
1. **Lower hull** is the plan (nose y 7.31, widest 3.75 from y 4.5 to -4.625, stern -5.69 at 2.75). Stations y -> (keel, chine, roof z): 6.75 -> (0, .22, 1.2); 5.5 -> (-.2, .1, 1.45); 4.6 to -4.625 -> (-.42, 0, 1.65); stern -> (-.25, .05, 1.85).
2. **Upper hull**: the plan less 0.7, at least grid + .42; a ledge 0.7 wide at z .74.
3. **Roof**: a spine ridge y 3.9 to -2.9 (half .35, .13 high), a sensor head at y 6.3, two armour plates each side, window dashes on the slopes, an airlock hatch on each ledge at y .5.
4. **Stern**: radiator block (y -3.5, half 1.2), engine frame, two sockets (x +-.5).
5. **Pods**: the plan's pod on each side, roof z 1.42, two struts each (z .55).
6. **Guns**: ten: four on each pod at x +-5.375, y 3.2, 1.2, -.8, -2.8 (barbettes .25), two on the nose shoulders at (+-1.15, 5.3) (barbettes .4).
7. **Detail layer**: machinery behind the plates, on the pod roofs and the nose shoulders, one antenna, a dish, one cable run on each strut.
8. **Inside**: deck 1: the lab (full size), suits, lockers and tools, screens, galley, capsules, racks, stairs, the engine room, and gun-power pods (cells, tanks, pumps); deck 2: servers, racks, capsules, a bridge with a holo table, and magazines with a hoist under each gun.

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: cool cockpit/skylight dashes, warm window dashes on pod flanks, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 13 x 13.96 x 2.53 cells (across x along x height); lowest z -0.42, highest z 2.11.
- Triangles: 1582.
- Materials by surface area: `paint_base_dark` 30%, `metal_dark` 25%, `paint_base` 16%, `paint_1` 11%, `metal_mid` 9%, `paint_1_dark` 7%, `metal_black` 1%.
- Anchors: engine x4, laser x10.
### Top view (front = top row, one character = 1.18 x 1.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.42 up in steps of 0.28.
```
...48784...
..3796973..
88670707688
88.77777.88
8846...6488
88477.77488
8846...6488
88377.77388
88477777488
66677.77666
..677.776..
...87678...
```
Paint map of what is seen from above:
```
....aaa....
...caaac...
bdca.a.acdb
e..hbfbh..e
cccdb.bdccc
e.jhbfbhj.e
bdcababacdb
...hb.bh...
cccdbfbdccc
bd...g...db
..ca.a.ac..
.....cc....
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `metal_mid`, `d` = `paint_1_dark`, `e` = `metal_dark`, `f` = `paint_base_dark`, `g` = `metal_black`, `h` = `window`, `j` = `hazard`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.50, -5.70, 1.03)
- `engine_1` at (-0.50, -5.70, 0.34)
- `engine_2` at (0.50, -5.70, 1.03)
- `engine_3` at (0.50, -5.70, 0.34)
- `laser_0` at (-1.15, 5.30, 1.89)
- `laser_1` at (1.15, 5.30, 1.89)
- `laser_2` at (-5.38, 3.20, 1.67)
- `laser_3` at (5.38, 3.20, 1.67)
- `laser_4` at (-5.38, 1.20, 1.67)
- `laser_5` at (5.38, 1.20, 1.67)
- `laser_6` at (-5.38, -0.80, 1.67)
- `laser_7` at (5.38, -0.80, 1.67)
- `laser_8` at (-5.38, -2.80, 1.67)
- `laser_9` at (5.38, -2.80, 1.67)

### Lit faces (the only glow)
- `laser_glow`: 20 faces, e.g. (-1.2,6.5) (-1.1,6.5) (1.1,6.5) (1.2,6.5) (-5.5,4.4) (-5.3,4.4) (5.3,4.4) (5.5,4.4) (-5.5,2.4) (-5.3,2.4) ...
- `window`: 16 faces, e.g. (-6.4,3.0) (6.4,3.0) (-2.9,2.8) (2.9,2.8) (-2.9,1.4) (2.9,1.4) (-6.4,1.2) (6.4,1.2) (-2.9,0.1) (2.9,0.1) ...
- `lamp_y`: 6 faces, e.g. (-3.9,1.9) (3.9,1.9) (-3.4,0.1) (3.4,0.1) (-3.9,-2.3) (3.9,-2.3)
- `window_cool`: 4 faces, e.g. (-1.6,6.4) (1.6,6.4) (-1.8,5.9) (1.8,5.9)
- `engine_glow`: 4 faces, e.g. (-0.5,-6.6) (-0.5,-6.6) (0.5,-6.6) (0.5,-6.6)
- `lamp_g`: 2 faces, e.g. (6.2,4.0) (6.2,-3.5)
- `lamp_r`: 2 faces, e.g. (-6.2,4.0) (-6.2,-3.5)
- `lamp_b`: 1 faces, e.g. (0.0,6.3)
<!-- measured:end -->
