---
id: torin_warship
name: Torin Warship
family: races
code: art/race_torin.py
---
## Job
The war gyro: three hoops of growing size on one spine, coils along the spine.

## Look in one line
Three concentric hoops tilted against each other on a long spine, six small coil rings along the spine, a glowing core.

## Size
About 12 cells long and wide, 4 high. About 2,300 triangles.

## Layout
1. **Hoops:** radius 3.0, 4.5 and 5.9, tube 0.22, tilted 0, 28 and -28 degrees about the long axis.
2. **Spine:** a rod y -6 to 6, radius 0.2, with six small coil rings (radius 0.7, tube 0.12) at y 5, 3.2, 1.4, -1.4, -3.2, -5.
3. **Core:** a faceted sphere of radius 1.0 in the middle with a glowing band.

## Colour and light
Hoops `torin_2`, spine `torin_1`, coils `torin_3`; `torin_glow` for the core, the coil gaps and the front tip.

## Anchors
`laser` x2 at the front coils; `engine` at the rear (0, -6.0, 0.2).

## Never
Human parts.
