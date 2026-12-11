---
id: maxs
name: Max Speed
family: ships
code: art/fleet2.py
source: design/ship-sprites.js (the plan, via art/plan.js)
---
## Job
The dart: the fastest of the Max class, eight engines and a gun wall in each wing.

## Look in one line
A needle body with a swept pod and fin on each side, four guns on each pod, the widest stern of the fleet.

## Size
11.5 cells (83 m) across over the fins, 12.4 long; two decks; grid 4 x 6, 8 engine slots (4 per deck), 8 laser slots. About 1,600 triangles for hull, guns and thrusters.

## Layout
1. **Lower hull** is the plan (nose y 7.69, 2.75 half wide from y 2.875 to -3.625, stern -4.69 at 2.5). Stations y -> (keel, chine, roof z): 6.62 -> (.02, .2, 1.1); 4.5 -> (-.25, .1, 1.4); 3.3 to -3.6 -> (-.42, 0, 1.6); stern -> (-.25, .05, 1.8).
2. **Upper hull**: the plan less 0.4, at least grid + .42.
3. **Roof**: a spine ridge y 3.2 to -2.9, a sensor head at y 5.2, two armour plates each side, cool window dashes in the nose, warm along the body.
4. **Stern**: radiator block (y -3.1, half 1.6), engine frame, four sockets (x -1.5 to 1.5).
5. **Pods**: the plan's swept pods, one deck (roof z .95), two struts each (z .45); **fins**: blades on the outer flank (tip .6, root .95).
6. **Guns**: eight, four on each pod: (+-4.8, 4.2), (+-4.4, 2.0), (+-4.4, -.2), (+-4.4, -2.4), barbettes .25 high.
7. **Detail layer**: behind the plates, on the pod roofs, in the nose, one antenna, one cable run on each strut.
8. **Inside**: deck 1: the lab (scaled to 0.97), suits, lockers, tools, screens, galley, racks, the engine room with four tiles, power cells (right pod) and fuel tanks (left pod); deck 2: capsules, servers, lockers, a bridge with a holo table.

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: cool cockpit/skylight dashes, warm window dashes on pod flanks, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 11.38 x 13.33 x 2.22 cells (across x along x height); lowest z -0.42, highest z 1.8.
- Triangles: 1614.
- Materials by surface area: `paint_base_dark` 28%, `metal_dark` 22%, `paint_base` 13%, `paint_1_dark` 11%, `paint_1` 9%, `metal_mid` 8%, `paint_2_dark` 4%, `paint_2` 3%.
- Anchors: engine x8, laser x8.
### Top view (front = top row, one character = 1.14 x 1.11 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.42 up in steps of 0.25.
```
....66....
55..66..55
7..6886..7
7668008667
6778888776
7777..7777
6778888776
7777..7777
6778888776
7768888677
5578888755
..497794..
```
Paint map of what is seen from above:
```
.....a....
....aa....
c...jj...c
bc.a.aa.cb
cb.a.aa.bc
hedb..bdeh
.dcafaacd.
cb.b..b.bc
.ddb..bdd.
.edafaade.
cbdabaadbc
...dddd...
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `paint_1_dark`, `d` = `metal_mid`, `e` = `metal_dark`, `f` = `paint_base_dark`, `h` = `paint_2`, `j` = `metal_light`.

### Anchors (x, y, z in cells)
- `engine_0` at (-1.50, -4.70, 1.03)
- `engine_1` at (-1.50, -4.70, 0.34)
- `engine_2` at (-0.50, -4.70, 1.03)
- `engine_3` at (-0.50, -4.70, 0.34)
- `engine_4` at (0.50, -4.70, 1.03)
- `engine_5` at (0.50, -4.70, 0.34)
- `engine_6` at (1.50, -4.70, 1.03)
- `engine_7` at (1.50, -4.70, 0.34)
- `laser_0` at (-4.80, 4.20, 1.20)
- `laser_1` at (4.80, 4.20, 1.20)
- `laser_2` at (-4.40, 2.00, 1.20)
- `laser_3` at (4.40, 2.00, 1.20)
- `laser_4` at (-4.40, -0.20, 1.20)
- `laser_5` at (4.40, -0.20, 1.20)
- `laser_6` at (-4.40, -2.40, 1.20)
- `laser_7` at (4.40, -2.40, 1.20)

### Lit faces (the only glow)
- `laser_glow`: 16 faces, e.g. (-4.9,5.4) (-4.7,5.4) (4.7,5.4) (4.9,5.4) (-4.5,3.2) (-4.3,3.2) (4.3,3.2) (4.5,3.2) (-4.5,1.0) (-4.3,1.0) ...
- `engine_glow`: 8 faces, e.g. (-1.5,-5.6) (-1.5,-5.6) (-0.5,-5.6) (-0.5,-5.6) (0.5,-5.6) (0.5,-5.6) (1.5,-5.6) (1.5,-5.6)
- `window_cool`: 6 faces, e.g. (-0.6,5.8) (0.6,5.8) (-0.8,5.4) (0.8,5.4) (-0.9,5.0) (0.9,5.0)
- `window`: 6 faces, e.g. (-2.2,2.0) (2.3,2.0) (-2.2,0.5) (2.3,0.5) (-2.2,-1.0) (2.3,-1.0)
- `lamp_y`: 4 faces, e.g. (-3.2,1.4) (3.2,1.4) (-3.2,-2.0) (3.2,-2.0)
- `lamp_b`: 1 faces, e.g. (0.0,5.2)
- `lamp_g`: 1 faces, e.g. (5.0,3.0)
- `lamp_r`: 1 faces, e.g. (-5.0,3.0)
<!-- measured:end -->
