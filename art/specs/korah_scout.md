---
id: korah_scout
name: Korah Scout
family: races
code: art/race_korah.py
---
## Job
The smallest Korah ship: a young coral branch grown into a hull.

## Look in one line
A small branching coral: one stem that forks three times, tips lit pale yellow.

## Size
About 4 cells long, 3.4 wide, 0.5 high. About 350 triangles.

## Layout
1. **Trunk:** a tapering rod from the rear (0, -1.8) forward, 1.6 long, radius 0.2 to 0.14.
2. **Forks:** every branch ends in two children, +-32 degrees off its direction (a little uneven), each 0.7 of its parent's length and 0.75 of its radius, three levels deep (8 tips).
3. **Polyps:** a small glowing bead on every tip.

## Colour and light
Trunk and thick branches `korah_1`, thin branches `korah_2`, tips `korah_3`; the only light is `korah_glow` on the tip beads.

## Anchors
`laser` at the middle front tip; `engine` at the trunk root (0, -1.8, 0.1).

## Never
Straight machined parts: it grew.
