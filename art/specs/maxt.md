---
id: maxt
name: Max Transporter
family: ships
code: art/fleet2.py
source: design/ship-sprites.js (the plan, via art/plan.js)
---
## Job
The liner of the freight lanes: the biggest hold in the game, three decks of it.

## Look in one line
A great slab hold three decks high under rows of cargo hatches, a long cab in front, two cargo pods either side on four struts, four guns each side.

## Size
13.75 cells (100 m) across over the pods, 14.4 long; three decks; grid 5 x 9, 6 engine slots (2 per deck), 8 laser slots. About 1,800 triangles for hull, guns and thrusters.

## Layout
1. **Lower hull**: one outline for the plan's nose and hull (nose y 8.19 at 1.875, widening to 3.5 at y 6.25, 3.875 from y 5.1 to -5.375, stern -6.19 at 3.125). Stations y -> (keel, chine, roof z): 7.5 -> (0, .2, 1.5); 6.25 -> (-.3, .1, 1.95); 5.5 to -5.375 -> (-.45, 0, 2.3); stern -> (-.25, .05, 2.42).
2. **Upper hull** (decks 2 and 3, one wall from the ledge at z .74 to the roof): the plan less 0.7, at least grid + .42.
3. **Roof**: eight hatch plates (colour 1) in two columns, four rows, a dark seam down the middle, a sensor head at y 7.2, cool window dashes on the cab slopes, an airlock hatch on each ledge at y .5.
4. **Stern**: radiator block (y -4.7, half 1.2), engine frame, two sockets per deck (x +-.5; z .34, 1.03, 1.72).
5. **Cargo pods**: the plan's two pods per side, roof z 1.42, four struts each side (z .55).
6. **Guns**: eight, four each side at x +-5.9, y 3.7, 1.6, -1.4, -3.9, barbettes .25 high.
7. **Detail layer**: machinery on the pod roofs, behind the last hatch, near the cab, one antenna, a dish, one cable run on each strut.
8. **Inside**: deck 1: crates along both sides, the lab (full size) in the nose, an airlock under each ledge hatch; deck 2: stacks of crates, capsules by the cab; deck 3: crates, servers, the bridge with a holo table in the nose; the pods are cargo bays on decks 1 and 2.

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: cool cockpit/skylight dashes, warm window dashes on pod flanks, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 8.95 x 13.54 x 1.53 cells (across x along x height); lowest z -0.06, highest z 1.47.
- Triangles: 5776.
- Materials by surface area: `metal_dark` 41%, `paint_main` 19%, `metal_mid` 15%, `paint_accent_light` 6%, `paint_accent_dark` 5%, `paint_main_dark` 5%, `paint_accent` 4%, `metal` 1%.
- Anchors: engine_0_ship x1, engine_1_ship x1, engine_2_ship x1, engine_3_ship x1, engine_4_ship x1, engine_5_ship x1, socket_0_ship x1, socket_1_ship x1, socket_2_ship x1, socket_3_ship x1, socket_4_ship x1, socket_5_ship x1, socket_6_ship x1, socket_7_ship x1.
### Top view (front = top row, one character = 1.12 x 1.13 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.06 up in steps of 0.17.
```
..8988..
.787887.
67888876
67888876
67888876
67888876
67888876
77888877
67888876
77888877
66666666
66666666
```
Paint map of what is seen from above:
```
..cadc..
.ccccec.
cccgdccc
iacgdfai
ccccffcc
cadcagac
hbfbacbh
cafdgcac
eagfcdde
iagfcdai
cceccccc
hcbccbch
```
Key: `a` = `metal_dark`, `b` = `metal_mid`, `c` = `paint_main`, `d` = `paint_accent_light`, `e` = `paint_main_dark`, `f` = `paint_accent_dark`, `g` = `paint_accent`, `h` = `metal`, `i` = `metal_black`.

### Anchors (x, y, z in cells)
- `engine_0_ship` at (-3.75, -6.53, 0.50)
- `engine_1_ship` at (3.75, -6.53, 0.50)
- `engine_2_ship` at (-1.95, -6.63, 0.50)
- `engine_3_ship` at (-0.90, -6.63, 0.50)
- `engine_4_ship` at (0.90, -6.63, 0.50)
- `engine_5_ship` at (1.95, -6.63, 0.50)
- `socket_0_ship` at (-3.75, 3.40, 1.05)
- `socket_1_ship` at (3.75, 3.40, 1.05)
- `socket_2_ship` at (-3.75, 1.30, 1.05)
- `socket_3_ship` at (3.75, 1.30, 1.05)
- `socket_4_ship` at (-3.75, -1.60, 1.14)
- `socket_5_ship` at (3.75, -1.60, 1.14)
- `socket_6_ship` at (-3.75, -3.60, 1.14)
- `socket_7_ship` at (3.75, -3.60, 1.14)

### Lit faces (the only glow)
- `lamp_y`: 96 faces, e.g. (0.0,3.6) (-0.1,3.5) (0.0,3.5) (0.0,3.5) (0.1,3.5) (0.0,3.4) (-0.1,3.0) (0.0,3.0) (0.0,3.0) (0.0,3.0) ...
- `glass`: 18 faces, e.g. (-0.4,6.7) (0.4,6.7) (-0.4,6.6) (0.4,6.6) (-1.1,6.5) (-1.1,6.5) (1.1,6.5) (1.1,6.5) (-0.0,6.3) (-0.0,6.3) ...
- `lamp_r`: 12 faces, e.g. (-4.5,4.2) (-4.4,4.2) (-4.4,4.2) (-4.4,4.2) (-4.4,4.2) (-4.4,4.2) (4.4,4.2) (4.4,4.2) (4.4,4.2) (4.4,4.2) ...
- `engine_glow`: 6 faces, e.g. (-3.8,-6.5) (3.8,-6.5) (-2.0,-6.6) (-0.9,-6.6) (0.9,-6.6) (2.0,-6.6)
<!-- measured:end -->
