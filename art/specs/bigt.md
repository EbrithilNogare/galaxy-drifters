---
id: bigt
name: Big Transporter
family: ships
code: art/fleet2.py
source: design/ship-sprites.js (the plan, via art/plan.js)
---
## Job
The freighter: the biggest hold of the lower classes, with enough guns to look unfriendly.

## Look in one line
A wide slab hold under three rows of paired cargo hatches, a cab in front, two sponsons either side that carry the guns.

## Size
9.5 cells (69 m) across over the sponsons, 12.6 long; two decks; grid 4 x 8, 4 engine slots (2 per deck), 6 laser slots. About 1,400 triangles for hull, guns and thrusters.

## Layout
1. **Lower hull** is the plan (nose y 6.94, widest 3.5 from y 4.6 to -4.75, stern -5.69 at 2.63). Stations y -> (keel, chine, roof z): 6.25 -> (0, .2, 1.3); 4.7 -> (-.3, .05, 1.6); 4.2 to -4.75 -> (-.42, 0, 1.62); stern -> (-.25, .05, 1.78).
2. **Upper hull**: the plan less 0.7 (ledge 0.7 wide along both flanks).
3. **Roof**: eight hatch plates (colour 1) in two columns, four rows, a dark seam down the middle, a sensor head at y 5.6, cool window dashes on the cab slopes; an airlock hatch (hazard frame) on each ledge at y .5.
4. **Stern**: radiator block (y -3.9), engine frame, two sockets (x +-.5).
5. **Sponsons**: the plan's two pods per side, roof z 1.0, only the part outside the body (x from 3.3).
6. **Guns**: six, three each side on the sponsons at x +-4.1, y 3.0, 1.1 and -2.4, barbettes .3 high.
7. **Detail layer**: machinery on the sponson roofs, behind the last hatch, near the cab, one antenna.
8. **Inside**: the hold: crates along both sides on deck 1, stacks of three on deck 2; the lab (full size) in the nose, suits and lockers by the cab; an airlock under each ledge hatch; sponsons are cargo bays on deck 1; the bridge on deck 2.

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: cool cockpit/skylight dashes, warm window dashes on pod flanks, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 8.12 x 11.87 x 1.46 cells (across x along x height); lowest z -0.06, highest z 1.4.
- Triangles: 4084.
- Materials by surface area: `metal_dark` 49%, `paint_main` 31%, `paint_accent` 6%, `paint_main_dark` 5%, `paint_accent_light` 4%, `metal` 2%, `paint_accent_dark` 1%, `metal_light` 1%.
- Anchors: engine_0_ship x1, engine_1_ship x1, engine_2_ship x1, engine_3_ship x1, socket_0_ship x1, socket_1_ship x1, socket_2_ship x1, socket_3_ship x1, socket_4_ship x1, socket_5_ship x1.
### Top view (front = top row, one character = 1.01 x 0.99 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.06 up in steps of 0.16.
```
.689886.
..8888..
77888877
88777788
77777777
88777788
77777777
77777777
88777788
88777788
77778777
.666666.
```
Paint map of what is seen from above:
```
..agba..
.aegeea.
aa.ee.aa
baccccab
aa.bb.aa
ba.ab.ab
aabcbbaa
ad.cc.da
aa.bb.aa
aaccccaa
dabjibad
.bbffbb.
```
Key: `a` = `paint_main`, `b` = `metal_dark`, `c` = `paint_accent`, `d` = `paint_main_dark`, `e` = `paint_accent_light`, `f` = `metal`, `g` = `glass`, `i` = `metal_black`, `j` = `hazard`.

### Anchors (x, y, z in cells)
- `engine_0_ship` at (-1.85, -6.08, 0.48)
- `engine_1_ship` at (-0.75, -6.08, 0.48)
- `engine_2_ship` at (0.75, -6.08, 0.48)
- `engine_3_ship` at (1.85, -6.08, 0.48)
- `socket_0_ship` at (-3.20, 2.25, 1.26)
- `socket_1_ship` at (3.20, 2.25, 1.26)
- `socket_2_ship` at (-3.20, 0.55, 1.26)
- `socket_3_ship` at (3.20, 0.55, 1.26)
- `socket_4_ship` at (-3.20, -3.05, 1.26)
- `socket_5_ship` at (3.20, -3.05, 1.26)

### Lit faces (the only glow)
- `lamp_y`: 102 faces, e.g. (0.0,3.9) (0.0,3.9) (0.1,3.9) (-0.1,3.8) (0.0,3.8) (0.0,3.8) (-3.9,2.0) (-3.9,2.0) (-3.9,2.0) (-3.9,2.0) ...
- `glass`: 18 faces, e.g. (-0.6,5.5) (-0.6,5.5) (0.6,5.5) (0.6,5.5) (-1.3,5.3) (-1.3,5.3) (1.3,5.3) (1.3,5.3) (-0.0,5.0) (0.0,5.0) ...
- `lamp_r`: 12 faces, e.g. (-4.0,3.0) (4.0,3.0) (-4.1,2.9) (-4.0,2.9) (-4.0,2.9) (-3.9,2.9) (3.9,2.9) (4.0,2.9) (4.0,2.9) (4.1,2.9) ...
- `engine_glow`: 4 faces, e.g. (-1.8,-6.1) (-0.8,-6.1) (0.8,-6.1) (1.9,-6.1)
<!-- measured:end -->
