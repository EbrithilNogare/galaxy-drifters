---
id: ossa_warship
name: Ossa Warship
family: races
code: art/race_ossa.py
---
## Job
The war skeleton: a huge skull prow, a long spine, a rib cage round a red core.

## Look in one line
A great skull with an open toothed jaw in front, a spine of twelve vertebrae, five pairs of ribs closed round a glowing red core, a spiked tail.

## Size
About 12 cells long, 4.6 wide, 1.8 high. About 1,800 triangles.

## Layout
1. **Skull:** 3.2 long, 2.4 wide, 0.9 high at the front of the ship, a jaw below it opened 0.4, teeth along both, two eye glows and a crest.
2. **Spine:** twelve vertebrae from y 1.8 to -5.2, radius 0.5 in the middle to 0.25 at the tail.
3. **Ribs:** five pairs from y 0.8 to -3.0, each of seven segments, reaching x +-2.3, 1.5 high, the rear ones shorter.
4. **Core:** a glowing octagonal prism (radius 0.7) in the cage between the ribs.
5. **Tail:** a long spike of three tapering vertebrae and a bone blade.

## Colour and light
Bone `ossa_3`, `ossa_2`, shadows `ossa_1`; `ossa_glow` for the core, the eyes and the fang tips.

## Anchors
`laser` x2 at the lower fangs; `engine` at the tail (0, -5.4, 0.3).

## Never
Plates, windows, any human part.
