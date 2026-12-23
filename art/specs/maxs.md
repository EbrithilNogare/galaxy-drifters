---
id: maxs
name: Max Speed
family: ships
code: art/fleet2.py
source: art/plans.json (the plan, via art/plan.js)
---
## Job
The dart: the fastest of the Max class, eight engines and a gun wall in each wing.

## Look in one line
A needle body with a swept pod and fin on each side, four guns on each pod, the widest stern of the fleet.

## Size
11.5 cells (83 m) across over the fins, 12.4 long; two decks; grid 4 x 6, 8 engine slots (4 per deck), 8 laser slots. About 2,100 triangles for hull, guns and thrusters.

## Layout
1. **Lower hull** is the plan (nose y 7.69, 2.75 half wide from y 2.875 to -3.625, stern -4.69 at 2.5). Stations y -> (keel, chine, roof z): 6.62 -> (.02, .2, 1.1); 4.5 -> (-.25, .1, 1.4); 3.3 to -3.6 -> (-.42, 0, 1.6); stern -> (-.25, .05, 1.8).
2. **Upper hull**: the plan less 0.4, at least grid + .42.
3. **Roof**: a spine ridge y 3.2 to -2.9, a sensor head at y 5.2, two wide intakes ahead (dark mouth at y 3.05, 1.05 wide, .2 high), one armour plate each side behind them (y 1.25 to -.35), rows of seven radiator fins (y -.5 to -2.75), a colour 2 plate on the nose (y 4.3 to 3.6), dark joints across, dark glass bridge panes (`window_glass`) in the nose, portholes along the body.
4. **Stern**: radiator block (y -3.1, half 1.6), engine frame, four sockets (x -1.5 to 1.5).
5. **Pods**: the plan's swept pods, one deck (roof z .95), two struts each (z .45), flat panels between the guns; **fins**: blades on the outer flank (tip .6, root .95).
6. **Guns**: eight, four on each pod: (+-4.8, 4.2), (+-4.4, 2.0), (+-4.4, -.2), (+-4.4, -2.4), barbettes .25 high.
7. **Detail layer**: behind the plates, on the pod roofs, in the nose, one antenna, one cable run on each strut.
8. **Inside**: Crew and rooms.

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: dark glass windows (`window_glass`: glossy, never lit, never blue; user, 2026-12-13): bridge panes on the nose slopes, portholes along the crew decks, none on pods, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

## Crew and rooms (inside; `06-art-style.md` -> Plan it like a real place; built with `art/rooms.py`)
**Story.** The fastest big ship there is; everything beside the engines had to be small. A crew of 11: captain, two pilots, navigator, four gunners, three engineers. Beside the grid there is only a corridor, so they live in the right pod and keep the ship's machines in the left one.

The grid (4 x 6 cells on each deck) and the engine tiles never move. Two passages (y 1.44 and -2.0) lead through the struts into each pod, where a corridor with rooms on both sides runs to the gunnery in the pod's nose.
| Need | Where | What is in it |
|---|---|---|
| Bridge, 7 seats | deck 2, nose | the pilots' helm, the captain (yellow) on a step behind it, a holo table, two stations at each wall, sensor cabinets along the nose |
| Gunnery | the nose of each pod | a seat at a console, screens |
| Lounge, mess | right pod, outside front | screens, sofa, a rug; galley and tables |
| Two crew cabins, 12 beds | right pod, outside | double bunks along the hull, lockers, a table |
| Captain's cabin, sick bay, bathroom, office | right pod, inside | bed, desk, lockers; beds under scanners; shower, toilet, washstands; desks |
| Gym, garden | right pod, outside rear | treadmills; troughs of greens |
| Hold, workshop, power, fuel | left pod, outside | crates; bench and repair drone; cells; seven tanks |
| Servers, store, power banks, air | left pod, inside | racks, tanks, filters and pumps |
| Suits, airlock, lockers, tools, racks | along the grid | on the walls, nothing stands in the way |
| Lab, sensor bay, engine rooms | deck 1 nose; the stern of both decks | the shared lab part, scaled 0.97; the sensor bay is shut |

**Light.** Warm where the crew lives, cool where it works, teal and warm at the engines, red in the airlock. Boards on the floor where people live, plates where they work, grating round machines, yellow bay lines where things are stored.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 11.38 x 13.33 x 2.22 cells (across x along x height); lowest z -0.42, highest z 1.8.
- Triangles: 2050.
- Materials by surface area: `paint_base_dark` 26%, `metal_dark` 20%, `paint_1_dark` 13%, `paint_base` 12%, `metal_mid` 9%, `paint_1` 9%, `paint_2_dark` 4%, `metal_black` 3%.
- Anchors: engine x8, laser x8.
### Top view (front = top row, one character = 1.14 x 1.11 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.42 up in steps of 0.25.
```
....66....
5...66...5
7..6886..7
7668888667
6779999776
7778888777
6777..7776
7778888777
6778888776
7768888677
5578888755
..497794..
```
Paint map of what is seen from above:
```
.....a....
....aa....
b...ii...b
bd.ajaa.db
bb.acaa.bb
.fcbbbbcf.
.bdagaadb.
db.c.eckbd
.bce..ecb.
.bccgaccb.
dbcabaacbd
...cccc...
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `metal_mid`, `d` = `paint_1_dark`, `e` = `metal_black`, `f` = `metal_dark`, `g` = `paint_base_dark`, `i` = `metal_light`, `j` = `paint_2`, `k` = `hazard`.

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
- `lamp_y`: 4 faces, e.g. (-3.2,1.4) (3.2,1.4) (-3.2,-2.0) (3.2,-2.0)
- `lamp_r`: 2 faces, e.g. (-5.0,3.0) (2.5,-0.1)
- `lamp_b`: 1 faces, e.g. (0.0,5.2)
- `lamp_g`: 1 faces, e.g. (5.0,3.0)
<!-- measured:end -->
