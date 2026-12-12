---
id: merrow_scout
name: Merrow Scout
family: races
code: art/race_merrow.py
---
## Job
The smallest Merrow ship: a pilot-sized manta that skims between rocks and calls the others by the glow on its wing edges.

## Look in one line
A small flat manta ray: a diamond wing with a low ridge down its back, two horn lobes at the nose and a thin whip tail.

## Size
About 4 cells long counting the tail (wingspan 4.4 cells, body 2.8, tail 1.4), 0.5 cell high. About 300 triangles.

## Layout
1. **Wing:** one flat diamond plate. Plan points (x, y): nose (0, 1.4), tips (+-2.2, -0.1), rear corners (+-0.9, -1.0), rear notch (0, -0.7). Two layers: an underside (z -0.16 to 0) and a top that is the same outline pulled in 0.25 (z 0 to 0.14).
2. **Ridge:** a rounded spine along the middle, from y 1.1 to -0.9, 0.2 cell radius at the middle, 0.32 high; the lightest hull colour.
3. **Horn lobes:** two small flat triangles that curl forward from the nose at x +-0.4, 0.7 long.
4. **Tail:** a thin tapering rod from the wing notch (y -0.8) back to y -2.2, radius 0.1 down to 0.02.
5. **Edge glow:** a thin glowing strip along each leading wing edge (the accent), 0.05 cell wide.

## Colour and light
Wing underside `merrow_1`, top `merrow_2`, ridge and horns `merrow_3`, the tail `merrow_1`. The only light is `merrow_glow` on the two leading edges and a spot at the tail root.

## Anchors
`laser` at the nose (0, 1.4, 0.1); `engine` at the tail root (0, -0.9, 0).

## Never
Round edges, a cockpit, windows, anything straight and boxy: a Merrow is soft in plan and flat in section.
