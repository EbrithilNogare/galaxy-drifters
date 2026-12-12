---
id: umbra_warship
name: Umbra Warship
family: races
code: art/race_umbra.py
---
## Job
The sound cannon: three horns in front and two huge ears that gather the echo.

## Look in one line
A narrow body with a big central horn and two smaller ones, two very large fan ears swept back, glowing rings on every horn.

## Size
About 12 cells long, 11 wide, 1.4 high. About 1,300 triangles.

## Layout
1. **Body:** y -4 to 3.5, radius 0.7 in the middle.
2. **Horns:** a central horn y 2.5 to 6.0, flaring to radius 1.2; two side horns at x +-1.4, y 2.0 to 4.4, flaring to radius 0.7. Two to three glowing rings on each.
3. **Ears:** two fans of radius 4.8, 110 degrees wide, apex at y 0.5, pointing back and out (+-125 degrees), with eight ribs each.

## Colour and light
Body `umbra_1`, horns and ears `umbra_2`, ribs `umbra_3`; `umbra_glow` on the horn rings.

## Anchors
`laser` x3 at the horn mouths; `engine` at the body end (0, -4.0, 0.2).

## Never
Human parts.
