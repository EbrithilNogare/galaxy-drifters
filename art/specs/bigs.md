---
id: bigs
name: Big Speed
family: ships
code: art/fleet2.py
source: design/ship-sprites.js (the plan, via art/plan.js)
---
## Job
The delta: a big fast ship that wants to dive in, shoot and leave.

## Look in one line
A long dagger body with a swept wing on each side, a gun nacelle on the wing and a fin on its edge; two more guns on the nose spine.

## Size
11.5 cells (84 m) across over the fins, 12.75 long; two decks; grid 3 x 7, 6 engine slots (3 per deck), 6 laser slots. About 1,400 triangles for hull, guns and thrusters.

## Layout
1. **Lower hull** is the plan (nose y 7.56, 2.19 half wide from y 3.5 to -4.125, stern -5.19 at 1.94). Stations y -> (keel, chine, roof z): 6.75 -> (0, .22, 1.05); 4.875 -> (-.2, .12, 1.25); 3.7 to -4.125 -> (-.4, 0, 1.6); stern -> (-.25, .05, 1.78).
2. **Upper hull**: the plan less 0.5, at least grid + .42 (half 1.92).
3. **Roof**: a sensor head at y 6.0, cool window dashes on the nose slopes, warm dashes along the body, two armour plates each side (y 3.2 to .8, .4 to -1.8).
4. **Stern**: radiator block (y -3.7), engine frame, three sockets (x -1, 0, 1).
5. **Wings**: the plan's delta (one deck, roof z .8, base paint on top), its part inside the body not built. **Nacelles**: the plan's second pod on each wing, two decks high (roof 1.42), window dashes; **fins**: blades on the wing's outer edge (tip .55, root .95).
6. **Guns**: six: (+-3.6, -.7) and (+-3.6, -3.4) on the nacelles (barbettes .25), (0, 4.9) and (0, -3.3) on the body roof (barbettes .4).
7. **Detail layer**: behind the plates, on the nacelles and wings, in the nose, one antenna, no cable runs (no struts).
8. **Inside**: deck 1 has the lab (scaled to 0.75), suits, lockers, tools, screens, galley, racks, the engine room, and in the wings power cells (right) and fuel tanks (left); deck 2 is capsules, racks, a bridge with a holo table in the nose, and the nacelles' magazines with a hoist under every gun.

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: cool cockpit/skylight dashes, warm window dashes on pod flanks, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 10.7 x 13.22 x 1.26 cells (across x along x height); lowest z -0.06, highest z 1.2.
- Triangles: 2980.
- Materials by surface area: `metal_dark` 47%, `paint_main` 35%, `paint_main_dark` 8%, `paint_accent` 4%, `metal` 2%, `glass` 1%, `metal_light` 1%, `metal_black` 1%.
- Anchors: engine_0_ship x1, engine_1_ship x1, engine_2_ship x1, engine_3_ship x1, engine_4_ship x1, engine_5_ship x1, socket_0_ship x1, socket_1_ship x1, socket_2_ship x1, socket_3_ship x1, socket_4_ship x1, socket_5_ship x1.
### Top view (front = top row, one character = 1.07 x 1.1 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.06 up in steps of 0.14.
```
....77....
....77....
...6776...
...6776...
....77....
....77....
4..6666..4
4..6666..4
3976666793
3976666793
4836666384
4876666784
```
Paint map of what is seen from above:
```
....dd....
....aa....
...aaaa...
....bf....
....bg....
....ba....
d..ahha..d
daahbbhaad
dacdhbdcad
acahhehaca
kbabjgbabk
abebaabeba
```
Key: `a` = `paint_main`, `b` = `metal_dark`, `c` = `paint_main_dark`, `d` = `paint_accent`, `e` = `metal`, `f` = `glass`, `g` = `metal_black`, `h` = `metal_mid`, `j` = `hazard`, `k` = `lamp_r`.

### Anchors (x, y, z in cells)
- `engine_0_ship` at (-1.15, -5.38, 0.42)
- `engine_1_ship` at (1.15, -5.38, 0.42)
- `engine_2_ship` at (-3.84, -5.91, 0.55)
- `engine_3_ship` at (-3.36, -5.91, 0.55)
- `engine_4_ship` at (3.36, -5.91, 0.55)
- `engine_5_ship` at (3.84, -5.91, 0.55)
- `socket_0_ship` at (-0.55, 2.05, 0.99)
- `socket_1_ship` at (0.55, 2.05, 0.99)
- `socket_2_ship` at (-3.60, -2.40, 1.16)
- `socket_3_ship` at (3.60, -2.40, 1.16)
- `socket_4_ship` at (-3.60, -3.55, 1.16)
- `socket_5_ship` at (3.60, -3.55, 1.16)

### Lit faces (the only glow)
- `glass`: 22 faces, e.g. (-0.2,4.8) (-0.2,4.8) (0.2,4.8) (0.2,4.8) (-0.5,4.3) (-0.5,4.3) (0.5,4.3) (0.5,4.3) (-0.0,3.8) (0.0,3.8) ...
- `lamp_r`: 12 faces, e.g. (-5.2,-4.4) (5.2,-4.4) (-5.3,-4.6) (-5.2,-4.6) (-5.2,-4.6) (-5.1,-4.6) (5.1,-4.6) (5.2,-4.6) (5.2,-4.6) (5.3,-4.6) ...
- `engine_glow`: 6 faces, e.g. (-1.1,-5.3) (1.1,-5.3) (-3.8,-5.9) (-3.4,-5.9) (3.4,-5.9) (3.8,-5.9)
<!-- measured:end -->
