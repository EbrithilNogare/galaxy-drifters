---
id: merrow_miner
name: Merrow Miner
family: races
code: art/race_merrow.py
---
## Job
The dredger: it sweeps rocks into its mouth with a toothed comb and keeps them in a belly pouch; a small bulb cabin carries the crew. Merrow weapon: the harpoon, a barbed spike on a glowing tether, fired from a bundle of launch tubes.

## Look in one line
A broad manta with a toothed comb along its leading edges, a big pouch bulging on its back, a glass-like cabin bulb at the head and a pair of small harpoon tubes at the shoulders for self-defence.

## Size
About 9 cells long (wingspan 9, body 6, tail 3), 1.4 high. About 1,300 triangles.

## Layout
1. **Wing:** diamond, nose (0, 3.0), tips (+-4.5, -0.2), rear corners (+-1.8, -2.3), notch (0, -1.8); under z -0.3 to 0, top 0 to 0.28.
2. **Comb:** on each leading edge five flat teeth (0.6 long, 0.25 wide) pointing forward and down, `merrow_3`, and a glowing grind line along the nose edge.
3. **Hold:** a pouch ellipsoid (3.2 long, 2.2 wide, 1.2 high) on the back behind the ridge, `merrow_2` with a glowing seam: about 40 % of the body.
4. **Cabin:** a faceted bulb of radius 0.6 on the ridge at y 1.6 with a glowing ring: room for a crew of four.
5. **Weapon:** two tube bundles of 3 harpoons at x +-1.0, y 0.4, each tube 1.2 long, harpoon heads (`merrow_3`) at the mouths with a glowing tether line.
6. **Tail:** a rod from the notch to y -4.8.

## Colour and light
Wing `merrow_1`/`merrow_2`, comb and harpoon heads `merrow_3`; `merrow_glow` on the grind line, the pouch seam, the cabin ring and the tethers.

## Anchors
`laser` x2 at the harpoon mouths; `engine` at the tail root (0, -1.9, 0).

## Never
Lasers or any beam; hard boxes for the hold.
