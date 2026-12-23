---
id: mids
name: Mid Speed
family: ships
code: art/fleet2.py
source: art/plans.json (the plan, via art/plan.js)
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
3. **Roof**: a spine ridge from y 3.3 to -2.2 (half width .28, .12 high), a sensor head at y 4.1, two armour plates (colour 1) each side (y 2.6 to .5 and .3 to -1.5, from x .45 to the roof edge). Bridge: 3 dark glass panes (`window_glass`) on each upper slope in the nose (y 4.6 to 3.4); 3 dark glass portholes along the body (y 2 to -1.2).
4. **Stern**: a raised radiator block (colour 1, y -2.8, half 0.85, three vent slots), the engine frame on the stern face, four hexagonal sockets (x +-0.5, deck mid heights).
5. **Nacelles**: the plan's long pointed pods, roof at z 0.9, a colour 2 stripe; two hexagonal struts (z .45) join each to the body; a fin blade on the outer flank (tip z .62, root .95) so the guns clear it.
6. **Guns**: four, at (+-3.0, 1.5) and (+-3.0, -1.3), barbettes .25 high.
7. **Detail layer** (player's ship only): machinery behind the plates, on the nacelle roofs between the guns, a few boxes in the nose, one antenna, one cable run on each strut.
8. **Inside**: Crew and rooms.

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: dark glass windows (`window_glass`: glossy, never lit, never blue; user, 2026-12-13): bridge panes on the nose slopes, portholes along the crew decks, none on pods, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

## Crew and rooms (inside; `06-art-style.md` -> Plan it like a real place; built with `art/rooms.py`)
**Story.** A courier that is shot at. Two decks in a body so narrow that beside the grid there is only a corridor, so its crew of 6 lives and works in the two nacelles (9 x 43 m inside) and flies from the nose of deck 2: captain, pilot, navigator, a gunner for each nacelle, an engineer.

The grid (2 x 5 cells on each deck) and the engine tiles never move. Two passages through the struts (y 0.75 and -1.75) lead from the deck 1 corridor into each nacelle, where a corridor runs along the inner side.
| Need | Where | What is in it |
|---|---|---|
| Bridge, 5 seats | deck 2, nose | the pilots' helm, the captain (yellow) on a step behind it, a station at each wall |
| Gunnery, a seat each | the nose of each nacelle, behind a door | a console looking ahead, a rack of charges |
| Mess and galley | right nacelle (y 0.3..1.2) | the galley counter, two tables, a sofa |
| Lounge and gym | right nacelle (y -0.45..0.3) | a wall of screens, a sofa, a treadmill |
| Crew cabin, 5 of its 6 beds taken | right nacelle (y -1.55..-0.45) | three double bunks, lockers, a table on a rug |
| Captain's cabin | right nacelle (y -2.4..-1.55) | bed, desk, lockers, a sofa for a visitor |
| Bathroom | right nacelle (y -3.2..-2.4) | showers, toilets, washstands |
| Hold | left nacelle (y 0..1.2) | what the courier carries, on pallet racks |
| Workshop | left nacelle (y -1.15..0) | tool wall, workbench, the repair drone |
| Power, fuel | left nacelle (y -2..-1.15 and -3.2..-2) | power cells and a pump; two fuel tanks |
| Suits, airlock, lockers, servers, tools | deck 1, along the corridor beside the grid | on the walls, nothing stands in the way |
| Lab, engine rooms | deck 1 nose; the stern of both decks | the shared lab part, scaled 0.58; screens and cells |

**Light.** Warm where the crew lives, cool where it works, teal and warm at the engines, red in the airlock. Boards on the floor where people live, plates where they work, grating round machines, yellow bay lines where things are stored.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 8.12 x 10.71 x 2.2 cells (across x along x height); lowest z -0.42, highest z 1.78.
- Triangles: 1160.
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
27.7.7472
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
.b.aaa.b.
cb.b.b.bc
n.dieid.o
.hcaaach.
cb.b.b.bc
..d.e.d..
cbcaaacbc
...aaa...
...ddd...
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `paint_1_dark`, `d` = `metal_mid`, `e` = `paint_base_dark`, `h` = `paint_2`, `i` = `window_glass`, `n` = `lamp_r`, `o` = `lamp_g`.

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
- `laser_glow`: 8 faces, e.g. (-3.1,2.7) (-2.9,2.7) (2.9,2.7) (3.1,2.7) (-3.1,-0.1) (-2.9,-0.1) (2.9,-0.1) (3.1,-0.1)
- `lamp_y`: 4 faces, e.g. (-1.9,0.8) (1.9,0.8) (-1.9,-1.8) (1.9,-1.8)
- `engine_glow`: 4 faces, e.g. (-0.5,-5.1) (-0.5,-5.1) (0.5,-5.1) (0.5,-5.1)
- `lamp_r`: 2 faces, e.g. (-3.6,0.5) (1.4,-0.4)
- `lamp_b`: 1 faces, e.g. (0.0,4.1)
- `lamp_g`: 1 faces, e.g. (3.5,0.5)
<!-- measured:end -->
