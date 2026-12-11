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

- Size: 9.5 x 13.58 x 2.2 cells (across x along x height); lowest z -0.42, highest z 1.78.
- Triangles: 1412.
- Materials by surface area: `paint_base_dark` 28%, `metal_dark` 27%, `paint_base` 17%, `paint_1` 12%, `paint_1_dark` 8%, `metal_mid` 6%, `metal_black` 1%.
- Anchors: engine x4, laser x6.
### Top view (front = top row, one character = 1.19 x 1.13 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.42 up in steps of 0.24.
```
.478774.
.888888.
78888887
7......7
78888887
75....57
58888885
7......7
78888887
58888885
58888885
.497794.
```
Paint map of what is seen from above:
```
..a.aa..
.cajaac.
bcb.abcb
e.b..b.e
bdb..bdb
bib..bib
bcb.abcb
c.b..b.c
bdb..bdb
bdb.fbdb
.cabaac.
...cc...
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `metal_mid`, `d` = `paint_1_dark`, `e` = `metal_dark`, `f` = `metal_black`, `i` = `hazard`, `j` = `metal_light`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.50, -5.70, 1.03)
- `engine_1` at (-0.50, -5.70, 0.34)
- `engine_2` at (0.50, -5.70, 1.03)
- `engine_3` at (0.50, -5.70, 0.34)
- `laser_0` at (-4.10, 3.00, 1.30)
- `laser_1` at (4.10, 3.00, 1.30)
- `laser_2` at (-4.10, 1.10, 1.30)
- `laser_3` at (4.10, 1.10, 1.30)
- `laser_4` at (-4.10, -2.40, 1.30)
- `laser_5` at (4.10, -2.40, 1.30)

### Lit faces (the only glow)
- `window`: 16 faces, e.g. (-4.7,3.2) (4.7,3.2) (-4.7,2.5) (4.7,2.5) (-4.7,1.9) (4.7,1.9) (-4.7,1.2) (4.7,1.2) (-4.7,-1.2) (4.7,-1.2) ...
- `laser_glow`: 12 faces, e.g. (-4.2,4.2) (-4.0,4.2) (4.0,4.2) (4.2,4.2) (-4.2,2.3) (-4.0,2.3) (4.0,2.3) (4.2,2.3) (-4.2,-1.2) (-4.0,-1.2) ...
- `window_cool`: 6 faces, e.g. (-2.1,5.8) (2.1,5.8) (-2.3,5.3) (2.3,5.3) (-2.5,4.8) (2.5,4.8)
- `engine_glow`: 4 faces, e.g. (-0.5,-6.6) (-0.5,-6.6) (0.5,-6.6) (0.5,-6.6)
- `lamp_y`: 2 faces, e.g. (-3.2,0.1) (3.2,0.1)
- `lamp_g`: 2 faces, e.g. (4.4,3.5) (4.4,-4.0)
- `lamp_r`: 2 faces, e.g. (-4.4,3.5) (-4.4,-4.0)
- `lamp_b`: 1 faces, e.g. (0.0,5.6)
<!-- measured:end -->
