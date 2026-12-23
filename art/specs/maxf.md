---
id: maxf
name: Max Fighter
family: ships
code: art/fleet.py
source: art/plans.json
---
## Job
The Max Fighter you fly: Max Fighter class.

## Look
A gun platform: a long armoured body holding the grid, four gun pods on struts with four guns each (16 laser slots), 4 engine slots. The lab fills the nose of deck 1; the bridge on deck 2 looks out through the dark glass panes on the nose slopes. Body stations: y -> (keel z, chine z, upper hull half width, roof z). The upper hull pinches in at the waist between the pods and rises at the stern into the engine house. Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, dark glass windows (`window_glass`: glossy, never lit, never blue; user, 2026-12-13): bridge panes on the nose slopes, portholes along the body, none on the gun pods, cyan engines. Inner grid 4 x 7 for modules, 2 floor(s), 4 engine slot(s) below it, 16 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`). Roof machinery is half of what it was (user, 2026-12-11): the detail layer holds half the machinery fields' density, one cable run on each strut and one antenna. A flat armour panel (colour 1) lies between the four guns of every pod, a lifeboat hatch in each ledge (y -3.4).

## Lab anchors
Floor 1 carries the `lab` anchor (its scale is the lab's scale here) and, next to it, the nine plate anchors of the lab model (`plate_collector_hydrogen|helium|neon|xenon`, `plate_crafter`, `plate_desk`, `plate_store`, `plate_rack`, `plate_specimen`, each named `<name>_0_maxf_floor_0` in the glb) at the top centre of each machine, and `light_lab` x2. The lab's south wall is a 1.2 m half wall so the tilted Lab screen sees in (`art/specs/lab.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

## Crew and rooms (inside; `06-art-style.md` -> Plan it like a real place; built with `art/rooms.py`)
**Story.** A gun platform that lives for the minutes it fights. A crew of 14: captain, two pilots, navigator, six gunners, three engineers, medic. The right pods are for people, the left pods for the ship, and all four are magazines upstairs.

The grid (4 x 7 cells on each deck) and the engine tiles never move. On deck 1 rooms stand between the walkway round the grid and the hull; four passages (y 3.19 and -3.06) lead through the struts into the pods, where a corridor with rooms on both sides runs to the ladder at the front. Two stairs join the decks beside the grid.
| Need | Where | What is in it |
|---|---|---|
| Bridge, 7 seats | deck 2, nose | the pilots' helm, the captain (yellow) on a step behind it, a holo table, two stations at each wall, sensor cabinets along the nose |
| Fire control | deck 1, before the lab | the holo table with the commander's yellow seat, two consoles either side |
| Mess, captain's cabin | right front pod, inside | galley, serving counter, four tables; bed, desk, lockers |
| Lounge, two crew cabins, 16 beds | right front pod, outside | screens, sofas, a rug; two rows of double bunks, lockers, a table |
| Briefing room, garden | right rear pod, inside | holo table and benches; troughs of greens |
| Gym, bathroom, sick bay | right rear pod, outside | treadmills and weights; showers, toilets, washstands; three beds under scanners |
| Workshop, power, power banks, hold, servers | left front pod | machine tool, bench, repair drone; the reactor and its cells; crates; server rows |
| Fuel, air, store | left rear pod | eight tanks; filters and pumps; pallet racks |
| Magazines, gunnery, power banks | all pods, deck 2 | a lift under every gun with charges round it; two seats in a gunnery |
| Suits, two airlocks, stores, servers, stairs | deck 1, both sides of the grid | behind walls with doors to the walkway |
| Lab; engine halls | deck 1 nose; the stern of both decks | the shared lab part at full size; reactor, control desk, transformer, coolant tanks |

**Light.** Warm where the crew lives, cool where it works, teal and warm at the engines, red in the airlock. Boards on the floor where people live, plates where they work, grating round machines, yellow bay lines where things are stored.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 13.75 x 13.62 x 2.72 cells (across x along x height); lowest z -0.52, highest z 2.2.
- Triangles: 2446.
- Materials by surface area: `paint_base_dark` 28%, `metal_dark` 23%, `paint_base` 12%, `paint_1` 11%, `paint_1_dark` 9%, `metal_mid` 9%, `paint_2_dark` 4%, `paint_2` 2%.
- Anchors: engine x4, laser x16.
### Top view (front = top row, one character = 1.15 x 1.14 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.52 up in steps of 0.30.
```
442.3663.244
777.6006.777
777669966777
777778877777
777778877777
...678876...
777678876777
777778877777
777888888777
77788..88777
777386683777
4....66....4
```
Paint map of what is seen from above:
```
.....aa.....
cbc.daad.cbc
g.gcajaacg.g
cbdab.abadbc
cbcab.abacbc
...dbeabd...
....bhhb....
cbcab.abacbc
cbcdbeabdcbc
ddda.ba.ad.d
cbcda.aadcbc
.....dd.....
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `paint_1_dark`, `d` = `metal_mid`, `e` = `paint_base_dark`, `g` = `metal_dark`, `h` = `paint_2`, `j` = `metal_light`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.50, -5.20, 1.03)
- `engine_1` at (-0.50, -5.20, 0.34)
- `engine_2` at (0.50, -5.20, 1.03)
- `engine_3` at (0.50, -5.20, 0.34)
- `laser_0` at (-6.20, 4.75, 1.67)
- `laser_10` at (4.50, -1.85, 1.67)
- `laser_11` at (6.20, -1.85, 1.67)
- `laser_12` at (-6.20, -3.95, 1.67)
- `laser_13` at (-4.50, -3.95, 1.67)
- `laser_14` at (4.50, -3.95, 1.67)
- `laser_15` at (6.20, -3.95, 1.67)
- `laser_1` at (-4.50, 4.75, 1.67)
- `laser_2` at (4.50, 4.75, 1.67)
- `laser_3` at (6.20, 4.75, 1.67)
- `laser_4` at (-6.20, 2.65, 1.67)
- `laser_5` at (-4.50, 2.65, 1.67)
- `laser_6` at (4.50, 2.65, 1.67)
- `laser_7` at (6.20, 2.65, 1.67)
- `laser_8` at (-6.20, -1.85, 1.67)
- `laser_9` at (-4.50, -1.85, 1.67)

### Lit faces (the only glow)
- `laser_glow`: 32 faces, e.g. (-6.3,5.9) (-6.1,5.9) (-4.6,5.9) (-4.4,5.9) (4.4,5.9) (4.6,5.9) (6.1,5.9) (6.3,5.9) (-6.3,3.9) (-6.1,3.9) ...
- `lamp_r`: 4 faces, e.g. (-6.6,5.5) (-2.7,0.5) (2.7,0.5) (-6.6,-4.6)
- `lamp_y`: 4 faces, e.g. (-3.7,3.2) (3.7,3.2) (-3.7,-3.1) (3.7,-3.1)
- `engine_glow`: 4 faces, e.g. (-0.5,-6.1) (-0.5,-6.1) (0.5,-6.1) (0.5,-6.1)
- `lamp_g`: 2 faces, e.g. (6.6,5.5) (6.6,-4.6)
- `lamp_b`: 1 faces, e.g. (0.0,4.2)
<!-- measured:end -->
