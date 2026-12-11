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

- Size: 11.38 x 13.71 x 2.62 cells (across x along x height); lowest z -0.4, highest z 2.22.
- Triangles: 1406.
- Materials by surface area: `paint_base_dark` 33%, `metal_dark` 21%, `paint_base` 17%, `paint_1_dark` 12%, `paint_1` 6%, `metal_mid` 4%, `paint_2_dark` 4%, `paint_2` 2%.
- Anchors: engine x6, laser x6.
### Top view (front = top row, one character = 1.14 x 1.14 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.29.
```
....44....
....77....
...4774...
3447777443
2..6..6..2
4047777404
.76777767.
.77....77.
.7.7887.7.
2776996772
4667777664
...6776...
```
Paint map of what is seen from above:
```
.....a....
....aa....
....aa....
...acaa...
..bbccbb..
m.abccba.l
.cbacaabc.
ba.bccb.ab
.cbbddbbc.
.d.aeaa.d.
.caa.aaac.
....ddd...
```
Key: `a` = `paint_base`, `b` = `paint_1_dark`, `c` = `paint_1`, `d` = `metal_mid`, `e` = `metal_dark`, `l` = `lamp_g`, `m` = `lamp_r`.

### Anchors (x, y, z in cells)
- `engine_0` at (-1.00, -5.20, 1.03)
- `engine_1` at (-1.00, -5.20, 0.34)
- `engine_2` at (0.00, -5.20, 1.03)
- `engine_3` at (0.00, -5.20, 0.34)
- `engine_4` at (1.00, -5.20, 1.03)
- `engine_5` at (1.00, -5.20, 0.34)
- `laser_0` at (0.00, 4.90, 1.65)
- `laser_1` at (-3.60, -0.70, 1.67)
- `laser_2` at (3.60, -0.70, 1.67)
- `laser_3` at (0.00, -3.30, 2.00)
- `laser_4` at (-3.60, -3.40, 1.67)
- `laser_5` at (3.60, -3.40, 1.67)

### Lit faces (the only glow)
- `window`: 14 faces, e.g. (-1.7,2.6) (1.8,2.6) (-1.7,1.8) (1.8,1.8) (-1.7,0.9) (1.8,0.9) (-4.3,-0.7) (4.3,-0.7) (-4.3,-1.7) (4.3,-1.7) ...
- `laser_glow`: 12 faces, e.g. (-0.1,6.1) (0.1,6.1) (-3.7,0.5) (-3.5,0.5) (3.5,0.5) (3.7,0.5) (-0.1,-2.1) (0.1,-2.1) (-3.7,-2.2) (-3.5,-2.2) ...
- `window_cool`: 6 faces, e.g. (-0.5,6.1) (0.5,6.1) (-0.6,5.8) (0.6,5.8) (-0.7,5.4) (0.7,5.4)
- `engine_glow`: 6 faces, e.g. (-1.0,-6.1) (-1.0,-6.1) (0.0,-6.1) (0.0,-6.1) (1.0,-6.1) (1.0,-6.1)
- `lamp_b`: 1 faces, e.g. (0.0,6.0)
- `lamp_g`: 1 faces, e.g. (5.0,1.2)
- `lamp_r`: 1 faces, e.g. (-5.0,1.2)
<!-- measured:end -->
