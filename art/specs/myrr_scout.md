---
id: myrr_scout
name: Myrr Scout
family: races
code: art/race_myrr.py
---
## Job
The smallest Myrr ship: a single mushroom that flies stalk first.

## Look in one line
A mushroom lying on its side: a domed cap in front, a stalk trailing behind, a green glow along the cap's rim.

## Size
About 4 cells long, 2.4 wide, 1.0 high. About 250 triangles.

## Layout
1. **Cap:** a dome of radius 1.2, 0.8 high, a lighter centre patch and three small round bumps on top.
2. **Rim:** a thin glowing ring at the cap's lower edge, so the cap seems to glow from underneath.
3. **Stalk:** a lathe from the cap's back (y -0.6) to y -2.0, radius 0.35 narrowing to 0.2, with two rings.

## Colour and light
Cap `myrr_2`, centre patch and bumps `myrr_3`, stalk `myrr_1` with `myrr_2` rings; `myrr_glow` on the rim only.

## Anchors
`laser` at the cap's front (0, 1.2, 0.4); `engine` at the stalk end (0, -2.0, 0.2).

## Never
Hard edges, windows.
