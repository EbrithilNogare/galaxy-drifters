---
id: nano
name: Nano
family: ships
code: art/fleet.py
source: art/plans.json
---
## Job
The Small Starter you fly: Nano class.

## Look
The starter: a patched-up service pod. A short armoured body holding the 1 x 3 grid, two pods on short struts (the crew's cabins on the right, the store and the fuel on the left; inside: Crew and rooms), one gun on a mount on the centre line at the nose, one engine. The lab sits in front of the grid, scaled down to fit (S.lab_place). Body stations: y -> (keel z, chine z, roof z); the roof is as wide as the plan less a 2 m shoulder. Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a dark glass cockpit on the forward slopes (`window_glass`: glossy, never lit, never blue; user, 2026-12-13), no portholes on a small ship and small portholes on the cabin pod (to build: real-interiors), none on the store pod, cyan engines. Inner grid 1 x 3 for modules, 1 floor(s), 1 engine slot(s) below it, 1 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`). Roof machinery is light on purpose (user, 2026-12-11): a quarter of the Micro's per area, so the detail layer is a cable run on each strut, one antenna and one dish.

## Lab anchors
Floor 1 carries the `lab` anchor (its scale is the lab's scale here) and, next to it, the nine plate anchors of the lab model (`plate_collector_hydrogen|helium|neon|xenon`, `plate_crafter`, `plate_desk`, `plate_store`, `plate_rack`, `plate_specimen`, each named `<name>_0_nano_floor_0` in the glb) at the top centre of each machine, and `light_lab` x2. The lab's south wall is a 1.2 m half wall so the tilted Lab screen sees in (`art/specs/lab.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

## Crew and rooms (inside, floor 1; `06-art-style.md` -> Plan it like a real place)
**Story.** A second-hand service pod a small company hands to a new pilot. 29 x 48 m over its pods (the body 16.4 x 48 m), one deck, 5 m deck to deck. Crew 5: three fly it (pilot, co-pilot, navigator, who is also the captain) and two technicians keep it running. They live aboard for weeks, so the pod is small but complete: everyone has a bed, there is somewhere to eat together, to wash, to train and to fix things.

**Needs** (one line each, where it is). The grid (1 x 3 cells, x +-0.5, y +-1.5, its well's rim to x +-0.62, y +-1.62) and the engine tile never move: the rooms fill only the space between them and the hull. In the body that is a strip 2.7 m wide each side of the grid; the two pods are 3.4 m wide inside and 23 m long.
| Need | Where | What is in it |
|---|---|---|
| Bridge, 3 seats | body, left strip, front (y 0.87..1.58) | three seats facing the left wall under the cockpit glass, a console with two screens in front of each, the middle seat the captain's (yellow) |
| Server room | body, right strip, front (y 0.87..1.58) | a row of server racks on the outer wall, screens on the partition |
| Mess and lounge for 5 | body, left strip, middle (y 0.06..0.57) | a sofa for three on the outer wall, a table in front of it with a stool at each end: five seats |
| Galley | body, left strip, middle (y -0.76..0.0) | a galley counter (cooker, sink, cupboards) on the outer wall, warm light |
| Small gym | body, left strip, rear (y -1.6..-1.06) | a treadmill and a weight bench |
| Crew lockers, suits, airlock | body, right strip, middle (y -0.15..0.57) | the airlock: a sealed chamber at the hull (y -0.15..0.20) with a door to the corridor and one in the hull's shoulder, red light; suits and lockers on the outer wall before it |
| Maintenance workshop | body, right strip, middle (y -0.76..-0.18) | a workbench, a tool wall, a repair drone on its pad |
| Life support | body, right strip, rear (y -1.6..-1.06) | air and water recycler (a machine), pipe walls |
| Captain's cabin, 1 bed | right pod, front (y 0.9..1.33) | a bed, a desk with a stool, a locker |
| Crew cabin, 4 beds | right pod, middle (y -0.76..0.57) | two double bunks on the outer wall, lockers |
| Bathroom | right pod, rear (y -1.6..-1.06) | a shower, a toilet and a washstand along the hull, a door to the pod corridor |
| Store | left pod, front and middle (y -0.76..1.33) | crates in rows, two wide |
| Fuel and power | left pod, rear (y -1.6..-1.06) | fuel pumps and power cells (the pod's old job) |
| Sensor and comms bay | the nose in front of the lab | a closed box, serviced from outside (a hatch on its top) |
| Lab | in front of the grid (unchanged) | the shared lab part, scaled 0.665 |
| Engine room | behind the grid (unchanged) | power machine, coolant tank, screens on the stern wall |

**Moving through it.** A corridor 1 m wide runs down each strip beside the grid (x 0.63..0.76), from the cross walkway in front of the grid to the walkway behind it. A wall 2.6 m high (x 0.76..0.80) separates the corridor from the rooms; each room has a doorway (a door frame 2 m wide) on it. At each strut (y 0.72 and -0.91) a short cross passage runs from the corridor through the hull door into the pod. Inside a pod the corridor runs along its inner side (x 1.39..1.51) with the rooms on the outer side behind a 2.6 m wall with doors. One deck: no stairs, no ladders; the way out is the airlock at the hull's edge.

**Light.** Cool light over the bridge, the server room, the workshop and the store; warm light over the mess, the galley, the cabins and the bathroom; teal at the engines; red at the airlock; the lab light. The crew pod has cabins, so it is lit (`06-art-style.md` rule 10: light where people live or work).

**Floors.** Boards where people live, plates where they work, grating round machines, yellow bay lines where things are stored.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 7.95 x 1.78 cells (across x along x height); lowest z -0.4, highest z 1.38.
- Triangles: 674.
- Materials by surface area: `paint_base_dark` 36%, `metal_dark` 21%, `paint_1_dark` 15%, `paint_base` 13%, `paint_1` 6%, `metal_mid` 5%, `paint_2` 1%, `metal_black` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.67 x 0.66 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.20.
```
..88..
.6996.
.6996.
678876
668876
.7776.
477774
477.64
677776
.6776.
.5775.
..55..
```
Paint map of what is seen from above:
```
..da..
.bfab.
......
bbjabb
.dccd.
.hcck.
bbeabb
.dccb.
b.ccbb
.bcab.
..ff..
..dd..
```
Key: `a` = `paint_base`, `b` = `paint_1_dark`, `c` = `paint_1`, `d` = `metal_mid`, `e` = `paint_2`, `f` = `metal_dark`, `h` = `window_glass`, `j` = `metal_light`, `k` = `hazard`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.20, 0.34)
- `laser_0` at (0.00, 2.60, 1.16)

### Lit faces (the only glow)
- `lamp_y`: 4 faces, e.g. (-1.3,0.7) (1.3,0.7) (-1.3,-0.9) (1.3,-0.9)
- `lamp_r`: 2 faces, e.g. (-1.9,1.2) (1.0,0.0)
- `laser_glow`: 2 faces, e.g. (-0.1,3.8) (0.1,3.8)
- `lamp_b`: 1 faces, e.g. (0.0,1.2)
- `lamp_g`: 1 faces, e.g. (1.8,1.2)
- `engine_glow`: 1 faces, e.g. (0.0,-4.1)
<!-- measured:end -->
