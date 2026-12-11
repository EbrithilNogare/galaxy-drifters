---
id: midt
name: Mid Transporter
family: ships
code: art/fleet2.py
source: design/ship-sprites.js (the plan, via art/plan.js)
---
## Job
The hauler you fly: a hold with an engine, and just enough guns to argue.

## Look in one line
A boxy hold under two columns of cargo hatches, a rounded cab in front, two cargo pods either side on short struts, a gun on every pod.

## Size
8.5 cells (62 m) across over the pods, 10.5 long; two decks; grid 3 x 6, 2 engine slots (1 per deck), 4 laser slots (one per pod). About 1,200 triangles for hull, guns and thrusters.

## Layout
1. **Lower hull**: one outline for the plan's nose and hull (nose y 5.81, 1.125 half wide, widening to 2.44 at y 4.1, straight to y -4 at 2.375, stern -4.69 at 1.75). Stations y -> (keel, chine, roof z): 5.81 -> (.1, .3, 1.1); 5.19 -> (0, .2, 1.35); 4.4 -> (-.35, .05, 1.55); 3.7 to -4 -> (-.45, 0, 1.62); stern -> (-.25, .05, 1.75).
2. **Upper hull** is the plan less 0.55, at least grid + .42 wide (half 1.92).
3. **Roof**: six hatch plates (colour 1) in two columns, three rows (y 3 to 1, .8 to -1.2, -1.4 to -3), a dark seam down the middle, a sensor head at y 4.9, three cool window dashes each side on the cab slopes.
4. **Stern**: radiator block (y -3.3, half 1.0), engine frame, two sockets (x +-0.5).
5. **Cargo pods**: the plan's two pods per side, roof z 1.42 (two decks high), joined to the body by two hexagonal struts (z .55).
6. **Guns**: four, one on each pod: (+-3.55, 2.3) and (+-3.55, -2.25), barbettes .25 high.
7. **Detail layer**: machinery on the pod roofs and behind the last hatch, one antenna, one cable run on each strut.
8. **Inside**: the grid is the hold; crates stack along both sides of it on both decks, suits and lockers by the cab, the lab (full size) in the nose on deck 1, a bridge with a holo table in the nose on deck 2; the pods are cargo bays (crates and racks).

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: cool cockpit/skylight dashes, warm window dashes on pod flanks, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.49 x 9.1 x 1.27 cells (across x along x height); lowest z -0.06, highest z 1.21.
- Triangles: 3280.
- Materials by surface area: `metal_dark` 46%, `metal_mid` 18%, `paint_main` 12%, `paint_accent_dark` 6%, `paint_accent_light` 5%, `paint_accent` 5%, `metal` 2%, `glass` 1%.
- Anchors: engine_0_ship x1, engine_1_ship x1, socket_0_ship x1, socket_1_ship x1, socket_2_ship x1, socket_3_ship x1.
### Top view (front = top row, one character = 0.72 x 0.76 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.06 up in steps of 0.14.
```
.4888884.
.6878786.
669898966
66.....66
669.9.966
.4989894.
64.....46
779898977
87.....78
..9.9.9..
779898977
654444456
```
Paint map of what is seen from above:
```
.accacca.
.cchchcc.
ccacacacc
ccdffdacc
ca.....ac
.aafadaa.
gaaeafaag
cbaebfabc
jjaddedjj
cc.....cc
iaadaeaai
gbgbabgbg
```
Key: `a` = `metal_dark`, `b` = `metal_mid`, `c` = `paint_main`, `d` = `paint_accent_dark`, `e` = `paint_accent_light`, `f` = `paint_accent`, `g` = `metal`, `h` = `glass`, `i` = `metal_black`, `j` = `paint_main_dark`.

### Anchors (x, y, z in cells)
- `engine_0_ship` at (-2.78, -4.23, 0.50)
- `engine_1_ship` at (2.78, -4.23, 0.50)
- `socket_0_ship` at (-2.78, 1.95, 0.86)
- `socket_1_ship` at (2.78, 1.95, 0.86)
- `socket_2_ship` at (-2.78, -1.55, 1.06)
- `socket_3_ship` at (2.78, -1.55, 1.06)

### Lit faces (the only glow)
- `lamp_y`: 60 faces, e.g. (-2.2,2.2) (-2.2,2.2) (-2.2,2.2) (-2.2,2.2) (-2.2,2.2) (-2.2,2.2) (2.2,2.2) (2.2,2.2) (2.2,2.2) (2.2,2.2) ...
- `glass`: 18 faces, e.g. (-0.4,4.5) (-0.4,4.5) (0.4,4.5) (0.4,4.5) (-1.0,4.3) (-1.0,4.3) (1.0,4.3) (1.0,4.3) (-0.0,4.2) (0.0,4.1) ...
- `lamp_b`: 12 faces, e.g. (-3.0,2.8) (-2.8,2.8) (-2.8,2.8) (-2.8,2.8) (-2.5,2.8) (2.5,2.8) (2.8,2.8) (2.8,2.8) (2.8,2.8) (3.0,2.8) ...
- `engine_glow`: 2 faces, e.g. (-2.8,-4.2) (2.8,-4.2)
<!-- measured:end -->
