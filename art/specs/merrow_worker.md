---
id: merrow_worker
name: Merrow Worker
family: races
code: art/race_merrow.py
---
## Job
The hauler: a manta that swallows ore into a pouch slung under its belly.

## Look in one line
A broad manta ray with two big scoop horns at the nose and two fat cargo sacs on its back.

## Size
About 7 cells long counting the tail (wingspan 7.4, body 5, tail 2), 1.0 high with the sacs. About 700 triangles.

## Layout
1. **Wing:** the scout's diamond scaled to span 7.4, plan points nose (0, 2.4), tips (+-3.7, -0.2), rear corners (+-1.5, -1.8), notch (0, -1.3). Underside z -0.25 to 0, top z 0 to 0.24.
2. **Ridge:** a rounded spine from y 2 to -1.6, 0.35 radius, 0.5 high.
3. **Scoop horns:** two long flat horns from the nose, each curling outward and forward 1.8 long and 0.7 wide at the mouth, open sides facing inward, `merrow_3` rims.
4. **Cargo sacs:** two ellipsoids on the back, one each side of the ridge at x +-1.15, 2.6 long and 1.4 wide, rising 0.7 above the wing (z 0.2 centre), `merrow_1` ends and `merrow_2` middle, each with a glowing seam ring round its middle.
5. **Tail:** a rod from y -1.4 to -3.6, radius 0.18 to 0.03, ending in a small fin.
6. **Edge glow:** thin strips on the leading edges of the wing .

## Colour and light
Wing as the scout; `merrow_glow` on the leading edges and the sacs' seam rings.

## Anchors
`laser` at the nose between the horns (0, 2.4, 0.1); `engine` at the tail root (0, -1.5, 0).

## Never
A hard box for the hold: the sacs are round. No guns on the wings.
