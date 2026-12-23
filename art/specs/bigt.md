---
id: bigt
name: Big Transporter
family: ships
code: art/fleet2.py
source: art/plans.json (the plan, via art/plan.js)
---
## Job
The freighter: the biggest hold of the lower classes, with enough guns to look unfriendly.

## Look in one line
A wide slab hold under three rows of paired cargo hatches, a cab in front, two sponsons either side that carry the guns.

## Size
9.5 cells (69 m) across over the sponsons, 12.6 long; two decks; grid 4 x 8, 4 engine slots (2 per deck), 6 laser slots. About 1,800 triangles for hull, guns and thrusters.

## Layout
1. **Lower hull** is the plan (nose y 6.94, widest 3.5 from y 4.6 to -4.75, stern -5.69 at 2.63). Stations y -> (keel, chine, roof z): 6.25 -> (0, .2, 1.3); 4.7 -> (-.3, .05, 1.6); 4.2 to -4.75 -> (-.42, 0, 1.62); stern -> (-.25, .05, 1.78).
2. **Upper hull**: the plan less 0.7 (ledge 0.7 wide along both flanks).
3. **Roof**: eight hatch plates (colour 1) in two columns, four rows (y 3.8 to 2.05, 1.55 to -.35, -.55 to -2.45, -2.65 to -3.65), each of the front six with a joint between its two leaves, hinges on its outer edge and a yellow corner mark; a dark seam down the middle; the ship's own crane: a rail along each edge of the roof and a gantry in colour 2 over the seam at y 1.8, its trolley at x .9, a sensor head at y 5.6, dark glass bridge panes (`window_glass`) on the cab slopes, the airlock's outer door (hazard frame, red lamp) on the right ledge's rim at y 0.
4. **Stern**: radiator block (y -3.9), engine frame, two sockets (x +-.5).
5. **Sponsons**: the plan's two pods per side, roof z 1.0, only the part outside the body (x from 3.3); flat panels (colour 1) between the guns, attitude jets at the ends.
6. **Guns**: six, three each side on the sponsons at x +-4.1, y 3.0, 1.1 and -2.4, barbettes .3 high.
7. **Detail layer**: machinery on the sponson roofs, behind the last hatch, near the cab, one antenna.
8. **Inside**: Crew and rooms.

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: dark glass windows (`window_glass`: glossy, never lit, never blue; user, 2026-12-13): bridge panes on the nose slopes, portholes along the crew decks, none on pods, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

## Crew and rooms (inside; `06-art-style.md` -> Plan it like a real place; built with `art/rooms.py`)
**Story.** A freighter on a regular run. A crew of 11 looks after the freight and is home on the right side of the ship: captain, two pilots, loadmaster, three gunners, two engineers, two deckhands.

The grid (4 x 8 cells on each deck) and the engine tiles never move; it is the hold. On deck 1 rooms stand between the walkway round the grid and the hull, and four passages (y 2.2 and -2.4) lead between them into the sponsons, where a corridor runs along the inner side.
| Need | Where | What is in it |
|---|---|---|
| Bridge, 5 seats | deck 2, nose | the pilots' helm, the captain (yellow) on a step behind it, a station at each wall, big screens ahead |
| Briefing room, freight office | deck 2, behind the bridge | holo table and benches; ten desks in two rows |
| Mess and galley, lounge | deck 1, right of the grid, front | galley, tables; screens, sofas, a rug |
| Two crew cabins, 12 beds; bathroom | right front sponson | double bunks along the hull, lockers, a table; showers, toilets, washstands |
| Captain's cabin, office, gym, garden | right rear sponson | bed, desk, sofa; a loadmaster's desk; treadmills; troughs of greens |
| Sick bay, suits | deck 1, right of the grid, by the airlock | two beds under scanners; suits, lockers, a bench |
| Holds and stores | deck 1, both sides of the grid | crates in rows, a loader, pallet racks |
| Workshop, power, air | left front sponson | bench, tools, repair drone; the reactor and its cells; filters and pumps |
| Fuel | left rear sponson | a row of tanks |
| Lab, servers, air; engine halls | deck 1 nose; the stern of both decks | the shared lab part at full size, a room either side of it; reactor, control desk, transformer, coolant tanks |

**Light.** Warm where the crew lives, cool where it works, teal and warm at the engines, red in the airlock. Boards on the floor where people live, plates where they work, grating round machines, yellow bay lines where things are stored.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 9.5 x 13.58 x 2.51 cells (across x along x height); lowest z -0.42, highest z 2.09.
- Triangles: 1812.
- Materials by surface area: `paint_base_dark` 28%, `metal_dark` 26%, `paint_base` 17%, `paint_1` 11%, `paint_1_dark` 9%, `metal_mid` 7%, `metal_black` 1%.
- Anchors: engine x4, laser x6.
### Top view (front = top row, one character = 1.19 x 1.13 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.42 up in steps of 0.28.
```
.467664.
.777777.
67777776
6.7777.6
68879886
65777756
55777755
6.7777.6
6.7777.6
57777775
57777775
.476674.
```
Paint map of what is seen from above:
```
..a.aa..
.cahaac.
bcdbadcb
f.dbbd.f
bdibgidb
bdhbbhdb
bccbaccb
b.dbbd.b
bddbbddb
bddbeddb
.cabaac.
...cc...
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `metal_mid`, `d` = `paint_1_dark`, `e` = `metal_black`, `f` = `metal_dark`, `g` = `paint_2`, `h` = `metal_light`, `i` = `hazard`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.50, -5.70, 1.03)
- `engine_1` at (-0.50, -5.70, 0.34)
- `engine_2` at (0.50, -5.70, 1.03)
- `engine_3` at (0.50, -5.70, 0.34)
- `laser_0` at (-4.10, 3.00, 1.30)
- `laser_1` at (4.10, 3.00, 1.30)
- `laser_2` at (-4.10, 1.10, 1.30)
- `laser_3` at (4.10, 1.10, 1.30)
- `laser_4` at (-4.10, -2.40, 1.30)
- `laser_5` at (4.10, -2.40, 1.30)

### Lit faces (the only glow)
- `laser_glow`: 12 faces, e.g. (-4.2,4.2) (-4.0,4.2) (4.0,4.2) (4.2,4.2) (-4.2,2.3) (-4.0,2.3) (4.0,2.3) (4.2,2.3) (-4.2,-1.2) (-4.0,-1.2) ...
- `engine_glow`: 4 faces, e.g. (-0.5,-6.6) (-0.5,-6.6) (0.5,-6.6) (0.5,-6.6)
- `lamp_r`: 3 faces, e.g. (-4.4,3.5) (3.2,0.0) (-4.4,-4.0)
- `lamp_g`: 2 faces, e.g. (4.4,3.5) (4.4,-4.0)
- `lamp_b`: 1 faces, e.g. (0.0,5.6)
<!-- measured:end -->
