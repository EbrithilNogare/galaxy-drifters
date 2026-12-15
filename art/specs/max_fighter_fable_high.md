---
id: max_fighter_fable_high
name: Max Fighter Fable High
family: ships
code: art/maxf_fable.py
source: art/plans.json
---
## Job
A second model of the Max Fighter class, to compare in the Debug model viewer with the class's own (`maxf.md`). It keeps what the class fixes: the plan (100 x 99 m, `plan.js` → `VARIANTS`), 2 floors, the 4 x 7 grid, 16 laser slots, 4 engine slots. Everything else is thought through again from the recipe (`06-art-style.md` → Ship model recipe). The game does not fly it.

## Look
A destroyer built round its module bay, bought by a company that wants its guns kept working. From the nose to the stern, seen from above:
1. **Nose:** the plan's notch is the lab's gas scoop, a dark grille on the foredeck's front slope between two guide horns (`paint_2`). The foredeck (z 0.74) lies over the lab; a docking hatch in its middle.
2. **Citadel (deck 2):** it starts as a lip on the foredeck and rises behind a glass visor to the bridge block (roof z 2.25): three panes each side of the centre line on the front slope, four on each cheek (`window_glass`). Behind the visor stands the director tower, the ship's rangefinder and main sensor and its highest point (z 3.11, a blue lamp). Three panes each side of the centre line in the block's aft slope look over the bay.
3. **Module bay:** the roof over the grid is a low gable (edges z 1.68, ridge 0.3 higher). On each slope lie seven armoured bay doors (`paint_1`, dark seams between them), one over every row of the grid: a door opens and a module is craned in. A ridge beam carries their hinges; an accent line (`paint_2`) on each shoulder marks the crane rail. Portholes of the cabins run along both shoulders (4 + 6 + 4 a side).
4. **Engine house:** a block 2.3 high over the engine rooms with two radiator plates (`paint_1`) on top, intake slats on its shoulders and louvres down the fantail, which slopes to the stern plate with the four engine slots (2 x 2).
5. **Batteries:** four armoured pods on box-girder pylons, four guns each. In each pod the pair nearer the waist stands 2 m higher (roof z 1.78 against 1.5) and fires over the end pair, like a warship's superfiring turrets. An armour plate (`paint_1`) lies over each pair; an accent line on the upper terrace's edge; a charge hatch (hazard frame) between the lower pair. The outer sides slope. The plan's fins are the batteries' radiator vanes (`paint_2`): the coolant tanks stand right behind them inside.
6. **Pylons:** a flat top to walk on; the two front ones carry the crew airlock (hazard frame) next to the guns, the rear ones a yellow lamp.
7. **Lights:** red (port) and green (starboard) on the batteries' outer corners, yellow on the foredeck and the rear pylons, blue on the tower. Nothing else glows but engines and guns.
Paint: `paint_base` 58 % of the top view, `paint_1` 28 %, `paint_2` 5 %, the rest gunmetal and glass. Sides and keel plain.

## Detail (the player's ship only)
No machinery fields: every piece is placed by hand and has a job. The module crane (a yellow gantry on two rails along the bay, parked aft, a trolley on it), a ram at every seam of the bay doors, a dish and two whip aerials on the bridge roof, four gas bottles behind the scoop (one per collector of the lab) and two mooring winches on the foredeck, the coolant header between the radiator plates and two stern lights on the engine house, a gun director between the upper pair and a power trunk on every battery, a cable run along every pylon.

## Lab anchors
Floor 1 carries the `lab` anchor (scale 1: the full 16 x 9 m lab, its front wall at y 6.1) and, next to it, the nine plate anchors of the lab model (`plate_collector_hydrogen|helium|neon|xenon`, `plate_crafter`, `plate_desk`, `plate_store`, `plate_rack`, `plate_specimen`) at the top centre of each machine, and `light_lab` x2. The lab's south wall is a 1.2 m half wall so the tilted Lab screen sees in (`art/specs/lab.md`).

## Never
Textures, round caps, smooth shading, a glowing hull, machinery scattered at random, a window on a battery.

## Crew and rooms (inside; `06-art-style.md` -> Plan it like a real place)
**Story.** A company gunship that escorts convoys for months. 100 x 99 m over its batteries, the body 44 x 88 m, two decks of 5 m. Crew 16: the captain; six officers (pilot, navigator, gunnery officer, chief engineer, scientist, medic); nine ratings (a sensor operator, two fire-control plotters, four battery chiefs, two engine-room technicians). No cook: the galley is self-service. Deck 1 is where they work and spend the day, deck 2 where they command and sleep, under the portholes. Each battery has its own chief, who also goes outside to the guns through the airlock in the front pylon.

**What never moves.** The grid (4 x 7 cells, x +-2, y +-3.5, its well's rim 0.12 wider) on both decks, the two engine tiles behind it on each deck, the lab in the nose of deck 1. Rooms fill what is left: a strip 5.3 m wide each side of the grid on deck 1 (3.5 m on deck 2, under the roof's shoulder), the space in front of the grid, the engine rooms behind it, and the four batteries (20 x 28 m inside, two decks each).

**Deck 1** (work and day rooms)
| Need | Where | What is in it |
|---|---|---|
| Lab | nose, y 4.86..6.1 | the shared lab part, full size |
| Scoop plenum | the nose in front of the lab | a closed box, serviced from the foredeck |
| Gas plant | port of the lab | the scoop's compressor and pump, four tanks capped in the four gas colours, pipes along the lab's wall |
| Lobby | in front of the grid, centre | the walkway to the lab's door, the watch board (screens), a sofa, two plants |
| Main stairs, sensor bay | starboard of the lobby and the lab | the stairs up to the bridge, lockers; behind a door the sensor computers and a console |
| Galley | port strip, y 2.25..2.99 | a galley counter on the outer wall, the pass, a provisions crate |
| Mess for 16 | port strip, y 0.45..2.25 | four tables of four |
| Lounge | port strip, y -0.6..0.45 | two sofas with low tables, the film wall, a plant |
| Gym | port strip, y -1.6..-0.6 | two treadmills, a weight bench, a mat, lockers |
| Washrooms | port strip, y -2.3..-1.6 | two closed cubicles (shower and toilet) |
| Laundry | port strip, y -2.86..-2.3 | washing machines |
| Suit room | starboard strip, y 2.25..2.99 | suits on the outer wall, lockers, a bench; the airlock is next door in the pylon |
| Workshop | starboard strip, y 1.0..2.25 | a tool wall with a workbench, two repair drones on their pads |
| Parts store | starboard strip, y 0..1.0 | racks on both walls, crates |
| Life support | starboard strip, y -1.2..0 | the air plant, two water tanks, a pump, a pipe wall |
| Garden | starboard strip, y -2.1..-1.2 | two hydroponic beds |
| Provisions | starboard strip, y -2.86..-2.1 | racks, the cold store |
| Engine room | behind the grid | a reactor and a coolant tank each side of the two engine tiles, screens on the stern wall, the chief engineer's console (port), the ladder up (starboard) |
| Battery plant (x4) | deck 1 of each battery | capacitor banks on the outer wall, three coolant tanks and a pump at the vane end, two heat exchangers, a floor fan, pipe walls, the chief's booth (console, seat) by the door, the ladder up to the gun deck |

**Deck 2** (command and quarters)
| Need | Where | What is in it |
|---|---|---|
| Bridge, 5 seats | under the visor, y 4.3..5.2 | helm and navigator in front, gunnery and sensors on the cheeks (three screens each), the captain's seat (yellow) behind the plot table, status boards on the back wall |
| Captain's cabin | port, behind the bridge | a bed, a desk, lockers |
| Stairwell | starboard, behind the bridge | the stairs' hole behind a rail, lockers |
| Officers' cabins x3 (6 beds) | port strip, y 1.09..3.58 | two beds, a locker, a desk each |
| Officers' washroom | port strip, y 0.6..1.09 | a closed cubicle |
| Wardroom | port strip, y -0.5..0.6 | a table for six (briefings too), screens, a plant |
| Crew cabins x2 (8 beds) | port strip, y -2.3..-0.5 | two double bunks and lockers each |
| Crew washroom, laundry | port strip, y -3.3..-2.3 | a closed cubicle; washing machines |
| Fire control | starboard strip, y 2.5..3.58 | three consoles and seats, red light |
| Server room | starboard strip, y 1.8..2.5 | server racks |
| Sick bay | starboard strip, y 0.9..1.8 | two beds, the medic's desk |
| Ship's office | starboard strip, y 0.3..0.9 | a desk, lockers |
| Crew cabin (2 beds) | starboard strip, y -0.35..0.3 | a double bunk, lockers |
| Quiet room | starboard strip, y -1.2..-0.35 | a sofa, shelves, a plant |
| Laundry | starboard strip, y -1.8..-1.2 | washing machines |
| Damage control | starboard strip, y -2.5..-1.8 | fire suits, lockers |
| Crew washroom | starboard strip, y -3.3..-2.5 | a closed cubicle |
| Upper engine room | behind the grid | power distribution and capacitor cells each side of the two engine tiles, damage control lockers, the ladder's hole |
| Gun deck (x4) | deck 2 of each battery | a hoist under every gun, racks of charges along both walls, a loader's rail and a crate of charges at each hoist, the local control seat, the ladder's hole; red light |

Beds: 1 + 6 + 10 = 17 for 16 (one spare). Seats at work: 5 on the bridge, 3 in fire control, 1 in each battery, 1 in the engine room, 1 in the lab.

**Moving through it.** On both decks a corridor 1.2 m wide runs down each side of the grid (x 2.13..2.29) from the cross walkway in front of the grid to the engine room's door; a wall 2.8 m high separates it from the rooms, every room has a doorway in its middle. Deck 1: a passage through each pylon (the front ones with the airlock under the roof hatch) into a battery. Between decks: the main stairs in front of the grid (starboard), a ladder between the two engine rooms (starboard), a ladder in each battery.

**Light.** Warm where people rest (galley, mess, lounge, washrooms, cabins, wardroom, quiet room, garden), cool where they work, teal at the engines and the coolant tanks, red in fire control, on the gun decks and at the airlocks, the lab light in the lab.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 13.75 x 13.62 x 3.57 cells (across x along x height); lowest z -0.45, highest z 3.12.
- Triangles: 2450.
- Materials by surface area: `paint_base_dark` 33%, `paint_base` 21%, `metal_dark` 20%, `paint_1` 9%, `metal_mid` 6%, `paint_2_dark` 4%, `paint_2` 2%, `metal_black` 2%.
- Anchors: engine x4, laser x16.
### Top view (front = top row, one character = 1.15 x 1.14 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.45 up in steps of 0.40.
```
221.2442.122
555.4444.555
666569965666
666568865666
666556655666
...556655...
666556655666
666556655666
666556655666
666677776666
666577775666
2....44....2
```
Paint map of what is seen from above:
```
.....da.....
cad.caac.dac
daddaaaaddad
caaafaa.aaac
eadf.ee.fdae
...f.ee.f...
...aiaaia...
cadf.ee.fdac
eacf.ee.fcae
daaabaabaaad
daddaaaaddad
.....cc.....
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `metal_mid`, `d` = `paint_base_dark`, `e` = `metal_black`, `f` = `window_glass`, `i` = `paint_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.50, -5.20, 1.03)
- `engine_1` at (-0.50, -5.20, 0.34)
- `engine_2` at (0.50, -5.20, 1.03)
- `engine_3` at (0.50, -5.20, 0.34)
- `laser_0` at (-6.10, 4.75, 1.75)
- `laser_10` at (4.50, -1.85, 2.03)
- `laser_11` at (6.10, -1.85, 2.03)
- `laser_12` at (-6.10, -3.95, 1.75)
- `laser_13` at (-4.50, -3.95, 1.75)
- `laser_14` at (4.50, -3.95, 1.75)
- `laser_15` at (6.10, -3.95, 1.75)
- `laser_1` at (-4.50, 4.75, 1.75)
- `laser_2` at (4.50, 4.75, 1.75)
- `laser_3` at (6.10, 4.75, 1.75)
- `laser_4` at (-6.10, 2.65, 2.03)
- `laser_5` at (-4.50, 2.65, 2.03)
- `laser_6` at (4.50, 2.65, 2.03)
- `laser_7` at (6.10, 2.65, 2.03)
- `laser_8` at (-6.10, -1.85, 2.03)
- `laser_9` at (-4.50, -1.85, 2.03)

### Lit faces (the only glow)
- `laser_glow`: 32 faces, e.g. (-6.2,5.9) (-6.0,5.9) (-4.6,5.9) (-4.4,5.9) (4.4,5.9) (4.6,5.9) (6.0,5.9) (6.2,5.9) (-6.2,3.9) (-6.0,3.9) ...
- `lamp_y`: 4 faces, e.g. (-1.0,5.7) (1.0,5.7) (-3.4,-3.1) (3.4,-3.1)
- `engine_glow`: 4 faces, e.g. (-0.5,-6.1) (-0.5,-6.1) (0.5,-6.1) (0.5,-6.1)
- `lamp_g`: 2 faces, e.g. (6.3,5.3) (6.3,-4.4)
- `lamp_r`: 2 faces, e.g. (-6.3,5.3) (-6.3,-4.4)
- `lamp_b`: 1 faces, e.g. (0.0,4.0)
<!-- measured:end -->
