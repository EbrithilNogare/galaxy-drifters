---
id: max_fable_medium
name: Max Fable Medium
family: ships
code: art/max_fable.py
source: art/plans.json
---
## Job
A second model of the Max class for the Debug model viewer, drawn from the class's blueprint alone and without looking at the class's own model (`max.md`): the plan (94.5 x 94.6 m, `plan.js` → `VARIANTS`), 2 floors, the 5 x 8 grid, the places of the 10 laser slots and the 4 engine slots. The game does not fly it.

## Look
A company's long-haul workhorse: it carries, fights and mends. From the bow to the stern, seen from above:
1. **Bow:** a cargo door (hazard frame) in the blunt nose plate. The bridge sits right over it at the very front of deck 2 (roof z 1.55): five panes on its front slope, three down each side (`window_glass`).
2. **Gun deck:** a block 3 m higher (z 2.0) behind the bridge carries the two chase guns, so they fire over the bridge. Under it, on deck 2, their magazines.
3. **Flight deck:** the flat roof over the grid (z 1.62) is the deck of the ship's tender, a cargo drone: a hexagonal pad (`paint_2` ring, a lamp at each corner) abeam the forward pylons, six hatches (`paint_1`) round it, an approach line from the stern. On the starboard edge, abeam the pad, stands flight control: a small cupola with glass toward the pad and a blue beacon, the one thing on the ship that is not mirrored.
4. **Side decks:** the citadel is 5 m narrower each side than the hull below it, which leaves a walkable deck (z 0.74, gunmetal) all along both sides.
5. **Engine house:** a block (z 2.15) with a radiator plate, two stacks 8 m tall with the company's band (`paint_2`), louvres down the fantail to the stern plate with the four engine slots (2 x 2).
6. **Holds:** each side hull is a long, low hold (eaves z 0.82), one deck high, on two box-girder pylons with a catwalk mark. Its roof slopes up (`paint_1`) to a flat spine (z 1.2) that carries four guns in a line, a loading hatch (hazard frame) between each two: a broadside. Red (port) and green (starboard) lamps on the spine's ends.
Paint: `paint_base` 58 % of the top view, `paint_1` 26 %, `paint_2` 3 %, the rest gunmetal and glass. Sides and keel plain.

## Detail (the player's ship only)
Placed by hand, each piece with a job: the tender on its pad, a deck crane over the port hatches, a dish and two aerials on the bridge roof, the chase guns' director, the fuel and water mains along both side decks, a power trunk along each hold's guns, two stern lights, a cable run on every pylon.

## Lab anchors
Floor 1 carries the `lab` anchor (scale 1, the full 16 x 9 m lab, right in front of the grid, its back wall at y 5.6), the nine `plate_<machine>` anchors and `light_lab` x2 (`art/specs/lab.md`).

## Never
Textures, round caps, smooth shading, a glowing hull, machinery scattered at random.

## Crew and rooms (inside; `06-art-style.md` -> Plan it like a real place)
**Story.** A ship that is away for months and must do everything itself: haul, escort, repair. The body is 55 x 94 m, two decks of 5 m; the two holds are 16 x 60 m, one deck. Crew 17: the captain; four officers (pilot, navigator, chief engineer, cargo master); twelve ratings (two gunners, a sensor operator, three engine-room technicians, three cargo handlers who also fly the tender, a mechanic, a medic, a cook). Deck 1 is the ship's street: everyone lives and works along it. Deck 2 is small and quiet: a corridor round the grid, the officers and the bridge in the bow, the upper engine room.

**What never moves.** The grid (5 x 8 cells, x +-2.5, y +-4) on both decks, the two engine tiles behind it on each deck. On deck 1 a strip 7 m wide is left each side of the grid; on deck 2 only a corridor.

**Deck 1**
| Need | Where | What is in it |
|---|---|---|
| Bow hold | the nose, behind the cargo door | a lane up the middle, stacked crates either side, racks, a loader drone |
| Lab | in front of the grid, centre | the shared lab part, full size; a corridor past each side of it to the bow hold |
| Gas plant | port of the lab | compressor, pump, four tanks capped in the four gas colours |
| Main stairs | starboard of the lab | the stairs up to the officers' deck, lockers, a plant |
| Mess for 24, galley | port strip, front | six tables of four; the galley counter and its pass |
| Crew cabins x3 (12 beds) | port strip, middle | two double bunks, lockers, a table each |
| Washrooms, laundry | port strip, middle | two closed cubicles; four washing machines, racks |
| Lounge, gym | port strip, rear | two sofas, the film wall; two treadmills, a weight bench, a mat |
| Workshop, parts store | starboard strip, front | a tool wall, a workbench, two repair drones; racks, crates |
| Sick bay | starboard strip, middle | two beds, the medic's desk, lockers |
| Life support, garden, provisions | starboard strip, middle | the air plant, two water tanks, a pipe wall; three hydroponic beds; racks and the cold store |
| Suit room, damage control | starboard strip, rear | suits, a bench, lockers; the rear pylon passages beside it are the airlocks (red light) |
| Engine room | behind the grid | a reactor and a coolant tank each side of the engine tiles, screens on the stern wall, the chief engineer's console (port), the ladder up (starboard) |
| Port hold | the port side hull | a trunk under every gun, crates between them, racks on the outer wall, an aisle on the inboard side |
| Starboard hold | the starboard side hull | a trunk under every gun, ore and fuel tanks between them, a pipe wall |

**Deck 2**
| Need | Where | What is in it |
|---|---|---|
| Bridge, 5 seats | the bow, over the cargo door | pilot and navigator at the glass, gunnery and sensors at the sides (three screens each), the captain's seat (yellow) behind the plot table |
| Captain's cabin | port, behind the bridge | a bed, a desk, a plant |
| Officers' cabins x2 (4 beds) | port and starboard | two beds each; a desk |
| Magazines x2 | under the two chase guns | the gun's trunk, ready charges; red light |
| Stairwell | starboard, in front of the grid | the stairs' hole behind a rail, lockers |
| Corridor | all round the grid | the ladder up into flight control (starboard, abeam the pad) |
| Upper engine room | behind the grid | power distribution, capacitor cells, the ladder's hole |

Beds: 1 + 4 + 12 = 17 for 17. Seats at work: 5 on the bridge, 1 in the engine room, 1 in the sick bay, 1 in the lab.

**Moving through it.** Deck 1: a corridor 1.2 m wide down each side of the grid, a 2.8 m wall with a doorway to every room, a passage through each pylon into a hold. Deck 2: the corridor round the grid and a middle corridor from the grid to the bridge. Between decks: the main stairs (starboard of the lab), the ladder between the engine rooms.

**Light.** Warm where people rest and eat, cool where they work, teal at the engines, red in the magazines and the airlocks, the lab light in the lab.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 13 x 13.97 x 3.7 cells (across x along x height); lowest z -0.45, highest z 3.25.
- Triangles: 1586.
- Materials by surface area: `paint_base_dark` 35%, `paint_base` 23%, `metal_dark` 20%, `metal_mid` 7%, `paint_1` 7%, `paint_1_dark` 4%, `metal_black` 2%, `paint_2` 1%.
- Anchors: engine x4, laser x10.
### Top view (front = top row, one character = 1.18 x 1.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.45 up in steps of 0.41.
```
...47474...
...57.75...
55455555455
55.55555.55
553.5558355
552.5558255
55.55555.55
552.....255
55355555355
44455555444
..499.994..
...45454...
```
Paint map of what is seen from above:
```
...aiaia...
...ccacc...
adc.....cda
f...b.b...f
hca.k.k.ach
f...kgka..f
adcakakacda
h.c.b.b.c.h
cca..g..acc
ad..b.b..da
..cafafac..
.....cc....
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `metal_mid`, `d` = `paint_1_dark`, `f` = `metal_black`, `g` = `paint_2`, `h` = `hazard`, `i` = `window_glass`, `k` = `lamp_y`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.50, -5.70, 1.03)
- `engine_1` at (-0.50, -5.70, 0.34)
- `engine_2` at (0.50, -5.70, 1.03)
- `engine_3` at (0.50, -5.70, 0.34)
- `laser_0` at (-1.15, 5.30, 2.25)
- `laser_1` at (1.15, 5.30, 2.25)
- `laser_2` at (-5.38, 3.20, 1.45)
- `laser_3` at (5.38, 3.20, 1.45)
- `laser_4` at (-5.38, 1.20, 1.45)
- `laser_5` at (5.38, 1.20, 1.45)
- `laser_6` at (-5.38, -0.80, 1.45)
- `laser_7` at (5.38, -0.80, 1.45)
- `laser_8` at (-5.38, -2.80, 1.45)
- `laser_9` at (5.38, -2.80, 1.45)

### Lit faces (the only glow)
- `laser_glow`: 20 faces, e.g. (-1.2,6.5) (-1.1,6.5) (1.1,6.5) (1.2,6.5) (-5.5,4.4) (-5.3,4.4) (5.3,4.4) (5.5,4.4) (-5.5,2.4) (-5.3,2.4) ...
- `lamp_y`: 8 faces, e.g. (-1.9,6.4) (1.9,6.4) (-0.7,2.4) (0.7,2.4) (-1.4,1.2) (1.4,1.2) (-0.7,0.0) (0.7,0.0)
- `lamp_b`: 6 faces, e.g. (2.4,1.6) (2.4,1.5) (2.4,1.5) (2.4,1.5) (2.5,1.5) (2.4,1.4)
- `engine_glow`: 4 faces, e.g. (-0.5,-6.6) (-0.5,-6.6) (0.5,-6.6) (0.5,-6.6)
- `lamp_g`: 2 faces, e.g. (5.4,3.9) (5.4,-3.4)
- `lamp_r`: 2 faces, e.g. (-5.4,3.9) (-5.4,-3.4)
<!-- measured:end -->
