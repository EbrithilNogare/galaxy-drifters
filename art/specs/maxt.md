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

- Size: 13.75 x 15.33 x 2.87 cells (across x along x height); lowest z -0.45, highest z 2.42.
- Triangles: 1760.
- Materials by surface area: `paint_base_dark` 30%, `metal_dark` 26%, `paint_base` 15%, `paint_1` 12%, `metal_mid` 9%, `paint_1_dark` 7%, `metal_black` 1%.
- Anchors: engine x6, laser x8.
### Top view (front = top row, one character = 1.25 x 1.28 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.45 up in steps of 0.32.
```
...65756...
..3706073..
75780808757
763.....367
7..8.8.8..7
763.....367
7538.8.8357
7638.8.8367
7338.8.8337
7638.8.8367
55788888755
..1988891..
```
Paint map of what is seen from above:
```
...caaac...
..dc.a.cd..
bdcababacdb
cc.db.bd.cc
bd.db.bd.db
bc.db.bd.cb
b.cababac.b
ec.db.bd.ce
bd.db.bd.db
ec.db.bd.ce
b.cababac.b
.....cc....
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `metal_mid`, `d` = `paint_1_dark`, `e` = `metal_dark`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.50, -6.20, 1.72)
- `engine_1` at (-0.50, -6.20, 1.03)
- `engine_2` at (-0.50, -6.20, 0.34)
- `engine_3` at (0.50, -6.20, 1.72)
- `engine_4` at (0.50, -6.20, 1.03)
- `engine_5` at (0.50, -6.20, 0.34)
- `laser_0` at (-5.90, 3.70, 1.67)
- `laser_1` at (5.90, 3.70, 1.67)
- `laser_2` at (-5.90, 1.60, 1.67)
- `laser_3` at (5.90, 1.60, 1.67)
- `laser_4` at (-5.90, -1.40, 1.67)
- `laser_5` at (5.90, -1.40, 1.67)
- `laser_6` at (-5.90, -3.90, 1.67)
- `laser_7` at (5.90, -3.90, 1.67)

### Lit faces (the only glow)
- `window`: 16 faces, e.g. (-6.8,3.9) (6.8,3.9) (-6.8,3.1) (6.8,3.1) (-6.8,2.2) (6.8,2.2) (-6.8,1.4) (6.8,1.4) (-6.8,-1.3) (6.8,-1.3) ...
- `laser_glow`: 16 faces, e.g. (-6.0,4.9) (-5.8,4.9) (5.8,4.9) (6.0,4.9) (-6.0,2.8) (-5.8,2.8) (5.8,2.8) (6.0,2.8) (-6.0,-0.2) (-5.8,-0.2) ...
- `lamp_y`: 10 faces, e.g. (-4.5,3.5) (4.5,3.5) (-4.5,1.5) (4.5,1.5) (-3.5,0.1) (3.5,0.1) (-4.5,-1.9) (4.5,-1.9) (-4.5,-3.9) (4.5,-3.9) ...
- `window_cool`: 6 faces, e.g. (-2.3,7.2) (2.3,7.2) (-2.4,6.7) (2.5,6.7) (-2.6,6.2) (2.6,6.2)
- `engine_glow`: 6 faces, e.g. (-0.5,-7.1) (-0.5,-7.1) (-0.5,-7.1) (0.5,-7.1) (0.5,-7.1) (0.5,-7.1)
- `lamp_g`: 2 faces, e.g. (6.5,4.2) (6.5,-4.8)
- `lamp_r`: 2 faces, e.g. (-6.5,4.2) (-6.5,-4.8)
- `lamp_b`: 1 faces, e.g. (0.0,7.2)
<!-- measured:end -->
