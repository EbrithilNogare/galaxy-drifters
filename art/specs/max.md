---
id: max
name: Max
family: ships
code: art/fleet2.py
source: art/plans.json (the plan, via art/plan.js)
---
## Job
The line ship: the all-rounder of the Max class, a lot of guns on two long pods.

## Look in one line
A long body with a spine, two big gun pods on struts (four guns in a column on each), two more guns on the nose shoulders.

## Size
13 cells (95 m) across over the pods, 13 long; two decks; grid 5 x 8, 4 engine slots (2 per deck), 10 laser slots. About 2,300 triangles for hull, guns and thrusters.

## Layout
1. **Lower hull** is the plan (nose y 7.31, widest 3.75 from y 4.5 to -4.625, stern -5.69 at 2.75). Stations y -> (keel, chine, roof z): 6.75 -> (0, .22, 1.2); 5.5 -> (-.2, .1, 1.45); 4.6 to -4.625 -> (-.42, 0, 1.65); stern -> (-.25, .05, 1.85).
2. **Upper hull**: the plan less 0.7, at least grid + .42; a ledge 0.7 wide at z .74.
3. **Roof**: a spine ridge y 2.95 to -2.9 (half .35, .13 high), ahead of it the command tower in colour 2 (y 2.98 to 3.95, half .52, .3 high, dark glass on its front), three dark joints across (y 4.35, 1.3, -1.3), a sensor head at y 6.3, three armour plates each side, dark glass bridge panes (`window_glass`) in the nose and portholes along the slopes, the airlock's outer door (hazard frame, red lamp) on the right ledge's rim at y .3; five lifeboat hatches in each ledge (yellow ring, pale cap; y 3.3, 1.1, -.6, -1.4, -3.3).
4. **Stern**: radiator block (y -3.5, half 1.2), engine frame, two sockets (x +-.5).
5. **Pods**: the plan's pod on each side, roof z 1.42, two struts each (z .55); flat armour panels between the guns, attitude jets at both ends.
6. **Guns**: ten: four on each pod at x +-5.375, y 3.2, 1.2, -.8, -2.8 (barbettes .25), two on the nose shoulders at (+-1.15, 5.3) (barbettes .4).
7. **Detail layer**: machinery behind the plates, on the pod roofs and the nose shoulders, one antenna, a dish, one cable run on each strut.
8. **Inside**: Crew and rooms.

## Colour and light
Human ship in the dark base paint (`paint_base`, about 45% of the top view), colour 1 on plates and pods (about 40%), colour 2 on fins and stripes (under 8%), gunmetal for frames, struts and sockets. Light only where it has a job: dark glass windows (`window_glass`: glossy, never lit, never blue; user, 2026-12-13): bridge panes on the nose slopes, portholes along the crew decks, none on pods, lamp strips on the struts, navigation lights (green right, red left) on the pods, thruster fire (the game).

## Anchors
`laser_<n>` on every barbette, front to back, left to right; `engine_<n>` on the stern, one behind every engine slot tile, per deck; `lab` on deck 1; `light_<kind>` on every deck.

## Never
Textures, round caps, smooth shading, a glowing hull, guns that cannot turn 360 degrees, roof machinery denser than the Max Fighter's per area.

## Crew and rooms (inside; `06-art-style.md` -> Plan it like a real place; built with `art/rooms.py`)
**Story.** A line ship: it goes where the trouble is and stays there. A crew of 16: captain, first officer, two pilots, navigator, five gunners, three engineers, medic, cook, quartermaster. They live in the right arm, the left arm feeds the ship.

The grid (5 x 8 cells on each deck) and the engine tiles never move. On deck 1 rooms stand between the walkway round the grid and the hull; four passages (y 1.94 and -2.31) lead between them and through the struts into the arms, where a corridor with rooms on both sides runs to the ladder at the front.
| Need | Where | What is in it |
|---|---|---|
| Bridge, 5 seats | deck 2, nose | the pilots' helm, the captain (yellow) on a step behind it, a station at each wall, sensor cabinets, big screens ahead |
| Briefing room, office | deck 2, behind the bridge | holo table and benches; ten desks in two rows |
| Three crew cabins, 18 beds; bathroom | right arm, deck 1 | double bunks, lockers, a table; showers, toilets, washstands |
| Captain's cabin | right arm, deck 1 | bed, desk, lockers, sofa |
| Mess, lounge | right arm, deck 1, inner side | galley, serving counter, tables; screens, sofas, table tennis |
| Gym, garden, sick bay | right arm, deck 1 | treadmills and weights; greens under lamps; two beds under scanners |
| Four magazines, two gunneries, power banks | each arm, deck 2, under the guns | a lift under every gun with charges round it; three seats in a gunnery |
| Nose gunnery | deck 1, either side of the lab | under the two guns on the nose |
| Power, fuel, air, workshop, power banks, holds | left arm, deck 1 | the reactor and its cells; six tanks; filters and pumps; bench and repair drone |
| Suits, servers, stores, holds | deck 1, both sides of the grid | suits by the airlock; server rows; pallet racks; crates |
| Lab; engine halls | deck 1 nose; the stern of both decks | the shared lab part at full size; reactor, control desk, transformer, coolant tanks |

**Light.** Warm where the crew lives, cool where it works, teal and warm at the engines, red in the airlock. Boards on the floor where people live, plates where they work, grating round machines, yellow bay lines where things are stored.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 13 x 13.96 x 2.53 cells (across x along x height); lowest z -0.42, highest z 2.11.
- Triangles: 2132.
- Materials by surface area: `paint_base_dark` 29%, `metal_dark` 24%, `paint_base` 15%, `paint_1` 12%, `paint_1_dark` 9%, `metal_mid` 8%, `metal_black` 1%.
- Anchors: engine x4, laser x10.
### Top view (front = top row, one character = 1.18 x 1.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.42 up in steps of 0.28.
```
...48784...
..3796973..
88670807688
88477877488
8846.7.6488
88477.77488
8846...6488
88477.77488
88477777488
66677.77666
..677.776..
...87678...
```
Paint map of what is seen from above:
```
....aaa....
...caaac...
bdca.a.acdb
e.hjbibjh.e
bbcdb.bdcbb
e.hjbgbjh.e
bdcababacdb
bbhjbgbjhbb
cccdbfbdccc
bdh..g..hdb
..ca.a.ac..
.....cc....
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `metal_mid`, `d` = `paint_1_dark`, `e` = `metal_dark`, `f` = `paint_base_dark`, `g` = `metal_black`, `h` = `metal_light`, `i` = `paint_2`, `j` = `window_glass`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.50, -5.70, 1.03)
- `engine_1` at (-0.50, -5.70, 0.34)
- `engine_2` at (0.50, -5.70, 1.03)
- `engine_3` at (0.50, -5.70, 0.34)
- `laser_0` at (-1.15, 5.30, 1.89)
- `laser_1` at (1.15, 5.30, 1.89)
- `laser_2` at (-5.38, 3.20, 1.67)
- `laser_3` at (5.38, 3.20, 1.67)
- `laser_4` at (-5.38, 1.20, 1.67)
- `laser_5` at (5.38, 1.20, 1.67)
- `laser_6` at (-5.38, -0.80, 1.67)
- `laser_7` at (5.38, -0.80, 1.67)
- `laser_8` at (-5.38, -2.80, 1.67)
- `laser_9` at (5.38, -2.80, 1.67)

### Lit faces (the only glow)
- `laser_glow`: 20 faces, e.g. (-1.2,6.5) (-1.1,6.5) (1.1,6.5) (1.2,6.5) (-5.5,4.4) (-5.3,4.4) (5.3,4.4) (5.5,4.4) (-5.5,2.4) (-5.3,2.4) ...
- `lamp_y`: 4 faces, e.g. (-3.9,1.9) (3.9,1.9) (-3.9,-2.3) (3.9,-2.3)
- `engine_glow`: 4 faces, e.g. (-0.5,-6.6) (-0.5,-6.6) (0.5,-6.6) (0.5,-6.6)
- `lamp_r`: 3 faces, e.g. (-6.2,4.0) (3.5,0.3) (-6.2,-3.5)
- `lamp_g`: 2 faces, e.g. (6.2,4.0) (6.2,-3.5)
- `lamp_b`: 1 faces, e.g. (0.0,6.3)
<!-- measured:end -->
