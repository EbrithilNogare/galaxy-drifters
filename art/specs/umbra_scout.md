---
id: umbra_scout
name: Umbra Scout
family: races
code: art/race_umbra.py
---
## Job
The smallest Umbra ship: a slim body with one horn to shout with and two ears to listen.

## Look in one line
A thin dark body with a flaring horn in front and two fan-shaped ears swept back, cold white rings along the horn.

## Size
About 4 cells long, 3.4 wide, 0.8 high. About 350 triangles.

## Layout
1. **Body:** a tapering rod 2.6 long, radius 0.3, y -1.2 to 1.4.
2. **Horn:** a flaring trumpet from y 1.0 to 2.1, radius 0.12 to 0.55.
3. **Rings:** two thin glowing rings round the horn at 60 % and 85 % of its length.
4. **Ears:** two flat fans of radius 1.6 (100 degrees wide), apex at the body at y 0, pointing out and back (+-130 degrees from forward), with five ribs each.

## Colour and light
Body `umbra_1`, horn `umbra_2`, ears `umbra_2` with `umbra_3` ribs; the only light is `umbra_glow` on the horn rings.

## Anchors
`laser` at the horn mouth (0, 2.1, 0.2); `engine` at the body end (0, -1.2, 0.1).

## Never
Windows, hard plates: the ship is all listening.
