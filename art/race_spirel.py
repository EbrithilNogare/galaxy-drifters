# Spirel: shell-dwellers who add one chamber a year, so every ship is a coiled shell (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials spirel_1.._3 and spirel_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from shipkit import hexagon
from catalog import draw

def shell(b, n, rho_last, step_deg=40, q=1.12, z=.35, spines=0, glow_from=99):
    """Chambers on a logarithmic spiral round the heart: centre radius rho_k = rho_last * q^(k - n + 1), a chamber is .42 of it big, 40 degrees on from the one before.
    The last chamber sits at 0 degrees (right side) so its mouth, along the spiral, faces forward (+Y). The whole shell is centred at 0. Returns (mouth point, spine tips)."""
    step = math.radians(step_deg)
    ch = []
    for k in range(n):
        rho = rho_last * q ** (k - n + 1)
        a = -(n - 1 - k) * step
        ch.append((rho * math.cos(a), rho * math.sin(a), a, rho * .42, rho))
    xs = [c[0] + c[3] for c in ch] + [c[0] - c[3] for c in ch]; ys = [c[1] + c[3] for c in ch] + [c[1] - c[3] for c in ch]
    ox, oy = (max(xs) + min(xs)) / 2, (max(ys) + min(ys)) / 2
    g = math.log(q) / step
    tips, mouth = [], None
    with b.at((-ox, -oy, 0)):
        for k, (x, y, a, s, rho) in enumerate(ch):
            tx, ty = g * math.cos(a) - math.sin(a), g * math.sin(a) + math.cos(a)
            L = math.hypot(tx, ty); tx, ty = tx / L, ty / L
            m = 'spirel_2' if k % 2 == 0 else 'spirel_3'
            p0 = (x - tx * s * 1.05, y - ty * s * 1.05, z); p1 = (x + tx * s * 1.05, y + ty * s * 1.05, z)
            b.lathe(p0, p1, [(0, s * .5), (.18, s * .95), (.82, s * .95), (1, s * .55)], 7, ['spirel_1', m, 'spirel_1'], cap1='spirel_glow' if k == n - 1 else 'spirel_1')
            if k == n - 1: b.prism(hexagon(s * .5, x, y), z + s * .93, z + s * .97, 'spirel_glow')       # the mouth also glows on top, so it is seen from above
            if k == n - 1: mouth = (x + tx * s * 1.05 - ox, y + ty * s * 1.05 - oy)
            if spines and k >= n - spines:
                ux, uy = math.cos(a), math.sin(a)
                sp0 = (x + ux * s * .8, y + uy * s * .8, z + s * .4); sp1 = (x + ux * (s * .8 + 1.1), y + uy * (s * .8 + 1.1), z + s * .4)
                b.lathe(sp0, sp1, [(0, s * .22), (1, .04)], 5, 'spirel_3', cap1='spirel_glow' if k >= n - glow_from else 'spirel_3')
                tips.append((sp1[0] - ox, sp1[1] - oy, z + s * .4))
    return mouth, tips

def scout(b):
    mouth, _ = shell(b, 14, 1.5)
    b.anchor('laser', (mouth[0], mouth[1], .35)); b.anchor('engine', (-.4, -1.2, .2))

def worker(b):
    mouth, _ = shell(b, 16, 2.1, z=.55)
    pts = [(2.6 * math.cos(k * math.pi / 8), 3.3 * math.sin(k * math.pi / 8)) for k in range(16)]
    b.prism(pts, 0, .25, 'spirel_1', top='spirel_2', inset=.15)
    b.anchor('laser', (mouth[0], mouth[1], .55)); b.anchor('engine', (0, -3.2, .1))

def warship(b):
    mouth, tips = shell(b, 16, 3.9, z=.9, spines=10, glow_from=6)
    for t in tips[-3:]: b.anchor('laser', t)
    b.anchor('engine', (-.5, -4.0, .3))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('spirel_' + role, 'alien', f, role)
