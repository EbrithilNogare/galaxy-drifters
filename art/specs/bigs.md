---
id: bigs
name: Big Speed
family: ships
code: art/fleet2.py
source: art/plans.json (the plan, via art/plan.js)
---
## Job
The delta: a big fast ship that wants to dive in, shoot and leave.

## Look in one line
A long dagger body with a swept wing on each side, a gun nacelle on the wing and a fin on its edge; two more guns on the nose spine.

## Size
11.5 cells (84 m) across over the fins, 12.75 long; two decks; grid 3 x 7, 6 engine slots (3 per deck), 6 laser slots. About 1,800 triangles for hull, guns and thrusters.

## Layout
1. **Lower hull** is the plan (nose y 7.56, 2.19 half wide from y 3.5 to -4.125, stern -5.19 at 1.94). Stations y -> (keel, chine, roof z): 6.75 -> (0, .22, 1.05); 4.875 -> (-.2, .12, 1.25); 3.7 to -4.125 -> (-.4, 0, 1.6); stern -> (-.25, .05, 1.78).
2. **Upper hull**: the plan less 0.5, at least grid + .42 (half 1.92).
3. **Roof**: a sensor head at y 6.0, dark glass bridge panes (`window_glass`) on the nose slopes, dark glass portholes along the body, a low spine from y 3.3 to -1.85, two armour plates each side of it (y 3.2 to .8, .4 to -1.8), four dark joints across (y 4.3, 3.45, .6, -2.05), a colour 2 plate behind the nose gun.
4. **Stern**: radiator block (y -3.7), engine frame, three sockets (x -1, 0, 1).
5. **Wings**: the plan's delta (one deck, roof z .8, base paint on top), its part inside the body not built. At the root of each lies an intake for the engines (a dark mouth at y 2.25, .5 wide, sinking into the wing at y .75); three flat panels (colour 1) and a steering flap at the rear edge. **Nacelles**: the plan's second pod on each wing, lying on the wing (from its roof up to 1.42), no windows; **fins**: blades on the wing's outer edge (tip .55, root .95).
6. **Guns**: six: (+-3.6, -.7) and (+-3.6, -3.4) on the nacelles (barbettes .25), (0, 4.9) and (0, -3.3) on the body roof (barbettes .4).
7. **Detail layer**: behind the plates, on the nacelles, in the nose, one antenna, no cable runs (no struts). Attitude jets on the nose and the nacelles belong to the hull.
8. **Inside**: Crew and rooms.

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: dark glass windows (`window_glass`: glossy, never lit, never blue; user, 2026-12-13): bridge panes on the nose slopes, portholes along the crew decks, none on pods, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

## Crew and rooms (inside; `06-art-style.md` -> Plan it like a real place; built with `art/rooms.py`)
**Story.** A strike ship that is gone for days and in danger for minutes. A crew of 11: captain, two pilots, navigator, four gunners, two engineers, a medic. Beside the grid there is only a corridor, so people live in the right wing, the ship's own machines fill the left one, and the fight is run from deck 2.

The grid (3 x 7 cells on each deck) and the engine tiles never move. On deck 1 one passage (y -0.6) leads into each wing, where a corridor runs from the front to the rear with rooms on both sides and the ladder to the nacelle above.
| Need | Where | What is in it |
|---|---|---|
| Bridge, 5 seats | deck 2, nose | the pilots' helm, the captain (yellow) on a step behind it, a holo table, a station at each wall, sensor cabinets along the nose |
| Mess and galley, pantry | right wing, inside front | galley, serving counter, four tables; the pantry in the wing's tip opens from it |
| Lounge, gym | right wing, outside front | screens, sofas, a rug; three treadmills and a weight bench |
| Captain's cabin | right wing, inside | bed, desk, lockers, sofa |
| Crew cabin, 10 beds | right wing, outside | two rows of double bunks, lockers, a table |
| Sick bay, garden | right wing, inside | two beds under scanners; troughs of greens under lamps |
| Briefing room, bathroom | right wing, outside rear | holo table and benches; showers, toilets, washstands |
| Hold with a loader, store | left wing, inside front, the tip | crates in rows, pallet racks |
| Workshop, power, fuel, air | left wing, outside | machine tool, bench, repair drone; the reactor and its cells; fuel tanks; filters and pumps |
| Servers, store, fuel | left wing, inside | rows of servers, pallet racks, tanks |
| Gunnery, two magazines, power banks | each nacelle, deck 2 | three seats; charges round the lift under every gun |
| Suits, airlock, lockers, tools, racks | along the grid | on the walls, nothing stands in the way |
| Lab, sensor bay, engine rooms | deck 1 nose; the stern of both decks | the shared lab part, scaled 0.75; the sensor bay is shut |

**Light.** Warm where the crew lives, cool where it works, teal and warm at the engines, red in the airlock. Boards on the floor where people live, plates where they work, grating round machines, yellow bay lines where things are stored.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 11.38 x 13.71 x 2.62 cells (across x along x height); lowest z -0.4, highest z 2.22.
- Triangles: 1756.
- Materials by surface area: `paint_base_dark` 29%, `metal_dark` 21%, `paint_base` 18%, `paint_1_dark` 14%, `paint_1` 6%, `metal_mid` 5%, `paint_2_dark` 3%, `paint_2` 2%.
- Anchors: engine x6, laser x6.
### Top view (front = top row, one character = 1.14 x 1.14 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.29.
```
....44....
....77....
...4774...
3..7777..3
2.567765.2
4457777544
4767777674
477.77.774
.7.7887.7.
4776996774
4667777664
...6776...
```
Paint map of what is seen from above:
```
.....a....
....aa....
....aak...
...ahaa...
..bbccbb..
n.abfaba.o
.cbacaabc.
ba.bccb.ab
ccbbfabbcc
dd.aeaa.dd
.caa.aaac.
....ddd...
```
Key: `a` = `paint_base`, `b` = `paint_1_dark`, `c` = `paint_1`, `d` = `metal_mid`, `e` = `metal_dark`, `f` = `paint_base_dark`, `h` = `paint_2`, `k` = `hazard`, `n` = `lamp_r`, `o` = `lamp_g`.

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
- `laser_glow`: 12 faces, e.g. (-0.1,6.1) (0.1,6.1) (-3.7,0.5) (-3.5,0.5) (3.5,0.5) (3.7,0.5) (-0.1,-2.1) (0.1,-2.1) (-3.7,-2.2) (-3.5,-2.2) ...
- `engine_glow`: 6 faces, e.g. (-1.0,-6.1) (-1.0,-6.1) (0.0,-6.1) (0.0,-6.1) (1.0,-6.1) (1.0,-6.1)
- `lamp_r`: 2 faces, e.g. (1.4,4.2) (-5.0,1.2)
- `lamp_b`: 1 faces, e.g. (0.0,6.0)
- `lamp_g`: 1 faces, e.g. (5.0,1.2)
<!-- measured:end -->
