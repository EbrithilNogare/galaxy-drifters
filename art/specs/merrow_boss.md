---
id: merrow_boss
name: Merrow Boss
family: races
code: art/race_merrow.py
---
## Job
The Leviathan Ray: the great manta that leads the Merrow, a moving fortress with a hold, a hall for passengers and a battery of harpoons. Merrow weapon: the harpoon, a barbed spike on a glowing tether, fired from a bundle of launch tubes.

## Look in one line
A huge double-ridged manta with armour plates down its back, three bulbs, two cargo sacs, six harpoon batteries across its shoulders and two barbed tails.

## Size
About 22 cells long (wingspan 22, body 15, tail 7), 3.0 high. About 3,800 triangles.

## Layout
1. **Wing:** diamond, nose (0, 8.4), tips (+-11, -1.0), rear corners (+-5.0, -7.5), notch (0, -6.0), two steps.
2. **Ridges:** two rounded spines at x +-0.8, y 6 to -4, with five armour plates (`merrow_3`) across them.
3. **Hold and hall:** two sacs (5 long, 3 wide) at x +-3.8, y -2.5; three bulbs (radius 0.9) at y 5.0, 2.8, 0.6.
4. **Weapon:** six harpoon batteries of 5 tubes, at (+-3, 4.5), (+-6.5, 3.0) and (+-9.5, 1.0), 1.6 long.
5. **Tails:** two rods at x +-1.2 from y -6 to -13, each with a barb blade.
6. **Edge glow:** along both leading edges.

## Colour and light
As the miner.

## Anchors
`laser` x6 at the batteries; `engine` x2 at the tail roots.

## Never
Lasers; human parts.
