---
id: bruum_scout
name: Bruum Scout
family: races
code: art/race_bruum.py
---
## Job
The smallest Bruum ship: three wax cells grown together, enough to carry one builder.

## Look in one line
Three flat-topped hexagonal wax cells joined in a triangle, each open at the top with a honey glow inside.

## Size
About 4 cells long, 3.7 wide, 0.7 high. About 300 triangles.

## Layout
1. **Cells:** three hexagons of radius 1.15 (flat-topped, a vertex on +x), centres 1.15 from the middle at 90, 210 and 330 degrees, touching edge to edge. Wall 0.18 thick and 0.6 high, a floor 0.12 thick.
2. **Rims:** the wall tops are the lightest colour; the front cell's wall is 0.15 higher.
3. **Honey:** a flat glowing hexagon (radius 0.55, the rest of the floor stays wax) sits just above the floor of every cell.

## Colour and light
Floors `bruum_1`, walls `bruum_2`, rims `bruum_3`; the honey is `bruum_glow`, the only light.

## Anchors
`laser` at the front cell (0, 1.2, 0.5); `engine` between the two rear cells (0, -1.5, 0.1).

## Never
Round parts, struts, windows: a Bruum ship is nothing but hexagonal cells.
