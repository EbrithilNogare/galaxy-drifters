# Fold: paper-thin storm life, so every ship is flat planes folded in creases (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials fold_1.._3 and fold_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from catalog import draw

def tri(b, p, q, r, m):
    """A flat triangle with both sides drawn."""
    i = [b.vert(v) for v in (p, q, r)]
    b.face(i, m); b.face(i[::-1], m)

def quad(b, p, q, r, s, m):
    tri(b, p, q, r, m); tri(b, p, r, s, m)

def crease(b, p, q, r=.04, m='fold_glow'):
    b.cyl(p, q, r, r, 4, m)

def dart(b, L, w, h, y0=0.0, z=0.0, keel=.4):
    """Two planes meeting at a centre crease, the edges raised h; a small keel under the crease."""
    n, t = (0, y0 + L / 2, z), (0, y0 - L / 2, z)
    tri(b, n, t, (-w / 2, y0 - L / 2, z + h), 'fold_2')
    tri(b, n, t, (w / 2, y0 - L / 2, z + h), 'fold_3')
    tri(b, (0, y0 + L * .3, z), (0, y0 - L / 2, z), (0, y0 - L / 2, z - keel), 'fold_1')
    crease(b, n, t, .04)

def scout(b):
    dart(b, 4.0, 1.8, .55)
    b.anchor('laser', (0, 2.0, .05)); b.anchor('engine', (0, -2.0, .1))

def pleats(b, pts_a, pts_b, h, m=('fold_2', 'fold_3'), lit=2):
    """An accordion between a base line (pts_a) and an edge line (pts_b) whose points alternate up and down by h."""
    for i in range(len(pts_a) - 1):
        a0, a1 = pts_a[i], pts_a[i + 1]
        b0 = (pts_b[i][0], pts_b[i][1], pts_b[i][2] + (h if i % 2 else -h))
        b1 = (pts_b[i + 1][0], pts_b[i + 1][1], pts_b[i + 1][2] + (h if (i + 1) % 2 else -h))
        quad(b, a0, a1, b1, b0, m[i % 2])
        if i % lit == 0: crease(b, a0, b0, .035)

def worker(b):
    n, t = (0, 3.5, .3), (0, -3.5, .3)
    tri(b, n, t, (-1.6, -3.5, .7), 'fold_2'); tri(b, n, t, (1.6, -3.5, .7), 'fold_3')
    tri(b, (0, 3.5, .3), (0, -3.5, .3), (0, -3.5, -.2), 'fold_1'); tri(b, (0, 3.5, .3), (0, -3.5, -.2), (0, 2.0, -.2), 'fold_1')
    crease(b, n, t, .05)
    ys = [2.2 - k * .63 for k in range(8)]
    for i in range(7):
        h0, h1 = (.9 if i % 2 else .5), (.9 if (i + 1) % 2 else .5)
        quad(b, (-.8, ys[i], .6), (-.8, ys[i + 1], .6), (-.8, ys[i + 1], .6 + h1), (-.8, ys[i], .6 + h0), 'fold_3')
        quad(b, (.8, ys[i], .6), (.8, ys[i + 1], .6), (.8, ys[i + 1], .6 + h1), (.8, ys[i], .6 + h0), 'fold_2')
        quad(b, (-.8, ys[i], .6 + h0), (-.8, ys[i + 1], .6 + h1), (.8, ys[i + 1], .6 + h1), (.8, ys[i], .6 + h0), 'fold_3' if i % 2 else 'fold_2')
        if i % 2 == 0: crease(b, (-.8, ys[i], .6 + h0), (.8, ys[i], .6 + h0), .04)
    b.anchor('laser', (0, 3.5, .35)); b.anchor('engine', (0, -3.5, .3))

def warship(b):
    dart(b, 8.0, 1.6, .5, y0=0.0)
    tri(b, (0, 4.0, 0), (0, 2.0, .9), (-.5, 2.0, .2), 'fold_2'); tri(b, (0, 4.0, 0), (0, 2.0, .9), (.5, 2.0, .2), 'fold_3')
    tri(b, (0, 6.0, .8), (0, 4.0, 0), (0, 3.0, .9), 'fold_1'); tri(b, (0, 6.0, .8), (-.35, 3.6, .3), (.35, 3.6, .3), 'fold_3')
    crease(b, (0, 6.0, .8), (0, 3.0, .9), .04)
    tips = []
    for sx in (-1, 1):
        base = [(sx * .8, 1.0 - k * .57, .35) for k in range(8)]
        edge = [(sx * (6.0 - .1 * k), -2.0 - k * .43, .35) for k in range(8)]
        pleats(b, base, edge, .6)
        for k in range(1, 8, 2):
            ex, ey, ez = edge[k][0], edge[k][1], edge[k][2] + .6
            b.prism([(ex - .14, ey), (ex, ey + .3), (ex + .14, ey), (ex, ey - .1)], ez - .05, ez + .25, 'fold_glow')
            tips.append((ex, ey + .3, ez + .1))
    for p in tips[:4]: b.anchor('laser', p)
    b.anchor('engine', (0, -4.2, .2))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('fold_' + role, 'alien', f, role)
