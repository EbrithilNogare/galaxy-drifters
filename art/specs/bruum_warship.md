---
id: bruum_warship
name: Bruum Warship
family: races
code: art/race_bruum.py
---
## Job
The war comb: nineteen cells, a queen cell raised in the middle, guns grown up from the front cells.

## Look in one line
A big honeycomb of 19 hexagonal cells in a hexagon, a tall queen cell in the middle, three barrel stacks rising from the front cells.

## Size
About 12 cells long, 11.5 wide, 2.4 high. About 2,200 triangles.

## Layout
1. **Comb:** one centre cell, six in the first ring, twelve in the second, all radius 1.25 flat-topped hexagons with centres 2.17 apart.
2. **Heights:** centre (queen) 1.6; first ring 0.9; second ring 0.5 for the rear half and 0.7 for the front.
3. **Guns:** the three front cells of the second ring each carry a barrel: a slim cone 1.4 high from the cell floor to above the rim, with a glowing tip.
4. **Honey:** every cell without a barrel has glowing honey; the queen cell is capped with a `bruum_3` dome (hexagonal lid) with a glow ring.

## Colour and light
Floors `bruum_1`, walls `bruum_2`, rims `bruum_3`; `bruum_glow` for honey, barrel tips and the dome ring.

## Anchors
`laser` x3 at the barrel tips; `engine` at the rear cell (0, -5.2, 0.2).

## Never
Windows, plates, any human part.
