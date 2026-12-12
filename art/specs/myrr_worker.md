---
id: myrr_worker
name: Myrr Worker
family: races
code: art/race_myrr.py
---
## Job
The gatherer: shelf fungus, three half-discs stacked on a trunk, spore sacs hanging on them.

## Look in one line
A trunk with three bracket shelves, each a half-disc stepped back, with glowing spore sacs along their edges.

## Size
About 7 cells long, 4.5 wide, 1.4 high. About 700 triangles.

## Layout
1. **Trunk:** a thick lathe along the ship, y 3 to -3, radius 0.5 to 0.35.
2. **Shelves:** three half-discs, front to back, radii 2.2, 2.0, 1.7, centred at y 1.6, 0, -1.5, each 0.25 thick, stacked 0.3 higher each, flat side against the trunk, a `myrr_3` rim.
3. **Sacs:** six small ellipsoids (0.3) hanging on the outer edge of the shelves, glowing.

## Colour and light
Trunk `myrr_1`, shelves `myrr_2` with `myrr_3` rims; `myrr_glow` on the sacs.

## Anchors
`laser` at the front of the trunk (0, 3.0, 0.3); `engine` at the trunk's end (0, -3.0, 0.2).

## Never
Smooth round caps: this one is shelves.
