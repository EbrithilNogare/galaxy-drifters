---
id: umbra_worker
name: Umbra Worker
family: races
code: art/race_umbra.py
---
## Job
The cave hauler: a thick body with four listening ears, a hold slung at the back.

## Look in one line
A long thick body with two pairs of ear fans and a short horn in front, a round cargo sac behind.

## Size
About 7 cells long, 6 wide, 1.0 high. About 800 triangles.

## Layout
1. **Body:** a rod y -2.6 to 2.6, radius 0.5 in the middle.
2. **Horn:** at the front, y 2.2 to 3.4, flaring to radius 0.7, with two glowing rings.
3. **Ears:** two pairs of fans of radius 2.6, apex at y 1.2 and -0.4, pointing out at +-100 degrees.
4. **Sac:** a faceted ellipsoid 2.4 long, 1.6 wide at the rear (y -3.8 to -1.4), `umbra_1`, with a faint `umbra_3` band.

## Colour and light
Body and sac `umbra_1`, ears and horn `umbra_2`, ribs `umbra_3`; `umbra_glow` on the horn rings.

## Anchors
`laser` at the horn mouth; `engine` at the sac (0, -3.8, 0.2).

## Never
Boxes.
