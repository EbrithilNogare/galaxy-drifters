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

- Size: 12.6 x 12.52 x 2.41 cells (across x along x height); lowest z -0.06, highest z 2.35.
- Triangles: 4112.
- Materials by surface area: `metal_dark` 42%, `paint_main` 34%, `paint_main_dark` 9%, `paint_accent` 7%, `metal_black` 3%, `metal` 1%, `metal_light` 1%, `glass` 1%.
- Anchors: engine_0_ship x1, engine_1_ship x1, engine_2_ship x1, engine_3_ship x1, engine_4_ship x1, engine_5_ship x1, socket_0_ship x1, socket_1_ship x1, socket_2_ship x1, socket_3_ship x1, socket_4_ship x1, socket_5_ship x1, socket_6_ship x1, socket_7_ship x1, socket_8_ship x1, socket_9_ship x1.
### Top view (front = top row, one character = 1.05 x 1.04 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.06 up in steps of 0.27.
```
....5555....
2..454554..2
444444444444
444444444444
444444444444
4.44444444.4
4.4.4444.4.4
444.6466.444
.4436666344.
2443.66.3442
444466694444
33.444444.33
```
Paint map of what is seen from above:
```
....adea....
d..agdbga..d
daaaaaacaaad
aabfaaaafbaa
bebbaababbeb
aaafcabafaaa
aaaaaabcaaaa
.jj.addc.jj.
aaabdafdbaaa
.jb.dddd.bj.
daaabdebaaad
df.fbffbf.fd
```
Key: `a` = `paint_main`, `b` = `metal_dark`, `c` = `paint_main_dark`, `d` = `paint_accent`, `e` = `metal_black`, `f` = `metal`, `g` = `glass`, `j` = `lamp_y`.

### Anchors (x, y, z in cells)
- `engine_0_ship` at (-5.25, -5.43, 0.50)
- `engine_1_ship` at (5.25, -5.43, 0.50)
- `engine_2_ship` at (-2.00, -6.35, 0.52)
- `engine_3_ship` at (-0.80, -6.35, 0.52)
- `engine_4_ship` at (0.80, -6.35, 0.52)
- `engine_5_ship` at (2.00, -6.35, 0.52)
- `socket_0_ship` at (-5.18, 2.95, 1.19)
- `socket_1_ship` at (-4.22, 2.95, 1.19)
- `socket_2_ship` at (4.22, 2.95, 1.19)
- `socket_3_ship` at (5.18, 2.95, 1.19)
- `socket_4_ship` at (-5.18, 1.35, 1.19)
- `socket_5_ship` at (-4.22, 1.35, 1.19)
- `socket_6_ship` at (4.22, 1.35, 1.19)
- `socket_7_ship` at (5.18, 1.35, 1.19)
- `socket_8_ship` at (-0.62, 0.90, 1.23)
- `socket_9_ship` at (0.62, 0.90, 1.23)

### Lit faces (the only glow)
- `lamp_y`: 192 faces, e.g. (-5.2,-1.5) (-5.2,-1.5) (-5.2,-1.5) (-5.2,-1.5) (-5.1,-1.5) (-4.1,-1.5) (-4.0,-1.5) (-4.0,-1.5) (-4.0,-1.5) (-4.0,-1.5) ...
- `core_glow`: 66 faces, e.g. (0.0,5.7) (-0.8,5.6) (0.0,5.6) (0.0,5.6) (0.0,5.6) (0.8,5.6) (-1.4,4.0) (1.5,4.0) (-1.5,3.9) (-1.5,3.9) ...
- `glass`: 28 faces, e.g. (-0.4,4.9) (0.4,4.9) (-0.4,4.8) (0.4,4.8) (-1.1,4.7) (1.0,4.7) (-1.0,4.6) (1.0,4.6) (-1.2,4.3) (-1.2,4.3) ...
- `lamp_r`: 13 faces, e.g. (1.4,-4.3) (1.3,-4.4) (1.4,-4.4) (1.4,-4.4) (1.4,-4.4) (1.4,-4.4) (1.4,-4.4) (1.4,-4.4) (1.4,-4.4) (1.4,-4.4) ...
- `engine_glow`: 6 faces, e.g. (-5.2,-5.4) (5.3,-5.4) (-2.0,-6.3) (-0.8,-6.3) (0.8,-6.3) (2.0,-6.3)
<!-- measured:end -->
