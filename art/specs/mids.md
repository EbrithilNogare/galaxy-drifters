---
id: mids
name: Mid Speed
family: ships
code: art/fleet2.py
source: design/ship-sprites.js (the plan, via art/plan.js)
---
## Job
The courier-interceptor you fly: light, fast, four guns, a pilot who wants to be somewhere else.

## Look in one line
A narrow needle body between two long gun nacelles with a swept fin on each outer flank, cockpit windows in the nose.

## Size
8.25 cells (60 m) across over the nacelles, 9.75 long; two decks; grid 2 x 5, 4 engine slots (2 per deck), 4 laser slots. About 1,200 triangles for hull, guns and thrusters, a light detail layer (about 700).

## Layout
1. **Lower hull** is the plan (nose y 5.56, widest 1.69 either side from y 2.25 to -3.125, stern y -4.19 and 1.25 half wide). Stations y -> (keel, chine, roof z): 5.56 -> (.08, .26, .95); 4.9 -> (-.02, .2, 1.05); 3.5 -> (-.3, .06, 1.35); 2.7 to -3.1 -> (-.42, 0, 1.6); stern -> (-.25, .05, 1.78).
2. **Upper hull** (deck 2) is the plan less 0.45, never narrower than the grid and a walkway (half 1.42); a ledge at z 0.74 (the second floor).
3. **Roof**: a spine ridge from y 3.3 to -2.2 (half width .28, .12 high), a sensor head at y 4.1, two armour plates (colour 1) each side (y 2.6 to .5 and .3 to -1.5, from x .45 to the roof edge). Cool window dashes (3) on each upper slope in the nose (y 4.6 to 3.4), warm dashes (3) along the body (y 2 to -1.2).
4. **Stern**: a raised radiator block (colour 1, y -2.8, half 0.85, three vent slots), the engine frame on the stern face, four hexagonal sockets (x +-0.5, deck mid heights).
5. **Nacelles**: the plan's long pointed pods, roof at z 0.9, four window dashes on the outer shoulder, a colour 2 stripe; two hexagonal struts (z .45) join each to the body; a fin blade on the outer flank (tip z .62, root .95) so the guns clear it.
6. **Guns**: four, at (+-3.0, 1.5) and (+-3.0, -1.3), barbettes .25 high.
7. **Detail layer** (player's ship only): machinery behind the plates, on the nacelle roofs between the guns, a few boxes in the nose, one antenna, one cable run on each strut.
8. **Inside**: deck 1 has the lab (scaled to 0.58 to fit), suits, lockers and tools on the right, screens, galley and racks on the left, engine room behind with machines and tanks, and in the one-deck nacelles power cells (right) and fuel tanks (left). Deck 2 is crew capsules, lockers and screens, a bridge in the nose with a holo table; no nacelles.

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: cool cockpit/skylight dashes, warm window dashes on pod flanks, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 8.12 x 10.71 x 2.2 cells (across x along x height); lowest z -0.42, highest z 1.78.
- Triangles: 1170.
- Materials by surface area: `paint_base_dark` 32%, `metal_dark` 20%, `paint_base` 13%, `paint_1_dark` 12%, `metal_mid` 9%, `paint_1` 8%, `paint_2_dark` 2%, `paint_2` 2%.
- Anchors: engine x4, laser x4.
### Top view (front = top row, one character = 0.9 x 0.89 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.42 up in steps of 0.24.
```
....6....
...676...
...777...
.7688867.
7747.7477
544888445
47.7.7.74
774888477
554.8.455
556888655
554989455
...777...
```
Paint map of what is seen from above:
```
....a....
...aaa...
...aaa...
cc.aaa.cc
cb.b.b.bc
g.dgegd.g
gicaaacig
cb.b.b.bc
g.d.e.d.g
cbcaaacbc
...aaa...
...ddd...
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `paint_1_dark`, `d` = `metal_mid`, `e` = `paint_base_dark`, `g` = `window`, `i` = `paint_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.50, -4.20, 1.03)
- `engine_1` at (-0.50, -4.20, 0.34)
- `engine_2` at (0.50, -4.20, 1.03)
- `engine_3` at (0.50, -4.20, 0.34)
- `laser_0` at (-3.00, 1.50, 1.15)
- `laser_1` at (3.00, 1.50, 1.15)
- `laser_2` at (-3.00, -1.30, 1.15)
- `laser_3` at (3.00, -1.30, 1.15)

### Lit faces (the only glow)
- `window`: 14 faces, e.g. (-1.2,1.5) (1.2,1.5) (-3.6,1.0) (3.6,1.0) (-1.2,0.4) (1.2,0.4) (-3.7,-0.2) (3.7,-0.2) (-1.2,-0.7) (1.2,-0.7) ...
- `laser_glow`: 8 faces, e.g. (-3.1,2.7) (-2.9,2.7) (2.9,2.7) (3.1,2.7) (-3.1,-0.1) (-2.9,-0.1) (2.9,-0.1) (3.1,-0.1)
- `window_cool`: 6 faces, e.g. (-0.4,4.4) (0.4,4.4) (-0.5,4.0) (0.5,4.0) (-0.7,3.6) (0.7,3.6)
- `lamp_y`: 4 faces, e.g. (-1.9,0.8) (1.9,0.8) (-1.9,-1.8) (1.9,-1.8)
- `engine_glow`: 4 faces, e.g. (-0.5,-5.1) (-0.5,-5.1) (0.5,-5.1) (0.5,-5.1)
- `lamp_b`: 1 faces, e.g. (0.0,4.1)
- `lamp_g`: 1 faces, e.g. (3.5,0.5)
- `lamp_r`: 1 faces, e.g. (-3.6,0.5)
<!-- measured:end -->
