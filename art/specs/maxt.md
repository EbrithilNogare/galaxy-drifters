---
id: maxt
name: Max Transporter
family: ships
code: art/fleet2.py
source: art/plans.json (the plan, via art/plan.js)
---
## Job
The liner of the freight lanes: the biggest hold in the game, three decks of it.

## Look in one line
A great slab hold three decks high under rows of cargo hatches, a long cab in front, two cargo pods either side on four struts, four guns each side.

## Size
13.75 cells (100 m) across over the pods, 14.4 long; three decks; grid 5 x 9, 6 engine slots (2 per deck), 8 laser slots. About 2,500 triangles for hull, guns and thrusters.

## Layout
1. **Lower hull**: one outline for the plan's nose and hull (nose y 8.19 at 1.875, widening to 3.5 at y 6.25, 3.875 from y 5.1 to -5.375, stern -6.19 at 3.125). Stations y -> (keel, chine, roof z): 7.5 -> (0, .2, 1.5); 6.25 -> (-.3, .1, 1.95); 5.5 to -5.375 -> (-.45, 0, 2.3); stern -> (-.25, .05, 2.42).
2. **Upper hull** (decks 2 and 3, one wall from the ledge at z .74 to the roof): the plan less 0.7, at least grid + .42.
3. **Roof**: eight hatch plates (colour 1) in two columns, four rows (y 4.95 to 2.6, 1.95 to -.4, -.6 to -2.95, -3.15 to -4.45), each of the front six with a joint between its two leaves, hinges on its outer edge and a yellow corner mark; a dark seam down the middle; the ship's own crane: a rail along each edge of the roof and a gantry in colour 2 at y 2.28, its trolley at x -1.1, a sensor head at y 7.2, dark glass bridge panes (`window_glass`) on the cab slopes, the airlock's outer door (hazard frame, red lamp) on the right ledge's rim at y .25; four lifeboat hatches in each ledge (yellow ring, pale cap; y 4.6, 2.5, -.7, -2.9).
4. **Stern**: radiator block (y -4.7, half 1.2), engine frame, two sockets per deck (x +-.5; z .34, 1.03, 1.72).
5. **Cargo pods**: the plan's two pods per side, roof z 1.42, four struts each side (z .55); flat panels between the guns, attitude jets at the ends.
6. **Guns**: eight, four each side at x +-5.9, y 3.7, 1.6, -1.4, -3.9, barbettes .25 high.
7. **Detail layer**: machinery on the pod roofs, behind the last hatch, near the cab, one antenna, a dish, one cable run on each strut.
8. **Inside**: Crew and rooms.

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: dark glass windows (`window_glass`: glossy, never lit, never blue; user, 2026-12-13): bridge panes on the nose slopes, portholes along the crew decks, none on pods, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

## Crew and rooms (inside; `06-art-style.md` -> Plan it like a real place; built with `art/rooms.py`)
**Story.** A freight liner that is away for months. A crew of 14: captain, two mates, two pilots, loadmaster, three gunners, three engineers, medic, cook. The holds are theirs to watch, so mess and lounge lie right beside them.

The grid (5 x 9 cells on each of three decks) and the engine tiles never move; it is the main hold. On deck 1 rooms stand between the walkway round the grid and the hull; eight passages (y 3.5, 1.5, -1.88, -3.88) lead between them and through the struts into the pods, where a corridor with rooms on both sides runs to the ladder at the front.
| Need | Where | What is in it |
|---|---|---|
| Bridge, 5 seats | deck 3, nose | the pilots' helm, the captain (yellow) on a step behind it, a holo table, a station at each wall, big screens ahead |
| Briefing room, freight office | deck 3, behind the bridge | holo table and benches; desks in two rows |
| Captain's cabin, sick bay, garden | deck 2, nose, right | bed, desk, sofa; beds under scanners; twelve troughs of greens |
| Office, servers, air | deck 2, nose, left | desks; server rows; filters and pumps |
| Mess and galley, lounge | deck 1, either side of the lab | a long galley, serving counter, tables; screens, sofas, a rug |
| Three crew cabins, 18 beds; two bathrooms; gym | right pods, deck 1 | double bunks, lockers, a table; showers, toilets, washstands; treadmills |
| Workshop, power, servers | left front pod, deck 1 | bench and repair drone; cells and pump |
| Fuel, air, power banks | left rear pod, deck 1 | a row of tanks; filters and pumps |
| Holds, stores, suits | deck 1, both sides of the grid | crates in rows, loaders, pallet racks; suits by the airlock |
| Magazines, gunnery, holds | all pods, deck 2 | a lift under every gun with charges round it; three seats in a gunnery |
| Lab; engine halls | deck 1 nose; the stern of every deck | the shared lab part at full size; reactor, control desk, transformer, coolant tanks |

**Light.** Warm where the crew lives, cool where it works, teal and warm at the engines, red in the airlock. Boards on the floor where people live, plates where they work, grating round machines, yellow bay lines where things are stored.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 13.75 x 15.33 x 3.22 cells (across x along x height); lowest z -0.45, highest z 2.77.
- Triangles: 2472.
- Materials by surface area: `paint_base_dark` 29%, `metal_dark` 25%, `paint_base` 14%, `paint_1` 11%, `metal_mid` 10%, `paint_1_dark` 7%, `metal_black` 1%.
- Anchors: engine x6, laser x8.
### Top view (front = top row, one character = 1.25 x 1.28 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.45 up in steps of 0.36.
```
...54645...
..3605063..
65670707656
6537.7.7356
653897.8356
6537.7.7356
6537.7.7356
6537.7.7356
6537.7.7356
6537.7.7356
55677.77655
..1877781..
```
Paint map of what is seen from above:
```
...caaac...
..dc.a.cd..
bdcababacdb
cc.db.bd.cc
bdgibhbigdb
bc.dbibd.cb
b.cababac.b
ecgdbibdgce
bdgcb.bcgdb
ec.db.bd.ce
b.ca.a.ac.b
.....cc....
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `metal_mid`, `d` = `paint_1_dark`, `e` = `metal_dark`, `g` = `metal_light`, `h` = `paint_2`, `i` = `hazard`.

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
- `laser_glow`: 16 faces, e.g. (-6.0,4.9) (-5.8,4.9) (5.8,4.9) (6.0,4.9) (-6.0,2.8) (-5.8,2.8) (5.8,2.8) (6.0,2.8) (-6.0,-0.2) (-5.8,-0.2) ...
- `lamp_y`: 8 faces, e.g. (-4.5,3.5) (4.5,3.5) (-4.5,1.5) (4.5,1.5) (-4.5,-1.9) (4.5,-1.9) (-4.5,-3.9) (4.5,-3.9)
- `engine_glow`: 6 faces, e.g. (-0.5,-7.1) (-0.5,-7.1) (-0.5,-7.1) (0.5,-7.1) (0.5,-7.1) (0.5,-7.1)
- `lamp_r`: 3 faces, e.g. (-6.5,4.2) (3.6,0.2) (-6.5,-4.8)
- `lamp_g`: 2 faces, e.g. (6.5,4.2) (6.5,-4.8)
- `lamp_b`: 1 faces, e.g. (0.0,7.2)
<!-- measured:end -->
