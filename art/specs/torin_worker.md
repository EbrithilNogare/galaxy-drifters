---
id: torin_worker
name: Torin Worker
family: races
code: art/race_torin.py
---
## Job
The carrier: two crossed hoops with a cargo sphere held in their centre.

## Look in one line
Two hoops crossing at an angle, a rod through them, a cargo sphere in the middle.

## Size
About 7 cells across, 2.6 high. About 900 triangles.

## Layout
1. **Hoops:** two rings of radius 3.0, tube 0.18; one flat, one tilted 62 degrees about the long axis.
2. **Rod:** y -3.3 to 3.3, radius 0.14.
3. **Hold:** a faceted sphere of radius 1.3 in the middle (`torin_1` with a `torin_3` band).
4. **Brackets:** four short arms from the hold to the hoops.

## Colour and light
Hoops `torin_2`, hold `torin_1` with bands, brackets `torin_3`; `torin_glow` where the hoops cross and at the rod ends.

## Anchors
`laser` at the front rod end; `engine` at the rear rod end.

## Never
Boxes.
