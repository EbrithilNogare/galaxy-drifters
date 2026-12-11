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

- Size: 9.6 x 13.89 x 1.34 cells (across x along x height); lowest z -0.06, highest z 1.28.
- Triangles: 3668.
- Materials by surface area: `metal_dark` 49%, `paint_main` 35%, `paint_main_dark` 4%, `paint_accent` 4%, `metal` 2%, `metal_black` 2%, `metal_light` 2%, `core_glow` 1%.
- Anchors: engine_0_ship x1, engine_1_ship x1, engine_2_ship x1, engine_3_ship x1, engine_4_ship x1, engine_5_ship x1, engine_6_ship x1, engine_7_ship x1, socket_0_ship x1, socket_1_ship x1, socket_2_ship x1, socket_3_ship x1, socket_4_ship x1, socket_5_ship x1, socket_6_ship x1, socket_7_ship x1.
### Top view (front = top row, one character = 1.2 x 1.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.06 up in steps of 0.15.
```
...77...
...77...
...870..
53677635
..7777..
55877855
55889855
65789756
65489456
55489455
55789755
55555555
```
Paint map of what is seen from above:
```
...dd...
...aa...
...bf...
a.affa.a
a.abba.a
.ababba.
abgbbgba
baaggaab
abdhbdba
ca.gg.ac
bbbgbbbb
aebaabea
```
Key: `a` = `paint_main`, `b` = `metal_dark`, `c` = `paint_main_dark`, `d` = `paint_accent`, `e` = `metal`, `f` = `glass`, `g` = `metal_black`, `h` = `core_glow`.

### Anchors (x, y, z in cells)
- `engine_0_ship` at (-1.75, -5.03, 0.42)
- `engine_1_ship` at (-0.85, -5.03, 0.42)
- `engine_2_ship` at (0.85, -5.03, 0.42)
- `engine_3_ship` at (1.75, -5.03, 0.42)
- `engine_4_ship` at (-4.30, -5.48, 0.36)
- `engine_5_ship` at (-3.50, -5.48, 0.36)
- `engine_6_ship` at (3.50, -5.48, 0.36)
- `engine_7_ship` at (4.30, -5.48, 0.36)
- `socket_0_ship` at (-1.30, 2.55, 1.09)
- `socket_1_ship` at (1.30, 2.55, 1.09)
- `socket_2_ship` at (-1.30, 1.05, 1.09)
- `socket_3_ship` at (1.30, 1.05, 1.09)
- `socket_4_ship` at (-3.85, 0.20, 0.80)
- `socket_5_ship` at (3.85, 0.20, 0.80)
- `socket_6_ship` at (-3.85, -1.70, 0.80)
- `socket_7_ship` at (3.85, -1.70, 0.80)

### Lit faces (the only glow)
- `core_glow`: 32 faces, e.g. (-0.2,0.6) (-0.1,0.6) (-0.1,0.6) (-0.1,0.6) (-0.0,0.6) (-0.0,0.6) (0.0,0.6) (0.1,0.6) (0.1,0.6) (0.1,0.6) ...
- `glass`: 22 faces, e.g. (-0.2,6.1) (-0.2,6.1) (0.2,6.1) (0.2,6.1) (-0.5,5.6) (-0.5,5.6) (0.5,5.6) (0.5,5.6) (0.0,5.0) (0.0,5.0) ...
- `lamp_r`: 12 faces, e.g. (-4.7,-4.3) (4.7,-4.3) (-4.8,-4.5) (-4.7,-4.5) (-4.7,-4.5) (-4.7,-4.5) (4.7,-4.5) (4.7,-4.5) (4.7,-4.5) (4.8,-4.5) ...
- `engine_glow`: 8 faces, e.g. (-1.8,-5.0) (-0.9,-5.0) (0.9,-5.0) (1.8,-5.0) (-4.3,-5.5) (-3.5,-5.5) (3.5,-5.5) (4.3,-5.5)
<!-- measured:end -->
