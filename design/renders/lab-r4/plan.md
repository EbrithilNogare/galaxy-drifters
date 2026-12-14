# Lab, round 4: contents and layout plan

The lab as a room of its own (not cut to a ship). About 18 x 10 m, walls 4.6 m, the front (camera side) open. The Lab screen camera looks from the south, 50 degrees from straight down, 40 degree field. Code: `art/lab_r4.py` (pictures only, never exported). Units in the code are metres.

## What the room is for
One person runs it. Three jobs, read left to right: **gas** comes in from space, is **crafted** into cells and parts, and **research** studies what you brought back. Every block has its own floor, wall colour and light, so the eye sorts the room into three before it reads a single machine. Interactive things are big, lit, and stand forward on the floor; decoration hugs the walls, is darker and smaller, and never glows in a gas colour.

## Block 1: GAS (left, cool light, steel grating floor)
| Item | Interactive? | What it shows |
|---|---|---|
| 4 collectors (hydrogen, helium, neon, xenon), on the wall above their tanks | yes (plate, upgrade 1-10) | a duct up through the ceiling to the hull scoop, a compressor housing, a copper condenser coil that frosts and drips into the tanks; a level plate with 10 pips (lit = level) |
| Their tanks, on a plinth under each collector | yes (the glass is the gauge) | glass tanks with glowing see-through liquid in the gas colour, bubbles, rings at 1/4, 1/2, 3/4; level 1 = one small flask, level 10 = four big tanks |
| Collector growth by level | - | housing 0.8 to 1.8 m wide, more stages, cooling fins from level 3, armour plates from 6, hazard band from 7, heavy beams and a cage from 9, 2 ducts from 5 |
| Floor lines to the crafter | flow highlight | one pipe per gas with a band of its colour |
| Gas bottle rack, wall gauges, valve wheels, frost mist | decor | small, dark, no gas glow |

## Block 2: CRAFT (centre, neutral white light, dark workshop floor with yellow lines)
| Item | Interactive? | What it shows |
|---|---|---|
| Crafter: a big workbench island | yes | steel top; a glass fabrication chamber with a part being printed (lit plate, print head, sparks); a robot arm holding a finished part; a screen on an arm; gas pipes into its back |
| Queue rack | yes (+1 slot per level) | an upright rack of slot bays; a lit lamp per slot, a job crate in the full ones |
| Cell store | yes (cells held) | a glass-doored cabinet with fuel cells glowing cyan in rows |
| Tool wall, parts bins, stool, cart | decor | on the back wall, matte |

## Block 3: RESEARCH (right, warm light, wood floor and a rug)
| Item | Interactive? | What it shows |
|---|---|---|
| Research desk | yes (topics, upgrade) | a wooden desk, two screens, a keyboard, open books, a desk lamp, a chair; next to it the **sample scanner** (a lit pedestal under a glass bell, a glowing alien sample in it, a scanning ring), replacing the hologram cone |
| Specimen tube | yes (research progress) | a tall glass tube of green liquid with a creature floating in it, tubes to the ceiling, a small console |
| Library | decor | full-height bookcases of coloured books, a few alien finds on the shelves, a ladder |
| Server closet | decor | two racks of blinking lights behind glass |
| Reading corner | decor | armchair, floor lamp, side table with a mug, plant, rug, a star chart on the wall |

## Separating the blocks (each variant picks one)
Floor material per block; wall colour per block; light colour per block; plus one of: pillars with a header beam, half walls with glass, a raised research platform, glass partitions, arches, planters, a lit ring.

## Ten variants (the axes)
Layout (row along the back wall / gas on the left wall / research on a platform / arc), mood and light colours, separation, tank style (cylinder, pill, sphere, hexagon, dewar with a window), collector housing (box with fan, drum, hexagon, dome). The four gases stand at mixed levels in every picture (for example 7, 5, 3, 1), so one picture shows the growth too.

## Palette
Palette names only. A richer lab look comes from colours the palette already has and the inside style did not use: `umber`, `sand`, `dune` (wood), `teal`, `moss`, `rust_dark` (fabric), `navy` (rug), `rust` and `yellow` as copper and brass (metallic). The liquids use the gases' own colours from `data/labgases.json` (the GUI's colours), not their palette snaps, so they glow true.
