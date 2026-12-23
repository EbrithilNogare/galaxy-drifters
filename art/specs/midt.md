---
id: midt
name: Mid Transporter
family: ships
code: art/fleet2.py
source: art/plans.json (the plan, via art/plan.js)
---
## Job
The hauler you fly: a hold with an engine, and just enough guns to argue.

## Look in one line
A boxy hold under two columns of cargo hatches, a rounded cab in front, two cargo pods either side on short struts, a gun on every pod.

## Size
8.5 cells (62 m) across over the pods, 10.5 long; two decks; grid 3 x 6, 2 engine slots (1 per deck), 4 laser slots (one per pod). About 1,200 triangles for hull, guns and thrusters.

## Layout
1. **Lower hull**: one outline for the plan's nose and hull (nose y 5.81, 1.125 half wide, widening to 2.44 at y 4.1, straight to y -4 at 2.375, stern -4.69 at 1.75). Stations y -> (keel, chine, roof z): 5.81 -> (.1, .3, 1.1); 5.19 -> (0, .2, 1.35); 4.4 -> (-.35, .05, 1.55); 3.7 to -4 -> (-.45, 0, 1.62); stern -> (-.25, .05, 1.75).
2. **Upper hull** is the plan less 0.55, at least grid + .42 wide (half 1.92).
3. **Roof**: six hatch plates (colour 1) in two columns, three rows (y 3 to 1, .8 to -1.2, -1.4 to -3), a dark seam down the middle, a sensor head at y 4.9, three dark glass bridge panes (`window_glass`) each side on the cab slopes.
4. **Stern**: radiator block (y -3.3, half 1.0), engine frame, two sockets (x +-0.5).
5. **Cargo pods**: the plan's two pods per side, roof z 1.42 (two decks high), joined to the body by two hexagonal struts (z .55).
6. **Guns**: four, one on each pod: (+-3.55, 2.3) and (+-3.55, -2.25), barbettes .25 high.
7. **Detail layer**: machinery on the pod roofs and behind the last hatch, one antenna, one cable run on each strut.
8. **Inside**: Crew and rooms.

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: dark glass windows (`window_glass`: glossy, never lit, never blue; user, 2026-12-13): bridge panes on the nose slopes, portholes along the crew decks, none on pods, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

## Crew and rooms (inside; `06-art-style.md` -> Plan it like a real place; built with `art/rooms.py`)
**Story.** A freighter that is away for weeks. The crew of 8 lives beside the freight, not in it: captain, pilot, loadmaster, two gunners, an engineer, two deckhands. The right pods are for people, the left pods for the ship.

The grid (3 x 6 cells on each deck) and the engine tiles never move. On deck 1 four passages (y 1.9 and -2.47) lead from the walkway into the pods. A corridor runs along the inner side of every pod; at its front end a door opens to the landing with the ladder to the pod's other deck.
| Need | Where | What is in it |
|---|---|---|
| Bridge, 5 seats | deck 2, nose | the pilots' helm, the captain (yellow) on a step behind it, a holo table, a station at each wall, big screens ahead |
| Mess and galley | right front pod, deck 1 | the galley counter, a table, a sofa |
| Lounge and gym | right front pod, deck 1 | a wall of screens, a sofa, a table, a treadmill |
| Captain's cabin | right front pod, deck 2 | bed, desk, lockers |
| Two crew cabins, 7 of 12 beds taken | right rear pod, deck 2 | double bunks along the hull, lockers, a table |
| Bathrooms | right pods, deck 2 | showers, toilets, washstands |
| Gunnery, a seat each | left pods, deck 2, under the guns | a console, a wall of charges |
| Stores | left front pod (both decks), right rear pod, deck 1 | pallet racks |
| Workshop | left front pod, deck 1 | tool wall, workbench, the repair drone |
| Power and fuel | left rear pod | the reactor and its cells, six tanks on two decks |
| Engine halls | the stern of both decks | reactor, control desk, transformer, coolant tanks |
| Hand-loaded freight, suits | beside the grid | shallow store rooms with pallet racks on deck 1, suits by the airlock; racks, tools and lockers on the walls of deck 2, where there is only a walkway |

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 8.5 x 11.46 x 2.34 cells (across x along x height); lowest z -0.45, highest z 1.89.
- Triangles: 1178.
- Materials by surface area: `paint_base_dark` 34%, `metal_dark` 24%, `paint_base` 14%, `paint_1` 10%, `paint_1_dark` 9%, `metal_mid` 7%, `metal_black` 1%.
- Anchors: engine x2, laser x4.
### Top view (front = top row, one character = 0.94 x 0.95 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.45 up in steps of 0.26.
```
..56866..
.4708074.
877888778
988.8.889
778.8.877
778888877
77.....77
8.88888.8
984...489
.1888881.
7778.8777
....7....
```
Paint map of what is seen from above:
```
...dad...
..a.a.a..
bcababacb
bccb.bccb
.d.....d.
bccb.bjcb
bcababacb
d.cb.bc.d
bccb.bccb
..ababa..
bcdabadcb
....d....
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `paint_1_dark`, `d` = `metal_mid`, `j` = `hazard`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -4.70, 1.03)
- `engine_1` at (0.00, -4.70, 0.34)
- `laser_0` at (-3.55, 2.30, 1.67)
- `laser_1` at (3.55, 2.30, 1.67)
- `laser_2` at (-3.55, -2.25, 1.67)
- `laser_3` at (3.55, -2.25, 1.67)

### Lit faces (the only glow)
- `laser_glow`: 8 faces, e.g. (-3.6,3.5) (-3.5,3.5) (3.5,3.5) (3.6,3.5) (-3.6,-1.0) (-3.5,-1.0) (3.5,-1.0) (3.6,-1.0)
- `lamp_y`: 4 faces, e.g. (-2.6,1.9) (2.6,1.9) (-2.6,-2.5) (2.6,-2.5)
- `lamp_r`: 3 faces, e.g. (-4.0,3.4) (2.1,0.4) (-4.0,-4.0)
- `lamp_g`: 2 faces, e.g. (4.0,3.4) (4.0,-4.0)
- `engine_glow`: 2 faces, e.g. (0.0,-5.6) (0.0,-5.6)
- `lamp_b`: 1 faces, e.g. (0.0,4.9)
<!-- measured:end -->
