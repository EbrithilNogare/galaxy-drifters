---
id: pyrrh_scout
name: Pyrrh Scout
family: races
code: art/race_pyrrh.py
---
## Job
The smallest Pyrrh ship: a few slabs of cooled crust held apart by the lava under them.

## Look in one line
Six dark slabs of crust floating a hand's width apart over a glowing lava plate, the gaps lit orange.

## Size
About 4 cells long, 3 wide, 0.7 high. About 250 triangles.

## Layout
1. **Slabs:** six irregular polygons (a cracked ellipse 4 long, 3 wide, cut by six seed points), each pulled in 0.07 from its neighbours, 0.3 to 0.7 high, flat topped (slivers are left out).
2. **Lava plate:** one glowing plate under them, 0.1 thick, at z -0.1; only the gaps show it.

## Colour and light
Slabs `pyrrh_1`, `pyrrh_2` and `pyrrh_3` by height; the only light is `pyrrh_glow` in the gaps.

## Anchors
`laser` on the front slab (0, 1.8, 0.7); `engine` at the rear (0, -1.7, 0).

## Never
Smooth round shapes, windows.
