---
id: bruum_worker
name: Bruum Worker
family: races
code: art/race_bruum.py
---
## Job
The builder-hauler: a flower of seven cells, the middle one a tall silo, some capped with wax lids.

## Look in one line
Seven hexagonal cells in a flower, a tall silo in the middle, four cells capped with wax and three open and glowing.

## Size
About 7 cells long, 6.4 wide, 1.4 high. About 700 triangles.

## Layout
1. **Flower:** one centre cell and six round it, all hexagons of radius 1.2, flat-topped, centres 2.08 apart.
2. **Silo:** the centre cell is 1.4 high with a thick `bruum_3` rim and a small cap in the middle.
3. **Outer cells:** 0.6 high; the four rear cells carry flat wax lids (`bruum_2`, 0.1 thick, with a `bruum_3` bar), the front three are open with honey glow.
4. **Scoops:** the three front cells are open, ready to take ore.

## Colour and light
Floors `bruum_1`, walls `bruum_2`, rims and lids `bruum_3`; the honey of the open cells is `bruum_glow`.

## Anchors
`laser` at the front cell (0, 2.1, 0.6); `engine` at the rear (0, -3.2, 0.1).

## Never
Anything round or smooth.
