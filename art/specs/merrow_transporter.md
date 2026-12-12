---
id: merrow_transporter
name: Merrow Transporter
family: races
code: art/race_merrow.py
---
## Job
The ferry: a giant flat manta that carries cargo in four sacs and passengers in a row of bulbs. Merrow weapon: the harpoon, a barbed spike on a glowing tether, fired from a bundle of launch tubes.

## Look in one line
A very wide manta with two pairs of long cargo sacs on its back, a row of three passenger bulbs along the ridge and two harpoon bundles on the shoulders.

## Size
About 15 cells long (wingspan 15, body 10, tail 5), 2.2 high. About 2,000 triangles.

## Layout
1. **Wing:** diamond, nose (0, 5.4), tips (+-7.5, -0.6), rear corners (+-3.4, -4.8), notch (0, -3.8).
2. **Hold:** four sacs (4.2 long, 2.6 wide) at x +-2.8, y 2.0 and y -2.2, `merrow_2` with glowing seam rings; about 60 % of the body.
3. **Passengers:** three bulbs of radius 0.7 along the ridge at y 4.0, 1.0 and -2.0, glowing rings: forty passengers.
4. **Weapon:** two bundles of 3 harpoons at x +-5.0, y 0.5.
5. **Tail:** a rod to y -8.5 with a fin.

## Colour and light
As the miner.

## Anchors
`laser` x2 at the harpoon mouths; `engine` at the tail root (0, -4.0, 0).

## Never
Lasers; a hold that is a box.
