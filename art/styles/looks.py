"""Style lab, step 2: twenty looks painted from the G-buffers of gbuffer.py.

python3 art/styles/looks.py <gbuffer_dir> <out_dir> [slug ...] [--view wide|close]

Each look is what one Unity shader plus a baked sky (and a cheap full-screen pass, where the look needs one) would
draw. Writes <slug>_<view>.webp. Needs numpy, Pillow and OpenEXR 3.x (pip)."""
import sys
import numpy as np
from PIL import Image
from common import *  # noqa: F401,F403

LOOKS = {}


def look(slug, geo='hard'):
    def reg(fn):
        LOOKS[slug] = (geo, fn)
        return fn
    return reg


# ---------------------------------------------------------------- helpers
def base_table(**kw):
    d = dict(hull='#b9b4a8', hull2='#8b92a0', accent='#c8702e', dark='#2c303c', metal='#9aa4b4', glass='#14283c',
             glow='#7fe7ff', lamp='#ff6a50', hazard='#e8b020', container='#3d7d78', ehull='#4a2a34', eaccent='#b02c3c',
             station='#9a98a6', sdark='#3c3a50', solar='#1c3266', rock='#6e5c52', ore='#ffb030', planet='#5a7090',
             decal='#e8e2d4', gold='#c99435', window='#ffcf7a', eglow='#ff6a3a')
    d.update(kw)
    return d


def emissive(g, table, glow=1.0, window=1.0):
    e = np.zeros((g.h, g.w, 3), F)
    for slot, k in (('glow', 2.2 * glow), ('eglow', 2.2 * glow), ('lamp', 2.0 * glow), ('window', 1.7 * window)):
        m = g.mat == ID[slot]
        e[m] = lin(table[slot]) * k
    return e


def planet_colour(g, stops, warp=1.6, band=0.11, seed=40):
    """Bands of a gas planet, bent by noise, in the planet's own frame."""
    p = g.opos
    w = fbm(p[..., 0] * 0.16, p[..., 1] * 0.16, p[..., 2] * 0.16, 5, seed)
    fine = fbm(p[..., 0] * 0.55, p[..., 1] * 1.6, p[..., 2] * 0.55, 4, seed + 3)
    t = np.mod(p[..., 1] * band + (w - 0.5) * warp + (fine - 0.5) * 0.35, 1.0)
    return ramp(t, stops)


def planet_land(g, sea, land, cloud, seed=44):
    p = g.opos * 0.13
    w = fbm(p[..., 0] * 2, p[..., 1] * 2, p[..., 2] * 2, 5, seed)
    c = fbm(p[..., 0] + w, p[..., 1] - w, p[..., 2], 6, seed + 1)
    col = mix(lin(sea), lin(land), smooth(0.5, 0.56, c))
    cl = fbm(p[..., 0] * 2.4 + w * 2, p[..., 1] * 4.0, p[..., 2] * 2.4, 5, seed + 2)
    return mix(col, lin(cloud), smooth(0.5, 0.75, cl) * 0.85)


def put(albedo, mask, colour):
    return np.where(mask[..., None], colour, albedo).astype(F)


def atmosphere(g, colour, power=1.0, width=16):
    """The thin lit air round the planet: a rim on the disc and a soft glow outside it."""
    pm = (g.mat == ID['planet']).astype(F)
    soft = blur(pm, width * g.px)
    outside = np.clip(soft * 2 - pm, 0, 1) * (~g.solid)
    nv = np.clip((g.n * g.v).sum(-1), 0, 1)
    inside = pm * (1 - nv) ** 2.2
    lit = smooth(-0.25, 0.6, g.ndl)
    lit_out = smooth(0.15, 0.7, blur(np.where(pm > 0, lit, 0), width * 2 * g.px) / np.maximum(blur(pm, width * 2 * g.px), 1e-3))
    return lin(colour) * ((inside * lit * 1.5 + outside * lit_out * 0.9) * power)[..., None]


def space(g, base='#05070e', clouds=None, star=1.0, seed=5, dust=0.7, tint=('#9fc4ff', '#ffe3bd'), glints=9):
    clouds = clouds or [('#1d3b66', 0.75, 0.2, 0.5, 0.8), ('#4a1f52', 0.18, 0.75, 0.45, 0.6)]
    sc = 1.0 if g.view == 'wide' else 0.75
    bg = nebula(g.h, g.w, base, clouds, seed=seed, scale=sc, dust=dust)
    if star:
        bg = bg + stars(g.h, g.w, 0.0009 * star, seed + 1, tint, glints, g.px) * star
    return bg


def rock_vary(g, albedo, light, dark, scale=0.55, seed=60):
    r = g.m('rock')
    n = g.noise(scale, 5, seed)
    n2 = g.noise(scale * 4, 3, seed + 4)
    col = mix(lin(dark), lin(light), smooth(0.34, 0.68, n * 0.75 + n2 * 0.25))
    return put(albedo, r, col * (0.85 + 0.3 * n2)[..., None])


def hazard(g, albedo, yellow, black):
    h = g.m('hazard')
    return put(albedo, h, mix(lin(black), lin(yellow), g.stripes(0.24).astype(F)))


def light_fx(g, fg, bg, lay, glow, strength=1.0, expo=1.0):
    """Compose: solids over sky, effects added, bloom of everything bright, soft shoulder."""
    img = over(g, fg, bg) + lay
    g_src = glow * g.solid[..., None] + lay + np.clip(img - 0.92, 0, None)
    img = img + bloom(g_src, 0.75 * strength, sizes=(6 * g.px, 20 * g.px, 58 * g.px))
    return tone(img * expo)


def flat_fx(lay, gain=2.2):
    """For print looks: the effects as opaque shapes, (alpha, colour)."""
    peak = lay.max(-1)
    col = lay / np.maximum(peak, 1e-4)[..., None]
    return smooth(0.12, 0.45, peak * gain / 2.2), np.clip(col, 0, 1)


# ================================================================ 1 painted
@look('painted')
def painted(g):
    t = base_table(hull='#cdb995', hull2='#7f93a8', accent='#d8602a', dark='#453a58', metal='#a7b0c6',
                   container='#2f8f83', ehull='#6a3044', eaccent='#cf3552', station='#b0a5ba', sdark='#554a70',
                   rock='#8a6a5c', solar='#2a4a8c', gold='#e6a838')
    alb = g.table(t, '#888888')
    alb = rock_vary(g, alb, '#a98670', '#54404a')
    alb = hazard(g, alb, '#f2bc2c', '#3a2c48')
    alb = put(alb, g.m('planet'), planet_colour(g, [(0, '#7a4a62'), (0.25, '#c4795a'), (0.45, '#e8b27a'),
                                                      (0.6, '#9a5a66'), (0.8, '#4f3f66'), (1, '#7a4a62')]))
    line, rnd = g.panels(0.95, 0.02)
    wob = g.noise(1.1, 4, 1)
    stroke = fbm(g.opos[..., 0] * 1.4, g.opos[..., 1] * 7.0, g.opos[..., 2] * 3, 4, 7)
    paint = 1 + (rnd - 0.5) * 0.14 + (wob - 0.5) * 0.42 + (stroke - 0.5) * 0.30
    alb = alb * paint[..., None]
    # hue drift: patches lean warm or cool, the way a painter mixes
    hue = g.noise(0.45, 3, 12)
    alb = alb * mix(np.array([0.90, 0.98, 1.14], F), np.array([1.14, 0.99, 0.86], F), smooth(0.3, 0.7, hue))
    # gradient along the ship: nose lighter, tail deeper
    alb = alb * (0.90 + 0.22 * smooth(-5, 6, g.opos[..., 0]))[..., None]
    alb = alb * (1 - line * 0.45)[..., None]
    chip = g.edge * smooth(0.34, 0.62, g.noise(3.2, 3, 3))
    hi = smooth(0.08, 0.55, g.edge) * smooth(0.35, 0.8, g.cav)
    alb = mix(alb, alb * 1.55 + lin('#fff0d0') * 0.16, hi * 0.85)
    alb = mix(alb, lin('#f6e3c0'), chip * 0.55)
    half = (g.ndl * 0.5 + 0.5) ** 1.7 * (0.35 + 0.65 * g.shadow)
    light = mix(np.broadcast_to(lin('#3a2a70'), alb.shape), np.broadcast_to(lin('#7a6a9a'), alb.shape), smooth(0.0, 0.34, half))
    light = mix(light, np.broadcast_to(lin('#fff0d4') * 1.45, alb.shape), smooth(0.30, 0.86, half))
    occ = np.power(g.ao, 0.9) * (0.5 + 0.5 * g.cav)
    shade = mix(np.broadcast_to(lin('#241640'), alb.shape), light, occ)
    fg = alb * shade
    rim = smooth(0.30, 0.85, 1 - (g.n * g.v).sum(-1)) * np.clip(g.n @ np.array([0.75, -0.6, 0.25], F), 0, 1)
    fg += lin('#46c8ff') * (rim * 0.9 * g.ao)[..., None]
    spec = np.clip((g.n * (g.L + g.v) / 1.9).sum(-1), 0, 1) ** 28 * g.shadow
    fg += lin('#ffe9c8') * (spec * np.where(g.m('glass', 'metal', 'gold'), 1.0, 0.18))[..., None]
    gl = g.m('glass') & (g.obj == 1)
    sheen = ramp(np.clip(g.n[..., 1] * 0.9 + 0.45, 0, 1), [(0, '#0c1c34'), (0.45, '#1c5a80'), (0.75, '#58c4d8'), (1, '#d8f8ff')])
    fg = put(fg, gl, sheen * (0.45 + 0.55 * g.shadow)[..., None] + lin('#ffffff') * (spec * 0.9)[..., None])
    em = emissive(g, t)
    fg = fg + em
    bg = space(g, '#0b0a1c', [('#5b2a6e', 0.14, 0.2, 0.55, 1.0), ('#12707a', 0.8, 0.15, 0.5, 0.95),
                              ('#a8474f', 0.62, 0.92, 0.42, 0.5), ('#1d2f6a', 0.45, 0.55, 0.7, 0.55)], star=0.8, seed=21,
               dust=0.55)
    lay = effects(g, dict(engine=('#2a8cff', '#e8fbff'), beam='#4dffb0'))
    img = light_fx(g, fg, bg + atmosphere(g, '#ff9a7a', 0.7), lay, em)
    return vignette(img, 0.3)


# ================================================================ 2 paperback 1978
@look('paperback')
def paperback(g):
    t = base_table(hull='#e9dcbc', hull2='#c7402e', accent='#efac18', dark='#24283c', metal='#c3c6c8',
                   container='#1f7f8e', ehull='#2b2a3a', eaccent='#e4572e', station='#d8cfb4', sdark='#4a4a63',
                   rock='#8d6f66', solar='#31508f', decal='#24283c', glass='#0f3550')
    alb = g.table(t, '#888888')
    alb = rock_vary(g, alb, '#b39080', '#4f3c4e', 0.45)
    alb = hazard(g, alb, '#efac18', '#24283c')
    x, y = g.opos[..., 0], g.opos[..., 1]
    hm = g.m('hull', 'hull2') & (g.obj == 1)
    # the big livery of the painted covers: bands across the hull, checks on the engine pods
    alb = put(alb, hm & (x > 1.55) & (x < 2.05), lin('#24283c'))
    alb = put(alb, hm & (x > 2.05) & (x < 2.6), lin('#efac18'))
    alb = put(alb, g.m('hull') & (g.obj == 1) & (x < -1.9) & (x > -2.3), lin('#c7402e'))
    check = ((np.floor(x * 2.4) + np.floor(y * 2.4)) % 2 == 0)
    alb = put(alb, g.m('accent') & (g.obj == 1) & (np.abs(y) > 2.3) & (x < -3.45) & check, lin('#24283c'))
    alb = put(alb, g.m('ehull') & (np.mod(x * 0.62 + np.abs(y) * 0.3, 1.0) > 0.76), lin('#e9dcbc'))
    alb = put(alb, g.m('planet'), planet_colour(g, [(0, '#1f4b6e'), (0.2, '#3d8c95'), (0.42, '#f1d9a0'), (0.55, '#e0843f'),
                                                      (0.75, '#8b3552'), (1, '#1f4b6e')], warp=0.9, band=0.085))
    line, rnd = g.panels(0.6, 0.016)
    alb = alb * (1 + (rnd - 0.5) * 0.16 - line * 0.34)[..., None]
    alb = alb * (1 + (g.noise(0.9, 4, 2) - 0.5) * 0.18)[..., None]
    ndl = np.clip(g.ndl * 0.85 + 0.15, 0, 1) * (0.25 + 0.75 * blur(g.shadow, 3 * g.px))
    air = smooth(0.0, 1.0, ndl)
    fg = alb * (mix(np.broadcast_to(lin('#40367a') * 0.75, alb.shape), np.broadcast_to(lin('#fff2d6') * 1.35, alb.shape), air))
    fg *= (0.35 + 0.65 * g.ao)[..., None]
    warm = np.clip(g.n @ np.array([0.6, -0.75, 0.1], F), 0, 1) ** 1.5 * g.ao
    fg += lin('#ff7a48') * (warm * 0.42)[..., None]
    spec = np.clip((g.n * (g.L + g.v) / 1.88).sum(-1), 0, 1) ** 14 * g.shadow
    fg += lin('#fff6e2') * (spec * 0.42)[..., None]
    em = emissive(g, t)
    fg = fg + em
    sky = gradient(g.h, g.w, '#0a1440', '#c65a62', mid='#25246a')
    x_, y_ = grid(g.h, g.w)
    glow = np.exp(-(((x_ / g.w - 0.86) * 1.3) ** 2 + ((y_ / g.h - 1.02) * 1.6) ** 2) * 3.2)
    sky = sky + lin('#ffc27a') * (glow * 0.8)[..., None]
    puff = nebula(g.h, g.w, '#000000', [('#2c8a96', 0.82, 0.18, 0.34, 1.0), ('#d8607a', 0.1, 0.22, 0.36, 0.7),
                                         ('#f0a060', 0.55, 0.95, 0.4, 0.6)], seed=33, scale=0.8, dust=0.0)
    bg = sky * 0.85 + puff + stars(g.h, g.w, 0.00035, 6, glints=14, size=g.px * 1.5)
    lay = effects(g, dict(engine=('#48b4ff', '#ffffff'), beam='#ffe066', sparks='#fff1c2'))
    img = light_fx(g, fg, bg + atmosphere(g, '#ffd9a0', 0.9, 22), lay, em, 0.9)
    img = srgb(img)
    img = img * (0.95 + 0.05 * paper(g.h, g.w, 8))[..., None]
    img = img * 0.93 + lin_to_paper(img) * 0.07
    img = grain(vignette(img, 0.22), 0.032)
    return ('srgb', img)


def lin_to_paper(img):
    return np.clip(img * np.array([1.05, 0.98, 0.86], F) + np.array([0.05, 0.03, 0.02], F), 0, 1)


# ================================================================ 3 ligne claire
@look('ligne')
def ligne(g):
    t = base_table(hull='#f1e4c3', hull2='#8fb8a8', accent='#e07b54', dark='#4a4b6a', metal='#c9cfd0', glass='#3f6f8a',
                   container='#e8b04a', ehull='#8d4b68', eaccent='#e2574c', station='#e6dcc6', sdark='#8b86a4',
                   rock='#cf9b7c', solar='#54719c', gold='#eab556', decal='#35304a', glow='#bff6ff', lamp='#ff6248')
    alb = g.table(t, '#888888')
    alb = hazard(g, alb, '#eab556', '#4a4b6a')
    alb = put(alb, g.m('planet'), planet_colour(g, [(0, '#7fa9a6'), (0.49, '#7fa9a6'), (0.5, '#e9c9a0'), (0.64, '#e9c9a0'),
                                                      (0.65, '#d98d72'), (0.72, '#d98d72'), (0.73, '#7fa9a6'), (1, '#7fa9a6')],
                                                  warp=1.1))
    alb = rock_vary(g, alb, '#d5a283', '#c08d74', 0.4)
    lit = g.ndl * np.where(g.shadow > 0.5, 1, 0)
    shade = lit < 0.34
    fg = put(alb, shade, alb * lin('#8a86c0') * 1.15)
    fg = put(fg, (lit > 0.9) & g.m('hull', 'accent', 'hull2', 'container', 'rock'), np.minimum(alb * 1.22 + 0.02, 1))
    x, y = grid(g.h, g.w)
    px = g.px
    hatch = (np.mod((x + y) / (8.5 * px), 1.0) < 0.2) & (shade | (g.ao < 0.42))
    dots = (g.m('rock', 'planet')) & (~shade) & (g.noise(2.6, 2, 5) > 0.72)
    fg = put(fg, hatch & g.solid, fg * 0.45)
    fg = put(fg, dots, fg * 0.6)
    line, _ = g.panels(1.3, 0.016)
    fg = put(fg, line > 0.5, lin('#3a3552'))
    fg = put(fg, g.m('glow', 'lamp', 'window', 'eglow'), g.table(t, '#888888'))
    fg = put(fg, g.m('glass') & (np.mod((x - y * 0.6) / (60 * px), 1.0) < 0.16), lin('#c8ecf2'))
    ink = lin('#241f38')
    ol = dilate(g.outline(0.45, 0.5, True), max(1, int(round(px))))
    # sky in flat shapes with thin contour lines
    f = blur(nebula(g.h, g.w, '#000000', [('#ffffff', 0.78, 0.22, 0.5, 1.1), ('#ffffff', 0.15, 0.78, 0.5, 0.9)],
                    seed=14, dust=0.0, scale=1.7)[..., 0], 7 * px)
    bands = np.digitize(f, [0.07, 0.19, 0.36])
    cols = np.array([lin(c) for c in ('#1f2a4a', '#243352', '#2a415f', '#365a70')])
    bg = cols[bands]
    edge = (bands != shift(bands, 2, 0)) | (bands != shift(bands, 0, 2))
    bg = put(bg, edge, lin('#16203c'))
    st = stars(g.h, g.w, 0.00022, 17, glints=0)
    bg = put(bg, dilate(smooth(0.04, 0.12, st.max(-1)), 1) > 0.5, lin('#f4ead0'))
    rnd = np.random.default_rng(3)
    for _ in range(14):
        p = np.array([rnd.uniform(0, g.w), rnd.uniform(0, g.h)], F)
        r = rnd.uniform(6, 12) * px
        tmp = np.zeros((g.h, g.w, 3), F)
        for d in (np.array([r, 0], F), np.array([0, r], F)):
            beam(tmp, p - d, p + d, 0.9 * px, '#ffffff', '#ffffff')
        bg = mix(bg, lin('#fbf2d8'), smooth(0.25, 0.6, tmp.max(-1)))
    img = over(g, fg, bg)
    ol_all = np.maximum(ol, 0) * np.where(g.solid | dilate(g.solid.astype(F), 2).astype(bool), 1, 0)
    img = mix(img, ink, ol_all)
    a, c = flat_fx(effects(g, dict(engine=('#49c6e8', '#fdf6dc'), enemy=('#f2724e', '#ffe8b8'), beam='#8ef0b4',
                                   bolt='#ff5468', hard=True, sparks='#fff0c0')))
    rim = np.clip(dilate(a, max(1, int(2 * px))) - a, 0, 1)
    img = mix(img, ink, rim * 0.9)
    img = mix(img, c, a)
    out = srgb(img) * (0.9 + 0.1 * paper(g.h, g.w, 5, 1.4))[..., None]
    return ('srgb', np.clip(out, 0, 1))


# ================================================================ 4 anime cel
@look('anime')
def anime(g):
    t = base_table(hull='#e7edf8', hull2='#7d93c8', accent='#ff8a2a', dark='#333a63', metal='#b9c6e4', glass='#1d5c99',
                   container='#2bb6a3', ehull='#7a2b55', eaccent='#ff3c5e', station='#cfd6ee', sdark='#5b648f',
                   rock='#8d7c93', solar='#2f55b0', gold='#ffc247', decal='#27305a')
    alb = g.table(t, '#888888')
    alb = hazard(g, alb, '#ffc22e', '#2c3058')
    alb = put(alb, g.m('rock'), mix(lin('#877691'), lin('#a5918e'), smooth(0.5, 0.52, g.noise(0.5, 4, 60))))
    alb = put(alb, g.m('planet'), planet_colour(g, [(0, '#2b4a9a'), (0.3, '#3f7fc0'), (0.31, '#8fd0e8'), (0.42, '#8fd0e8'),
                                                      (0.43, '#3f7fc0'), (0.7, '#5a54b4'), (1, '#2b4a9a')], warp=1.3))
    lit = g.ndl * smooth(0.35, 0.65, g.shadow)
    tone1 = smooth(0.30, 0.33, lit) * smooth(0.40, 0.43, g.ao * 0.6 + g.cav * 0.4)
    shadow_col = alb * lin('#6f6ad0') * 1.05
    fg = mix(shadow_col, alb * 1.08, tone1)
    top = smooth(0.90, 0.92, lit) * g.m('hull', 'accent', 'hull2', 'container', 'station', 'eaccent').astype(F)
    fg = mix(fg, np.minimum(alb * 1.3 + 0.03, 1), top)
    spec = np.clip((g.n * (g.L + g.v) / 1.88).sum(-1), 0, 1)
    fg = mix(fg, lin('#ffffff'), smooth(0.945, 0.952, spec) * g.m('glass', 'metal', 'gold', 'hull', 'accent'))
    edge_hi = smooth(0.18, 0.3, g.edge) * smooth(0.6, 0.8, g.cav) * tone1
    fg = mix(fg, np.minimum(alb * 1.7 + 0.12, 1), edge_hi * 0.8)
    x, y = grid(g.h, g.w)
    fg = mix(fg, lin('#bfe9ff'), (g.m('glass') & (np.mod((x - y * 0.5) / (90 * g.px), 1.0) < 0.14)) * 0.85)
    # rim: a hard band of back light along one side
    rim = smooth(0.46, 0.5, (1 - (g.n * g.v).sum(-1)) * np.clip(g.n @ np.array([0.8, -0.55, 0.2], F), 0, 1) * 1.6)
    fg = mix(fg, lin('#59e0ff'), rim * 0.95 * (g.mat != ID['planet']))
    line, _ = g.panels(1.05, 0.015)
    fg = fg * (1 - line * 0.5)[..., None]
    em = emissive(g, t)
    fg = put(fg, em.max(-1) > 0, em)
    ol = dilate(g.outline(0.45, 0.62, True), max(1, int(round(g.px * 1.0))))
    sil = dilate((g.solid & (g.mat != ID['planet'])).astype(F), max(2, int(round(2.4 * g.px))))
    ink = lin('#0e0c28')
    fg = mix(fg, ink, ol)
    bg = space(g, '#0a1038', [('#1a5ab0', 0.72, 0.12, 0.55, 1.0), ('#6a2f9e', 0.12, 0.85, 0.5, 0.9),
                              ('#18a0a8', 0.95, 0.55, 0.3, 0.6)], seed=41, star=1.1, dust=0.3, glints=18)
    bg = bg + atmosphere(g, '#7ad8ff', 1.1, 10)
    img = over(g, fg, bg)
    img = mix(img, ink, np.clip(sil - g.solid, 0, 1))
    lay = effects(g, dict(engine=('#2ea8ff', '#ffffff'), enemy=('#ff3c6e', '#fff0c8'), hard=True, beam='#52ffd0'))
    img = img + lay * 0.95 + bloom(lay + em * g.solid[..., None], 0.6, sizes=(6 * g.px, 20 * g.px, 50 * g.px))
    return tone(img)


# ================================================================ 5 comic ink and halftone
@look('comic')
def comic(g):
    t = base_table(hull='#b9ad95', hull2='#6f7f74', accent='#d65a1f', dark='#33302f', metal='#8f989a', glass='#1c4a52',
                   container='#b08a2a', ehull='#5a2426', eaccent='#b8272c', station='#a89e8c', sdark='#575047',
                   rock='#8f6a4c', solar='#24446a', gold='#d69a2a', decal='#14110f')
    alb = g.table(t, '#888888')
    alb = rock_vary(g, alb, '#b08560', '#5e4232', 0.6)
    alb = hazard(g, alb, '#e8ac18', '#14110f')
    alb = put(alb, g.m('planet'), planet_colour(g, [(0, '#8a3a2c'), (0.3, '#c96d2e'), (0.5, '#e0a548'), (0.7, '#9a4a30'),
                                                      (1, '#8a3a2c')], warp=1.3))
    blotch = g.noise(1.4, 5, 3)
    scratch = fbm(g.opos[..., 0] * 9 + g.opos[..., 1] * 2, g.opos[..., 1] * 1.2 - g.opos[..., 0], g.opos[..., 2] * 5, 3, 8)
    alb = alb * (1 + (blotch - 0.5) * 0.65)[..., None]
    streak = smooth(0.66, 0.72, scratch)
    alb = alb * (1 - streak * 0.5)[..., None]
    chip = smooth(0.1, 0.35, g.edge * g.noise(4.5, 3, 4))
    alb = mix(alb, lin('#e8ddc4'), chip)
    lit = g.ndl * (0.2 + 0.8 * g.shadow) * (0.45 + 0.55 * g.ao)
    tones = smooth(0.24, 0.27, lit) * 0.5 + smooth(0.55, 0.58, lit) * 0.5
    fg = alb * (0.28 + tones * 1.15)[..., None]
    x, y = grid(g.h, g.w)
    px = g.px
    cell = 7.0 * px
    u, v = (x * 0.707 + y * 0.707) / cell, (-x * 0.707 + y * 0.707) / cell
    dot = np.hypot(u - np.floor(u) - 0.5, v - np.floor(v) - 0.5)
    mid = smooth(0.62, 0.25, lit)
    fg = put(fg, (dot < mid * 0.5) & g.solid & (lit >= 0.25), fg * 0.45)
    hatch = (np.mod((x - y + scratch * 9) / (7 * px), 1.0) < 0.34) & (lit < 0.2)
    fg = put(fg, hatch, fg * 0.25)
    line, _ = g.panels(0.85, 0.022)
    fg = fg * (1 - line * 0.8)[..., None]
    spec = np.clip((g.n * (g.L + g.v) / 1.88).sum(-1), 0, 1) ** 30
    fg = mix(fg, lin('#fff4d8'), smooth(0.35, 0.45, spec) * g.shadow * g.m('glass', 'metal', 'gold', 'accent'))
    fg = mix(fg, np.minimum(alb * 1.8 + 0.1, 1), smooth(0.2, 0.4, g.edge) * (tones > 0.4) * 0.8)
    em = emissive(g, t)
    fg = put(fg, em.max(-1) > 0, em)
    ink = lin('#0b0808')
    thin = dilate(g.outline(0.45, 0.45, True), max(1, int(round(px))))
    thick = dilate(g.outline(1.1, 0, False), max(2, int(round(2.6 * px))))
    wobble = (fbm(x / 9, y / 9, octaves=2, seed=2) > 0.46).astype(F)
    ol = np.maximum(thin, thick * np.maximum(wobble, 0.6))
    # sky: flat printed colour with big dots
    f = nebula(g.h, g.w, '#000000', [('#ffffff', 0.74, 0.18, 0.5, 1.2), ('#ffffff', 0.12, 0.85, 0.45, 0.9)], seed=51,
               dust=0.2)[..., 0]
    bg = ramp(np.clip(f * 1.7, 0, 1), [(0, '#141228'), (0.25, '#1f1c3c'), (0.55, '#5a2440'), (1, '#c2472f')])
    c2 = 10.0 * px
    u2, v2 = (x + y * 0.2) / c2, y / c2
    d2 = np.hypot(u2 - np.floor(u2) - 0.5, v2 - np.floor(v2) - 0.5)
    bg = put(bg, d2 < np.clip(f * 1.1 - 0.05, 0, 0.45), bg * 1.9 + 0.004)
    bg = bg + stars(g.h, g.w, 0.00045, 9, glints=12, size=px * 1.3)
    img = over(g, fg, bg)
    img = mix(img, ink, ol * dilate(g.solid.astype(F), max(2, int(2.6 * px))))
    a, c = flat_fx(effects(g, dict(engine=('#2fb4ff', '#fff6d8'), enemy=('#ff6a1f', '#ffe27a'), beam='#b6ff4a',
                                   bolt='#ff2f3f', hard=True, sparks='#ffe27a')))
    rim = np.clip(dilate(a, max(2, int(3 * px))) - a, 0, 1)
    img = mix(mix(img, ink, rim), c, a)
    out = srgb(img) * (0.93 + 0.07 * paper(g.h, g.w, 6, 1.2))[..., None]
    return ('srgb', grain(vignette(np.clip(out, 0, 1), 0.25), 0.018))


# ================================================================ 6 arcade gloss
@look('arcade')
def arcade(g):
    t = base_table(hull='#f2f6ff', hull2='#2f86ff', accent='#ffb100', dark='#2a2f6e', metal='#b7c4f0', glass='#0b6ad0',
                   container='#1fd093', ehull='#7b2fd0', eaccent='#ff3d7a', station='#dfe4ff', sdark='#5a53c0',
                   rock='#a2755f', solar='#2556e0', gold='#ffc81e', decal='#2a2f6e', window='#ffe27a', ore='#ffd21f')
    alb = g.table(t, '#888888')
    alb = hazard(g, alb, '#ffd21f', '#2a2f6e')
    alb = rock_vary(g, alb, '#c08a68', '#7a5266', 0.45)
    alb = put(alb, g.m('planet'), planet_colour(g, [(0, '#3b2fb0'), (0.3, '#2f7fe8'), (0.5, '#43d0d8'), (0.68, '#2f7fe8'),
                                                      (1, '#3b2fb0')], warp=1.0))
    zg = smooth(-0.3, 1.9, g.pos[..., 2])
    alb = alb * (0.82 + 0.3 * zg)[..., None]
    soft = blur(g.shadow, 4 * g.px)
    half = np.clip(g.ndl * 0.6 + 0.4, 0, 1) * (0.55 + 0.45 * soft)
    light = mix(np.broadcast_to(lin('#5a3fb0') * 1.0, alb.shape), np.broadcast_to(lin('#ffffff') * 1.28, alb.shape),
                smooth(0.12, 0.92, half))
    occ = (0.35 + 0.65 * g.ao) * (0.65 + 0.35 * g.cav)
    fg = alb * light * occ[..., None]
    nv = np.clip((g.n * g.v).sum(-1), 0, 1)
    env = lobes(refl(g), 0.25, [((-0.5, 0.6, 0.6), '#ffffff', 0.25, 1.3), ((0.8, -0.2, 0.45), '#ff77d0', 0.3, 0.7),
                                ((-0.2, -0.85, 0.4), '#46f0ff', 0.3, 0.8)], '#31307a', '#141040', '#000000')
    gloss = np.where(g.mat == ID['rock'], 0.04, np.where(g.m('glass', 'gold', 'metal'), 0.9, 0.3)) * (g.mat != ID['planet'])
    fg += env * (gloss * (0.35 + (1 - nv) ** 2) * g.ao)[..., None]
    fg += lin('#8fe8ff') * (((1 - nv) ** 2.2) * np.clip(g.n @ np.array([0.7, -0.65, 0.2], F), 0, 1) * 1.6 * g.ao)[..., None]
    fg = mix(fg, np.minimum(alb * 1.6 + 0.2, 1.3), smooth(0.1, 0.6, g.edge) * smooth(0.5, 0.9, g.cav) * 0.8)
    spec = np.clip((g.n * (g.L + g.v) / 1.88).sum(-1), 0, 1) ** 60
    fg += (spec * soft * np.where(g.mat == ID['rock'], 0.05, 0.9) * (g.mat != ID['planet']))[..., None]
    em = emissive(g, t)
    fg = fg + em
    ink = lin('#141048')
    inner = g.outline(0.5, 0, True)
    fg = mix(fg, fg * 0.35, inner)
    sil = dilate((g.solid & (g.mat != ID['planet'])).astype(F), max(2, int(round(3.6 * g.px))))
    bg = space(g, '#1a1466', [('#2a6cf0', 0.76, 0.12, 0.6, 0.85), ('#a030c8', 0.1, 0.9, 0.55, 0.8),
                              ('#12b6c8', 0.45, 0.5, 0.55, 0.25)], seed=61, star=0.6, dust=0.0, glints=16)
    rnd = np.random.default_rng(12)
    bok = np.zeros_like(bg)
    for _ in range(26):
        halo(bok, np.array([rnd.uniform(0, g.w), rnd.uniform(0, g.h)], F), rnd.uniform(8, 34) * g.px,
             ['#6fd8ff', '#ff8ae0', '#ffe28a'][rnd.integers(3)], rnd.uniform(0.04, 0.12))
    bg = bg + bok + atmosphere(g, '#6fe6ff', 1.2, 24)
    img = over(g, fg, bg)
    img = mix(img, ink, np.clip(sil - g.solid, 0, 1))
    lay = effects(g, dict(engine=('#1fc8ff', '#ffffff'), enemy=('#ff2f8a', '#ffe9ff'), beam='#5cff7a', sparks='#fff27a',
                          length=0.9))
    img = img + lay + bloom(lay * 1.1 + em * g.solid[..., None] + np.clip(img - 0.85, 0, None), 0.75,
                            sizes=(6 * g.px, 22 * g.px, 64 * g.px))
    return sat(tone(img), 1.08)


# ================================================================ 7 toy diorama
@look('diorama')
def diorama(g):
    t = base_table(hull='#b9bcb4', hull2='#8e968e', accent='#b4532c', dark='#3b3d40', metal='#9da2a6', glass='#16303c',
                   container='#4a6e52', ehull='#5c3a34', eaccent='#9c2f28', station='#c8c3b4', sdark='#6a665e',
                   rock='#7d6c5c', solar='#23345e', gold='#b98a34', decal='#e8e2d0')
    alb = g.table(t, '#888888')
    alb = rock_vary(g, alb, '#9a8672', '#4e423a', 0.9)
    alb = hazard(g, alb, '#d8a52c', '#2c2c2c')
    alb = put(alb, g.m('planet'), planet_colour(g, [(0, '#3a5468'), (0.35, '#7d8f8e'), (0.55, '#b9a582'), (0.75, '#8a6450'),
                                                      (1, '#3a5468')], warp=1.5))
    line, rnd = g.panels(0.5, 0.018)
    alb = alb * (1 + (rnd - 0.5) * 0.24)[..., None]
    alb = alb * (1 + (g.noise(2.2, 4, 6) - 0.5) * 0.26)[..., None]
    # the model maker's wash in the recesses, dry brush on the edges, chips down to bare plastic
    wash = np.maximum(1 - g.cav, line)
    alb = mix(alb, lin('#1c1610'), np.clip(wash * 1.15, 0, 0.78))
    dry = smooth(0.06, 0.5, g.edge) * smooth(0.45, 0.85, g.cav)
    alb = mix(alb, alb * 1.5 + 0.09, dry * 0.8)
    chip = smooth(0.62, 0.68, g.noise(5.5, 3, 9)) * smooth(0.02, 0.2, g.edge + (1 - g.cav) * 0.2) * (g.obj == 1)
    alb = mix(alb, lin('#c9ccd0'), chip)
    soot = smooth(0.45, 0.7, g.noise(0.8, 4, 10)) * smooth(-2.0, -4.6, g.opos[..., 0]) * (g.obj == 1)
    alb = mix(alb, lin('#1a1614'), soot * 0.75)
    metal = np.where(g.m('metal', 'gold'), 0.85, 0.0).astype(F)
    rough = np.where(g.m('glass'), 0.08, np.where(g.m('rock', 'planet'), 0.9, 0.42)).astype(F)
    env = dict(boxes=[((-0.45, 0.55, 0.7), '#fff4e4', 0.3, 1.8), ((0.85, 0.1, 0.5), '#bcd4ff', 0.18, 1.2)],
               sky='#565c66', side='#2a2620', ground='#0a0806')
    g.shadow = blur(g.shadow, 2.2 * g.px)
    fg = pbr(g, alb, metal, rough, sun=('#ffedd0', 3.0), sky=('#b8c4d8', '#4a382a', 0.62), env=env,
             rim=[((0.8, -0.5, 0.3), '#86b0ff', 4, 1.4)], ao_power=1.25)
    em = emissive(g, t, 0.9)
    fg = fg + em
    bg = gradient(g.h, g.w, '#0b0b0e', '#16120f') * paper(g.h, g.w, 12, 2.2)[..., None]
    bg = bg + stars(g.h, g.w, 0.00016, 31, ('#e8e8e8', '#ffe8c0'), 0) * 0.9
    lay = effects(g, dict(engine=('#3a9cff', '#f0fbff'), beam='#7dffa0', length=0.75, power=0.85))
    img = light_fx(g, fg, bg, lay, em, 0.7)
    # tilt shift: sharp only across the middle, the sign of a small thing photographed close
    y = np.linspace(0, 1, g.h, dtype=F)[:, None] * np.ones((1, g.w), F)
    k1 = smooth(0.13, 0.30, np.abs(y - 0.53))
    k2 = smooth(0.28, 0.47, np.abs(y - 0.53))
    img = mix(img, blur(img, 3.2 * g.px), k1)
    img = mix(img, blur(img, 9 * g.px), k2)
    img = vignette(sat(img, 1.12), 0.42)
    return ('srgb', grain(srgb(img), 0.012))


# ================================================================ 8 claymation
@look('clay', 'soft')
def clay(g):
    t = base_table(hull='#e8d8b8', hull2='#6fa8b8', accent='#e96b3c', dark='#4a4668', metal='#a8b0bc', glass='#2a6c8c',
                   container='#6cae5a', ehull='#8a4a78', eaccent='#d83c50', station='#d8cce0', sdark='#7a6c98',
                   rock='#a0705a', solar='#3a5cac', gold='#eab040', planet='#5a88b0', window='#ffd880')
    alb = g.table(t, '#888888')
    alb = put(alb, g.m('hazard'), lin('#f0bc30'))
    alb = rock_vary(g, alb, '#b88266', '#8a5a50', 0.35)
    alb = put(alb, g.m('planet'), planet_land(g, '#3a78a8', '#7aa858', '#ece6dc'))
    alb = alb * (1 + (g.noise(1.6, 3, 2) - 0.5) * 0.13)[..., None]
    # thumb prints and tool marks bend the normal
    e = 0.04
    p = g.opos

    def bump(q):
        return fbm(q[..., 0] * 2.4, q[..., 1] * 2.4, q[..., 2] * 2.4, 3, 77) + 0.30 * fbm(q[..., 0] * 11, q[..., 1] * 11,
                                                                                        q[..., 2] * 11, 2, 78)
    b0 = bump(p)
    grad = np.stack([bump(p + np.array(d, F) * e) - b0 for d in ((1, 0, 0), (0, 1, 0), (0, 0, 1))], -1) / e
    n = g.n - grad * 0.16
    n = n / np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-6)
    ndl = (n * g.L).sum(-1)
    soft = blur(g.shadow, 5 * g.px)
    wrap = np.clip((ndl + 0.45) / 1.45, 0, 1) * (0.3 + 0.7 * soft)
    sun = lin('#fff0dc') * 2.3
    amb = mix(lin('#4a3048'), lin('#9cb0d8'), n[..., 2] * 0.5 + 0.5) * 0.72
    occ = np.power(g.ao, 1.1) * (0.5 + 0.5 * g.cav)
    fg = alb * (sun * (wrap ** 1.5)[..., None] + amb * occ[..., None])
    fg += alb * lin('#ff6040') * (np.clip(1 - np.abs(ndl - 0.05) * 2.6, 0, 1) * 0.35 * occ)[..., None]
    spec = np.clip((n * (g.L + g.v) / 1.88).sum(-1), 0, 1) ** 22
    fg += lin('#fff6ec') * (spec * soft * np.where(g.m('glass'), 0.9, 0.11))[..., None]
    em = emissive(g, t, 0.7)
    fg = fg + em
    bg = gradient(g.h, g.w, '#101a3a', '#2a1c40')
    x, y = grid(g.h, g.w)
    lumps = fbm(x / (46 * g.px), y / (46 * g.px), octaves=3, seed=70)
    lit = (lumps - shift(lumps, 5 * g.px, 5 * g.px)) * 4.0
    bg = bg * (1 + lit + (lumps - 0.5) * 0.6)[..., None]
    rnd = np.random.default_rng(4)
    for _ in range(60):
        q = np.array([rnd.uniform(0, g.w), rnd.uniform(0, g.h)], F)
        r = rnd.uniform(2.5, 6.5) * g.px

        def ball(x_, y_, q=q, r=r):
            d = np.hypot(x_ - q[0], y_ - q[1])
            sh = np.clip(1 - ((x_ - q[0]) + (y_ - q[1])) / (r * 2.2), 0.35, 1.3)
            return (lin('#f4e4bc') - lin('#1a1a40'))[None, None, :] * (smooth(r, r - 1.5, d) * sh)[..., None]
        stamp(bg, q[0], q[1], q[0], q[1], r + 2, ball)
    lay = effects(g, dict(engine=('#40a8ff', '#fff8e0'), enemy=('#ff6a20', '#ffe080'), beam='#80ff60', hard=True,
                          length=0.72, sparks='#ffe080'))
    a, c = flat_fx(lay)
    fg_all = over(g, fg, bg)
    wob = fbm(x / (9 * g.px), y / (9 * g.px), octaves=3, seed=4)
    fxcol = c * (0.75 + 0.55 * wob)[..., None]
    img = mix(fg_all, fxcol, a)
    img = img + bloom(c * a[..., None], 0.35, sizes=(8 * g.px, 26 * g.px, 60 * g.px))
    img = vignette(tone(img), 0.3)
    return ('srgb', grain(srgb(img), 0.014))


# ================================================================ 9 working steel
@look('steel')
def steel(g):
    t = base_table(hull='#6c7078', hull2='#4a505c', accent='#9a5a22', dark='#1e2127', metal='#8f96a0', glass='#08131c',
                   container='#2f4f4c', ehull='#33262a', eaccent='#7a1c1e', station='#777a82', sdark='#2e323c',
                   rock='#4e453e', solar='#101c40', gold='#b08030', decal='#c8c4b8', hazard='#c89018')
    alb = g.table(t, '#888888')
    alb = rock_vary(g, alb, '#6b5d50', '#241f1f', 0.8)
    alb = hazard(g, alb, '#c89018', '#16161a')
    alb = put(alb, g.m('planet'), planet_colour(g, [(0, '#16233c'), (0.3, '#3a4a66'), (0.45, '#8c7a6c'), (0.6, '#5a4038'),
                                                      (0.82, '#22304c'), (1, '#16233c')], warp=2.1))
    line, rnd = g.panels(0.72, 0.014)
    line2, rnd2 = g.panels(1.9, 0.022, 8)
    alb = alb * (1 + (rnd - 0.5) * 0.34 + (rnd2 - 0.5) * 0.18)[..., None]
    streak = fbm(g.opos[..., 0] * 0.9, g.opos[..., 1] * 7.0, g.opos[..., 2] * 2.0, 5, 15)
    grime = np.clip((1 - g.cav) * 1.3 + smooth(0.52, 0.72, streak) * 0.55 + smooth(0.55, 0.75, g.noise(0.7, 5, 16)) * 0.4, 0, 1)
    paint_mask = g.m('hull', 'hull2', 'accent', 'container', 'station', 'ehull', 'eaccent', 'sdark', 'dark', 'hazard')
    alb = mix(alb, lin('#15110e'), grime * 0.6 * paint_mask)
    wear = smooth(0.05, 0.3, g.edge * (g.noise(3.4, 4, 17) + 0.25)) * paint_mask
    alb = mix(alb, lin('#c6c8cc'), wear * 0.85)
    alb = alb * (1 - np.maximum(line, line2) * 0.7)[..., None]
    metal = np.where(g.m('metal', 'gold', 'dark'), 0.9, 0.15).astype(F)
    metal = np.maximum(metal, wear * 0.9) * (~g.m('rock', 'planet', 'glass'))
    rough = np.clip(0.34 + (rnd - 0.5) * 0.3 + grime * 0.35 - wear * 0.14, 0.12, 0.95)
    rough = np.where(g.m('glass'), 0.06, np.where(g.m('rock', 'planet'), 0.88, rough)).astype(F)
    env = dict(boxes=[((-0.5, 0.55, 0.65), '#fff0dc', 0.22, 2.2), ((0.8, 0.45, 0.4), '#3ec8d8', 0.45, 1.0),
                      ((0.6, -0.75, 0.35), '#d8682c', 0.3, 1.1)], sky='#2a3a58', side='#141a2a', ground='#05060a')
    fg = pbr(g, alb, metal, rough, sun=('#ffe4c0', 3.4), sky=('#5878a8', '#1a1418', 0.62), env=env,
             rim=[((0.85, -0.45, 0.28), '#ff8a48', 3, 1.3), ((0.3, 0.9, 0.2), '#48c0ff', 3, 0.9)], ao_power=1.3)
    em = emissive(g, t, 1.1)
    # small running lights along the seams, the scale cue of a big machine
    tiny = (line2 > 0.5) & (g.noise(3.0, 2, 90) > 0.74) & g.m('station', 'sdark')
    em = em + lin('#ffd090') * (tiny * 2.0)[..., None]
    fg = fg + em
    bg = space(g, '#04060b', [('#17405c', 0.78, 0.14, 0.55, 0.8), ('#5c2c20', 0.22, 0.95, 0.5, 0.55),
                              ('#20284e', 0.4, 0.4, 0.7, 0.4)], seed=81, star=0.9, dust=0.85)
    lay = effects(g, dict(engine=('#2474ff', '#d8f0ff'), beam='#38f0b0'))
    img = light_fx(g, fg, bg + atmosphere(g, '#5a9cff', 0.9), lay, em, 1.0, 1.05)
    img = sat(img, 1.05)
    return vignette(img, 0.36)


# ================================================================ 10 nasa-punk
@look('nasa')
def nasa(g):
    t = base_table(hull='#e6e4de', hull2='#c9c8c2', accent='#ee6a1c', dark='#1c1e22', metal='#a9aeb4', glass='#0a1a2c',
                   container='#d9d6cc', ehull='#2a2c30', eaccent='#e2b41a', station='#dedcd4', sdark='#54585e',
                   rock='#8a847c', solar='#14245a', gold='#e8a82c', decal='#17181c', hazard='#ee6a1c', eglow='#ff7a30')
    alb = g.table(t, '#888888')
    alb = rock_vary(g, alb, '#a59e94', '#56504a', 1.0)
    alb = hazard(g, alb, '#ee6a1c', '#e6e4de')
    alb = put(alb, g.m('planet'), planet_land(g, '#14386e', '#7c6a48', '#eef2f4'))
    line, rnd = g.panels(0.34, 0.010)
    quilt = g.m('hull', 'hull2', 'station', 'container')
    alb = alb * (1 + (rnd - 0.5) * 0.13 * quilt - line * 0.45)[..., None]
    x, y = g.opos[..., 0], g.opos[..., 1]
    alb = put(alb, g.m('hull') & (g.obj == 1) & (x > 2.0) & (x < 2.3), lin('#ee6a1c'))
    alb = put(alb, g.m('hull2') & (g.obj == 1) & (x < -2.35) & (x > -2.6), lin('#17181c'))
    # tiny stencils: blocks of text too small to read, which is what sells the size
    cell_x, cell_y = np.floor(x * 14), np.floor(y * 7)
    blocks = (fbm(cell_x * 0.53, cell_y * 1.3, octaves=1, seed=5) > 0.6) & (np.mod(np.floor(y * 1.6), 3) == 0) \
        & (np.mod(np.floor(x * 1.1), 3) == 0) & (np.mod(y * 7, 1) < 0.6)
    alb = put(alb, blocks & g.m('hull', 'accent', 'station') & (g.n[..., 2] > 0.8), lin('#3a3c42'))
    alb = alb * (1 - smooth(0.5, 0.75, g.noise(0.9, 5, 21)) * 0.16)[..., None]
    # crumpled gold foil
    fo = g.m('gold', 'container') & ~((g.mat == ID['container']) & (g.noise(0.8, 1, 33) > 0.5))
    alb = put(alb, fo, lin('#e0a028'))
    cr = g.opos * 7.0
    bumpn = np.stack([fbm(cr[..., 0] + k, cr[..., 1] - k, cr[..., 2], 2, 50 + k) - 0.5 for k in range(3)], -1)
    n0 = g.n
    n1 = n0 + bumpn * np.where(fo, 1.1, 0.0)[..., None]
    g.n = (n1 / np.maximum(np.linalg.norm(n1, axis=-1, keepdims=True), 1e-6)).astype(F)
    g.ndl = np.einsum('ijk,k->ij', g.n, g.L)
    metal = np.where(fo | g.m('metal'), 0.95, 0.0).astype(F)
    rough = np.where(g.m('glass'), 0.05, np.where(fo, 0.26, np.where(g.m('rock', 'planet'), 0.9, 0.55))).astype(F)
    env = dict(boxes=[((-0.55, 0.5, 0.65), '#ffffff', 0.12, 3.0), ((0.4, -0.8, 0.45), '#4a86e8', 0.6, 1.1)],
               sky='#20242c', side='#0c0e14', ground='#000000')
    fg = pbr(g, alb, metal, rough, sun=('#fff6ea', 3.5), sky=('#6a7280', '#223a68', 0.5), env=env,
             rim=[((0.55, -0.8, 0.25), '#4a90ff', 3, 0.85)], ao_power=1.35)
    em = emissive(g, t)
    fg = fg + em
    g.n = n0
    bg = space(g, '#010203', [('#101828', 0.7, 0.2, 0.6, 0.6)], seed=91, star=0.75, dust=0.8, glints=3,
               tint=('#dce8ff', '#fff0dc'))
    lay = effects(g, dict(engine=('#5aa0ff', '#ffffff'), beam='#ff4a30', bolt='#ffb020', length=0.85))
    img = light_fx(g, fg, bg + atmosphere(g, '#4aa8ff', 1.5, 12), lay, em, 0.75)
    return vignette(img, 0.25)


# ================================================================ 11 eclipse
@look('eclipse')
def eclipse(g):
    t = base_table(hull='#565a66', hull2='#444a5a', accent='#8a4a26', dark='#14161e', metal='#8a8e9a', glass='#0a1420',
                   container='#2a4448', ehull='#2a1c24', eaccent='#6a1a22', station='#50525e', sdark='#24262f',
                   rock='#3a3036', solar='#0a1230', gold='#9a6a28', planet='#1a2038', glow='#8ff0ff', window='#ffc060')
    alb = g.table(t, '#888888')
    alb = rock_vary(g, alb, '#4a3c3e', '#1c1620', 0.6)
    alb = put(alb, g.m('planet'), planet_colour(g, [(0, '#0c1024'), (0.4, '#232a48'), (0.6, '#3a2c40'), (1, '#0c1024')],
                                                  warp=1.8))
    line, rnd = g.panels(0.7, 0.016)
    alb = alb * (1 + (rnd - 0.5) * 0.3 - line * 0.55)[..., None]
    occ = g.ao * (0.4 + 0.6 * g.cav)
    fg = alb * (mix(lin('#0c0a18'), lin('#3a5a90'), g.n[..., 2] * 0.5 + 0.5) * 0.9) * occ[..., None]
    fill = np.clip(g.n @ np.array([-0.6, -0.35, 0.72], F), 0, 1)
    fg += alb * lin('#3a70c0') * (fill * 0.55 * occ)[..., None]
    sun_dir = np.array([0.66, 0.70, 0.27], F)
    sun_dir /= np.linalg.norm(sun_dir)
    facing = np.clip(g.n @ sun_dir, 0, 1)
    nv = np.clip((g.n * g.v).sum(-1), 0, 1)
    fg += (alb * 2.4 + 0.08) * lin('#ff9a3c') * (facing ** 1.3 * (0.35 + (1 - nv) * 2.6) * occ * 1.9)[..., None]
    # the back-light edge: where the shape ends toward the sun
    sm = (g.solid & (g.mat != ID['planet'])).astype(F)
    k = max(2, int(round(3 * g.px)))
    edge_s = np.clip(sm - shift(sm, -k * 1.3, k), 0, 1)
    step = np.clip((shift(g.depth, -k * 1.3, k) - g.depth - 0.25) * 2, 0, 1) * sm
    edge_s = np.maximum(edge_s, step)
    fg += lin('#ffd290') * (edge_s * 2.6)[..., None] + lin('#ff7a20') * (blur(edge_s, 3 * g.px) * sm * 1.6)[..., None]
    fg += lin('#ffb060') * (smooth(0.12, 0.5, g.edge) * facing * 0.8)[..., None]
    pm = g.mat == ID['planet']
    cres = ((1 - nv) ** 2.6) * smooth(0.1, 0.9, facing + 0.25) * pm
    fg += lin('#ff8a3a') * (cres * 3.0)[..., None]
    em = emissive(g, t, 1.1, 1.3)
    fg = fg + em
    x, y = grid(g.h, g.w)
    sun_p = np.array([g.w * 0.93, -g.h * 0.06], F)
    d = np.hypot(x - sun_p[0], y - sun_p[1]) / g.h
    sky = ramp(np.clip(d / 1.7, 0, 1), [(0, '#fff0c8'), (0.09, '#ffb040'), (0.22, '#b8462c'), (0.42, '#4a1c3e'),
                                         (0.68, '#141436'), (1, '#05060e')])
    haze = nebula(g.h, g.w, '#000000', [('#ff8030', 0.85, 0.15, 0.45, 0.5), ('#7030a0', 0.35, 0.25, 0.5, 0.25)], seed=101,
                  dust=0.3)
    ang = np.arctan2(y - sun_p[1], x - sun_p[0])
    rays = smooth(0.45, 0.8, fbm(ang * 16, np.zeros_like(ang), octaves=3, seed=5)) * np.exp(-d * 1.15)
    bg = sky + haze * 0.7 + stars(g.h, g.w, 0.0006, 44, glints=5, size=g.px) * smooth(0.35, 0.9, d)[..., None]
    img = over(g, fg, bg + atmosphere(g, '#ff7040', 0.9, 20))
    occl = 1 - blur(g.solid.astype(F), 6 * g.px)
    img = img + lin('#ffb860') * (rays * (0.22 * occl + 0.05))[..., None]
    lay = effects(g, dict(engine=('#20b0ff', '#e8ffff'), beam='#60ffd8'))
    img = img + lay + bloom(lay + em * g.solid[..., None] + np.clip(img - 0.7, 0, None) * 0.9, 0.85,
                            sizes=(7 * g.px, 26 * g.px, 80 * g.px))
    return vignette(tone(img), 0.3)


# ================================================================ 12 gradient low poly
@look('gradient', 'low')
def gradient_poly(g):
    t = base_table(hull='#efe3d0', hull2='#8d9fc9', accent='#ee7b4e', dark='#3a3a68', metal='#aab6d8', glass='#23a6b8',
                   container='#3bb59a', ehull='#8b3b66', eaccent='#f0506a', station='#d8d0e8', sdark='#6a5f9c',
                   rock='#b37a6e', solar='#3553a8', gold='#f0b450', planet='#4a7ab8', window='#ffd27a')
    alb = g.table(t, '#888888')
    alb = put(alb, g.m('hazard'), lin('#f4bf3a'))
    alb = put(alb, g.m('planet'), planet_colour(g, [(0, '#2a2f78'), (0.33, '#3b6fb0'), (0.55, '#5fc0b8'), (0.72, '#7a5fa8'),
                                                      (1, '#2a2f78')], warp=0.9))
    # each colour is a ramp: warm and light at the top and front, cool and deep below
    z = np.where(g.mat == ID['rock'], smooth(-2.5, 2.6, g.pos[..., 2]), smooth(-0.6, 2.0, g.opos[..., 2]))
    along = smooth(-4.5, 5.5, g.opos[..., 0] * 0.55 - g.opos[..., 1] * 0.45)
    k = np.clip(z * 0.55 + along * 0.6, 0, 1) * (g.mat != ID['planet']) + 0.5 * (g.mat == ID['planet'])
    alb = alb * mix(np.broadcast_to(np.array([0.50, 0.46, 0.90], F), alb.shape), np.broadcast_to(np.array([1.22, 1.10, 0.92], F), alb.shape), k)
    soft = blur(g.shadow, 2 * g.px)
    ndl = np.clip(g.ndl, 0, 1) * soft
    occ = np.power(g.ao, 1.0)
    fg = alb * (lin('#fff0da') * 1.3 * ndl[..., None] + mix(lin('#3a2a68'), lin('#8fb4e8'), g.n[..., 2] * 0.5 + 0.5) * 0.78
                * (0.3 + 0.7 * occ)[..., None])
    rim = smooth(0.25, 0.9, 1 - (g.n * g.v).sum(-1)) * np.clip(g.n @ np.array([0.7, -0.65, 0.2], F), 0, 1)
    fg += lin('#ff9ad0') * (rim * 0.55 * occ)[..., None]
    fg += lin('#ffffff') * (smooth(0.2, 0.7, g.edge) * np.clip(g.ndl, 0, 1) * 0.16)[..., None]
    em = emissive(g, t)
    fg = fg + em
    fog = lin('#1c2a5c')
    far = smooth(54, 92, g.depth)[..., None]
    fg = mix(fg, fog, far * 0.55)
    bg = gradient(g.h, g.w, '#14204a', '#3a1e58', mid='#1c2a5e')
    x, y = grid(g.h, g.w)
    rnd = np.random.default_rng(6)
    for cx, cy, col, count in ((0.8, 0.14, '#1f4a70', 26), (0.12, 0.86, '#532a6c', 24), (0.5, 0.55, '#243468', 14)):
        for _ in range(count):
            p = np.array([rnd.normal(cx, 0.13) * g.w, rnd.normal(cy, 0.11) * g.h], F)
            r = rnd.uniform(18, 75) * g.px
            a0 = rnd.uniform(0, 6.3)
            inside = np.ones((g.h, g.w), bool)
            for k_ in range(3):
                a = a0 + k_ * 2.0944 + rnd.uniform(-0.3, 0.3)
                inside &= ((x - p[0]) * np.cos(a) + (y - p[1]) * np.sin(a)) < r * 0.5
            bg = mix(bg, lin(col), inside * rnd.uniform(0.18, 0.45))
    for _ in range(80):
        p = np.array([rnd.uniform(0, g.w), rnd.uniform(0, g.h)], F)
        diamond(bg, p, rnd.uniform(1.8, 5.2) * g.px, ['#cfe0ff', '#ffd8b0'][rnd.integers(2)], rnd.uniform(0.25, 0.9))
    lay = effects(g, dict(engine=('#22c0e8', '#ffffff'), enemy=('#ff5070', '#ffe0c0'), beam='#70ffc0', hard=True))
    img = light_fx(g, fg, bg + atmosphere(g, '#7ae0ff', 0.9, 22), lay * 0.9, em, 0.8)
    return vignette(img, 0.22)


# ================================================================ 13 nebula cinematic
@look('cinematic')
def cinematic(g):
    t = base_table(hull='#8a909c', hull2='#5c6678', accent='#c4661c', dark='#20242e', metal='#a8b0c0', glass='#061a28',
                   container='#2a6064', ehull='#3c2830', eaccent='#a02430', station='#8a8c9a', sdark='#383c50',
                   rock='#5a4a48', solar='#14245c', gold='#c89038', decal='#d8d4c8')
    alb = g.table(t, '#888888')
    alb = rock_vary(g, alb, '#7a6258', '#2c2428', 0.7)
    alb = hazard(g, alb, '#d89c18', '#17171c')
    alb = put(alb, g.m('planet'), planet_colour(g, [(0, '#0c2c44'), (0.3, '#1e6a78'), (0.46, '#b0a888'), (0.58, '#c86838'),
                                                      (0.8, '#3a2450'), (1, '#0c2c44')], warp=2.4))
    line, rnd = g.panels(0.55, 0.015)
    alb = alb * (1 + (rnd - 0.5) * 0.26 - line * 0.6)[..., None]
    alb = alb * (1 - smooth(0.5, 0.75, g.noise(0.8, 5, 16)) * 0.35)[..., None]
    wear = smooth(0.08, 0.4, g.edge * (g.noise(3.0, 4, 17) + 0.2)) * (~g.m('rock', 'planet', 'glass'))
    alb = mix(alb, lin('#dfe2e8'), wear * 0.6)
    metal = np.maximum(np.where(g.m('metal', 'gold', 'dark'), 0.9, 0.35), wear) * (~g.m('rock', 'planet', 'glass'))
    rough = np.where(g.m('glass'), 0.05, np.where(g.m('rock', 'planet'), 0.82, 0.30 + (rnd - 0.5) * 0.24)).astype(F)
    env = dict(boxes=[((-0.55, 0.55, 0.6), '#fff2e0', 0.2, 2.4), ((0.85, 0.35, 0.35), '#18d8e8', 0.42, 1.9),
                      ((0.25, -0.9, 0.35), '#ff5aa0', 0.38, 1.4)], sky='#2a4874', side='#1a2246', ground='#0a0614')
    fg = pbr(g, alb, metal.astype(F), rough, sun=('#ffe0b8', 3.1), sky=('#3a9ab8', '#4a1a48', 0.95), env=env,
             rim=[((0.92, 0.2, 0.2), '#20e8ff', 2.6, 2.0), ((0.15, -0.96, 0.2), '#ff3890', 2.6, 1.5)], ao_power=1.2)
    em = emissive(g, t, 1.3, 1.2)
    fg = fg + em
    bg = space(g, '#060a1a', [('#0f8a98', 0.80, 0.16, 0.5, 1.35), ('#b02878', 0.30, 0.98, 0.45, 0.95),
                              ('#e07828', 0.62, 0.02, 0.28, 0.9), ('#282c90', 0.2, 0.3, 0.6, 0.75)], seed=111, star=1.2,
               dust=0.8, glints=14)
    lay = effects(g, dict(engine=('#1c9cff', '#f0ffff'), beam='#30ffc8', length=1.15))
    img = light_fx(g, fg, bg + atmosphere(g, '#40e0ff', 1.4, 20), lay, em, 1.25, 1.02)
    flare = np.zeros_like(img)
    for i, p in enumerate(g.pts('engine')):
        for j, (ln, wd) in enumerate(((3.2, 0.02), (1.4, 0.035))):
            d = np.array([g.unit * ln, 0], F)
            beam(flare, p - d, p + d, g.unit * wd, '#2a70ff', '#a0d0ff', 0.16)
    hit = g.pts('hit')[0]
    beam(flare, hit - np.array([g.unit * 3.5, 0], F), hit + np.array([g.unit * 3.5, 0], F), g.unit * 0.02, '#30ffc8',
         '#d0fff0', 0.22)
    img = tone(img + flare)
    # dust near the camera drifting past
    near = np.zeros_like(img)
    rn = np.random.default_rng(9)
    for _ in range(90):
        halo(near, np.array([rn.uniform(0, g.w), rn.uniform(0, g.h)], F), rn.uniform(1.0, 2.8) * g.px, '#bfe8ff',
             rn.uniform(0.1, 0.6))
    return vignette(sat(img + near, 1.08), 0.34)


# ================================================================ 14 holo table
@look('holo', 'low')
def holo(g):
    cyan, amber, red = lin('#35d6ff'), lin('#ffb23d'), lin('#ff4a5c')
    col = np.zeros((g.h, g.w, 3), F) + cyan
    col = put(col, g.obj == 2, red)
    col = put(col, g.m('ore') | (g.obj == 3), amber)
    col = put(col, g.obj == 6, lin('#1a7ab0'))
    nv = np.clip((g.n * g.v).sum(-1), 0, 1)
    x, y = grid(g.h, g.w)
    px = g.px
    lines = g.outline(0.35, 0.18, True)
    lines = dilate(lines, max(1, int(round(0.8 * px)))) * np.where(g.obj == 6, 0.25, 1.0) * np.where((g.obj == 4) | (g.obj == 5), 0.75, 1.0)
    fill = 0.055 + (1 - nv) ** 1.6 * 0.5 + np.clip(g.ndl, 0, 1) * g.shadow * 0.13 + np.where(g.m('accent', 'eaccent', 'hazard'), 0.14, 0)
    fill *= (0.55 + 0.45 * g.ao)
    contour = (np.mod(g.pos[..., 2] / 0.34, 1.0) < 0.07) & np.isin(g.obj, (4, 5))
    lat = (((np.mod(g.opos[..., 2] / 2.4, 1.0) < 0.025) | (np.mod(np.arctan2(g.opos[..., 1], g.opos[..., 0]) * 9 / np.pi, 1.0) < 0.025)) & (g.obj == 6))
    fg = col * (fill * np.where(g.obj == 6, 0.35, 1.0))[..., None] + col * (lines * 0.95)[..., None] \
        + col * (contour * 0.35 + lat * 0.45)[..., None]
    fg = put(fg, g.m('glow', 'eglow', 'lamp', 'window'), col * 1.6)
    bg = gradient(g.h, g.w, '#03101a', '#041620')
    bg += lin('#0a4a66') * (np.exp(-(((x / g.w - 0.45) * 1.6) ** 2 + ((y / g.h - 0.55) * 2.0) ** 2) * 2.2) * 0.45)[..., None]
    # the table's grid, in the same perspective as the play plane
    org = g.pts('collector')[0]
    u = g.unit
    gx = (x - g.w * 0.5) / (u * (1 + (y / g.h - 0.5) * 0.14))
    gy = (y - g.h * 0.5) / (u * 0.906 * (1 + (y / g.h - 0.5) * 0.14))
    w = 1.2 * px / u
    minor = (np.abs(gx / 2 - np.round(gx / 2)) < w / 2) | (np.abs(gy / 2 - np.round(gy / 2)) < w / 2)
    major = (np.abs(gx / 10 - np.round(gx / 10)) < w / 7) | (np.abs(gy / 10 - np.round(gy / 10)) < w / 7)
    bg += lin('#1c7ca0') * (minor * 0.11 + major * 0.3)[..., None]
    me = (g.pts('engine')[0] + g.pts('engine')[1] + org) / 3
    d = np.hypot(x - me[0], (y - me[1]) / 0.906)
    ang = np.arctan2(y - me[1], x - me[0])
    for r, a, dash in ((7.0, 0.55, False), (7.45, 0.3, True), (12.5, 0.2, True)):
        ring_ = np.abs(d - r * u) < 1.3 * px
        if dash:
            ring_ &= np.mod(ang * 36 / np.pi, 1.0) < 0.45
        bg += cyan * (ring_ * a)[..., None]
    img = bg * (1 - (g.solid * 0.55)[..., None]) + fg * g.solid[..., None]
    # outlines hang a little below the shapes: the double image of a projection
    ghost = shift(lines * g.solid, 0, 10 * px)
    img += cyan * (ghost * (~g.solid) * 0.18)[..., None]
    lay = effects(g, dict(engine=('#1c8cd0', '#8fe8ff'), enemy=('#c02838', '#ff9aa0'), beam='#ffb23d', bolt='#ff4a5c',
                          ore='#ffb23d', lamp='#ffffff', sparks='#ffd890', hard=True))
    img = img + lay * 0.8
    # target brackets and a course line
    mark = np.zeros_like(img)
    ec = (g.pts('eengine')[0] + g.pts('eengine')[1] + g.pts('egun')[0] + g.pts('egun')[1]) / 4
    for c, r, col_ in ((ec, u * 3.6, '#ff4a5c'), (g.pts('hit')[0] + np.array([u * 2.2, u * 0.6], F), u * 4.4, '#ffb23d')):
        for sx in (-1, 1):
            for sy in (-1, 1):
                p = c + np.array([sx * r, sy * r * 0.8], F)
                beam(mark, p, p - np.array([sx * r * 0.35, 0], F), 1.4 * px, col_, col_)
                beam(mark, p, p - np.array([0, sy * r * 0.3], F), 1.4 * px, col_, col_)
    img += mark
    img = img + bloom(fg * g.solid[..., None] * 0.55 + lay + mark, 0.7, sizes=(6 * px, 20 * px, 56 * px))
    return vignette(tone(img), 0.35)


# ================================================================ 15 neon vector
@look('neon', 'low')
def neon(g):
    px = g.px
    col = np.zeros((g.h, g.w, 3), F) + lin('#2ff0ff')
    col = put(col, g.m('accent', 'hazard', 'container'), lin('#ff37c8'))
    col = put(col, g.obj == 2, lin('#ff2b4a'))
    col = put(col, g.obj == 3, lin('#8a5cff'))
    col = put(col, np.isin(g.obj, (4, 5)), lin('#8a5cff'))
    col = put(col, g.m('ore', 'gold', 'window'), lin('#ffd21f'))
    col = put(col, g.obj == 6, lin('#ff6a2a'))
    lines = dilate(g.outline(0.3, 0.14, True), max(1, int(round(1.3 * px))))
    x, y = grid(g.h, g.w)
    pm = g.obj == 6
    lat = ((np.mod(g.opos[..., 2] / 1.8, 1.0) < 0.05) | (np.mod(np.arctan2(g.opos[..., 1], g.opos[..., 0]) * 12 / np.pi, 1.0) < 0.04)) & pm
    fg = col * (0.012 + np.clip(g.ndl, 0, 1) * g.shadow * 0.045)[..., None]
    fg = fg + col * (lines * np.where(pm, 0.35, 1.45))[..., None] + col * (lat * 0.45)[..., None]
    fg = put(fg, g.m('glow', 'eglow', 'lamp'), col * 2.4)
    fg = put(fg, g.m('window'), col * 1.6)
    bg = gradient(g.h, g.w, '#07021a', '#10032a', mid='#08021c')
    u = g.unit
    persp = 1 + (y / g.h - 0.5) * 0.35
    gx = (x - g.w * 0.5) / (u * persp)
    gy = (y - g.h * 0.5) / (u * persp ** 2 * 0.9)
    w = 1.3 * px / u
    grid_ = (np.abs(gx / 3 - np.round(gx / 3)) < w / 3) | (np.abs(gy / 3 - np.round(gy / 3)) < w / 3)
    bg += lin('#4a18a8') * (grid_ * 0.55)[..., None]
    bg += stars(g.h, g.w, 0.00035, 71, ('#8ff0ff', '#ff90e0'), 6, px)
    img = over(g, fg, bg)
    lay = effects(g, dict(engine=('#00b8ff', '#ffffff'), enemy=('#ff2b4a', '#ffd0d0'), beam='#3dff8a', bolt='#ff2b4a',
                          ore='#ffd21f', sparks='#ffffff', hard=False, length=1.1))
    img = img + lay + bloom(lines[..., None] * col * g.solid[..., None] * 1.2 + lay, 1.5,
                            sizes=(7 * px, 24 * px, 70 * px))
    return vignette(tone(img), 0.3)


# ================================================================ 16 one bit and amber
@look('onebit')
def onebit(g):
    px = g.px
    k = max(1, int(round(2 * g.w / 1600)))
    line, rnd = g.panels(0.75, 0.02)
    val = g.table(dict(hull=0.80, hull2=0.55, accent=0.95, dark=0.22, metal=0.65, glass=0.12, container=0.62, ehull=0.42,
                       eaccent=0.72, station=0.66, sdark=0.35, rock=0.55, solar=0.25, planet=0.5, decal=0.05, gold=0.8), 0.5)
    val = np.where(g.m('rock'), val * (0.6 + 0.8 * g.noise(0.8, 4, 3)), val)
    val = np.where(g.m('planet'), lum(planet_colour(g, [(0, '#303030'), (0.4, '#a0a0a0'), (0.6, '#e0e0e0'), (1, '#303030')])) * 1.1, val)
    val = np.where(g.m('hazard'), g.stripes(0.24) * 0.95, val)
    light = np.clip(g.ndl, 0, 1) * (0.15 + 0.85 * g.shadow) * 0.95 + 0.06
    light *= 0.3 + 0.7 * g.ao * (0.4 + 0.6 * g.cav)
    v = np.clip(val * light * 1.45, 0, 1) * (1 - line * 0.75)
    v = np.where(g.m('rock', 'planet'), v * 0.85, v)
    ol = g.outline(0.45, 0.5, True)
    y_, x_ = np.mgrid[0:g.h, 0:g.w]
    bayer = np.array([[0, 32, 8, 40, 2, 34, 10, 42], [48, 16, 56, 24, 50, 18, 58, 26], [12, 44, 4, 36, 14, 46, 6, 38],
                      [60, 28, 52, 20, 62, 30, 54, 22], [3, 35, 11, 43, 1, 33, 9, 41], [51, 19, 59, 27, 49, 17, 57, 25],
                      [15, 47, 7, 39, 13, 45, 5, 37], [63, 31, 55, 23, 61, 29, 53, 21]], F) / 64 + 1 / 128
    neb = nebula(g.h, g.w, '#000000', [('#ffffff', 0.78, 0.15, 0.45, 0.6), ('#ffffff', 0.15, 0.9, 0.4, 0.45)], seed=121)[..., 0]
    bgv = np.sqrt(np.clip(neb, 0, 1)) * 0.42
    st = dilate(stars(g.h, g.w, 0.0005, 13, glints=14, size=px * 1.5).max(-1), 1)
    bgv = np.maximum(bgv, smooth(0.05, 0.2, st))
    scene = np.where(g.solid, v, bgv)
    halo_ = dilate(g.solid.astype(F), 3 * k)
    scene = np.where((halo_ > 0.5) & ~g.solid, 0.0, scene)
    scene = np.where(g.solid, np.maximum(scene, dilate(ol, k - 1) if k > 1 else ol), scene)
    lay = effects(g, dict(engine=('#ffffff', '#ffffff'), enemy=('#ffffff', '#ffffff'), beam='#ffffff', bolt='#ffffff',
                          ore='#ffffff', lamp='#ffffff', sparks='#ffffff', pickups=True))
    fxv = np.clip(lay.max(-1), 0, 1.2)
    glow = np.clip(fxv + (g.m('glow', 'eglow', 'lamp', 'window', 'ore') * g.solid), 0, 1)
    low_s = scene[k // 2::k, k // 2::k]
    low_g = glow[k // 2::k, k // 2::k]
    h, w = low_s.shape
    thr = np.tile(bayer, (h // 8 + 1, w // 8 + 1))[:h, :w]
    on = low_s > thr
    amb = (low_g > thr * 0.85 + 0.06)
    ink = np.array([0x0d, 0x10, 0x1a], F) / 255
    paper_ = np.array([0xe6, 0xdf, 0xc8], F) / 255
    orange = np.array([0xff, 0xa8, 0x1e], F) / 255
    out = np.where(on[..., None], paper_, ink)
    out = np.where(amb[..., None], orange, out)
    out = np.repeat(np.repeat(out, k, 0), k, 1)[:g.h, :g.w]
    return ('pixel', out.astype(F))


# ================================================================ 17 retro low res
@look('retro', 'low')
def retro(g):
    k = 6 if g.view == 'wide' else 4
    t = base_table(hull='#b8b0a0', hull2='#6c7890', accent='#c87830', dark='#303040', metal='#9098a8', glass='#205078',
                   container='#408070', ehull='#703048', eaccent='#c03040', station='#a0a0b0', sdark='#484868',
                   rock='#806050', solar='#203880', gold='#d0a040')
    alb = g.table(t, '#888888')
    alb = hazard(g, alb, '#e0b020', '#202028')
    alb = put(alb, g.m('planet'), planet_colour(g, [(0, '#203060'), (0.3, '#306890'), (0.55, '#a89878'), (0.75, '#603858'),
                                                      (1, '#203060')], warp=1.2))
    # low resolution textures: the noise is sampled once per texel
    q = np.floor(g.opos * 5.0) / 5.0
    tex = fbm(q[..., 0] * 2.3, q[..., 1] * 2.3, q[..., 2] * 2.3, 3, 5)
    tex2 = fbm(q[..., 0] * 9.1, q[..., 1] * 9.1, q[..., 2] * 9.1, 1, 6)
    alb = alb * (1 + (tex - 0.5) * 0.7 + (tex2 - 0.5) * 0.45)[..., None]
    seam = ((np.mod(g.opos[..., 0], 1.1) < 0.14) | (np.mod(g.opos[..., 1], 0.95) < 0.12)) & (g.n[..., 2] > 0.7) \
        & g.m('hull', 'hull2', 'accent', 'station', 'ehull')
    alb = alb * np.where(seam, 0.55, 1.0).astype(F)[..., None]
    light = lin('#fff0d8') * 1.7 * np.clip(g.ndl, 0, 1)[..., None] + lin('#38406c') * 1.0
    fg = alb * light * (0.55 + 0.45 * g.ao)[..., None]
    em = emissive(g, t)
    fg = put(fg, em.max(-1) > 0, em)
    fg = mix(fg, lin('#141028'), smooth(56, 90, g.depth) * 0.7)
    bg = space(g, '#08061a', [('#283078', 0.78, 0.16, 0.55, 0.9), ('#601848', 0.16, 0.9, 0.5, 0.7)], seed=131, star=0.8,
               dust=0.4, glints=6)
    img = over(g, fg, bg)
    lay = effects(g, dict(engine=('#2080ff', '#d0f8ff'), enemy=('#ff4020', '#ffd080'), beam='#40ff80', hard=True,
                          length=0.9))
    img = tone(img + lay * 0.95 + bloom(lay, 0.25, sizes=(8 * g.px, 24 * g.px, 40 * g.px)))
    low = img[k // 2::k, k // 2::k]
    h, w = low.shape[:2]
    bayer = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]], F) / 16 - 0.47
    thr = np.tile(bayer, (h // 4 + 1, w // 4 + 1))[:h, :w]
    s = srgb(low)
    s = np.clip(np.floor(s * 31 + 0.5 + thr[..., None] * 1.5) / 31, 0, 1)
    out = np.repeat(np.repeat(s, k, 0), k, 1)[:g.h, :g.w]
    return ('pixel', out.astype(F))


# ================================================================ 18 ink wash
@look('inkwash')
def inkwash(g):
    px = g.px
    x, y = grid(g.h, g.w)
    dx = (fbm(x / (26 * px), y / (26 * px), octaves=4, seed=3) - 0.5) * 9 * px
    dy = (fbm(x / (26 * px), y / (26 * px), octaves=4, seed=4) - 0.5) * 9 * px
    ys = np.clip((y + dy).astype(int), 0, g.h - 1)
    xs = np.clip((x + dx).astype(int), 0, g.w - 1)

    def bend(a):
        return a[ys, xs]
    val = g.table(dict(hull=0.16, hull2=0.42, accent=0.62, dark=0.85, metal=0.3, glass=0.92, container=0.5, ehull=0.82,
                       eaccent=0.55, station=0.22, sdark=0.6, rock=0.48, solar=0.72, planet=0.3, decal=0.95, gold=0.25,
                       hazard=0.5), 0.4)
    wash = fbm(x / (34 * px), y / (34 * px), octaves=5, seed=9)
    dry = fbm(g.opos[..., 0] * 1.1, g.opos[..., 1] * 9, g.opos[..., 2] * 4, 4, 10)
    val = np.where(g.m('rock'), val + (g.noise(0.7, 4, 3) - 0.5) * 0.7, val)
    val = np.where(g.m('planet'), 0.12 + 0.5 * smooth(0.45, 0.75, g.noise(0.12, 5, 40)), val)
    shade = 1 - np.clip(g.ndl, 0, 1) * (0.2 + 0.8 * g.shadow)
    shade = smooth(0.3, 0.75, shade)
    ink = val * 0.62 + shade * 0.45 + (1 - g.ao) * 0.35 + (1 - g.cav) * 0.25
    ink = ink * (0.68 + 0.75 * wash) + (dry - 0.5) * 0.35 * smooth(0.2, 0.6, ink)
    ink = np.where(g.solid, np.clip(ink, 0.02, 0.96), 0.0)
    pm = g.mat == ID['planet']
    nv = np.clip((g.n * g.v).sum(-1), 0, 1)
    ink = np.where(pm, np.clip(ink * 0.6 + smooth(0.55, 0.15, nv) * 0.65 * smooth(0.3, 0.6, dry + 0.15), 0, 0.9), ink)
    ink = bend(ink.astype(F))
    ink = ink * 0.8 + blur(ink, 3 * px) * 0.2
    ol = g.outline(0.45, 0.45, True)
    weight = fbm(x / (40 * px), y / (40 * px), octaves=3, seed=15)
    thick = dilate(g.outline(0.9, 0, False), max(2, int(round(3.4 * px))))
    thin = dilate(ol, max(1, int(round(px))))
    line = np.where(weight > 0.52, thick, thin) * np.where(dry > 0.34, 1.0, 0.45)
    line = bend(line.astype(F))
    # the sky is paper; space is a few loose washes round the edges
    neb = nebula(g.h, g.w, '#000000', [('#ffffff', 0.9, 0.06, 0.34, 1.3), ('#ffffff', 0.04, 0.98, 0.36, 1.2),
                                        ('#ffffff', 0.62, 0.95, 0.22, 0.7)], seed=141, dust=0.1)[..., 0]
    bgink = smooth(0.03, 0.55, neb) * 0.6 * (0.6 + 0.8 * wash)
    edge_w = np.clip(bgink - blur(bgink, 5 * px), 0, 1) * 2.2
    bgink = bgink + edge_w
    ink_all = np.where(bend(g.solid), ink, bgink)
    ink_all = np.maximum(ink_all, line * 0.93)
    ink_all = np.clip(ink_all, 0, 1)
    paper_ = lin('#e9e0cb')
    black = lin('#17151c')
    img = mix(np.zeros((g.h, g.w, 3), F) + paper_, black, ink_all)
    rnd = np.random.default_rng(22)
    spl = np.zeros((g.h, g.w, 3), F)
    for _ in range(130):
        p = np.array([rnd.uniform(0, g.w), rnd.uniform(0, g.h)], F)
        halo(spl, p, rnd.uniform(1.0, 2.8) * px, '#ffffff', 1.2)
    img = mix(img, black, smooth(0.15, 0.7, bend(spl[..., 0])) * ~g.solid * 0.75)

    def tint(mask, colour, a=0.9):
        nonlocal img
        m = bend(mask.astype(F)) * a
        c = lin(colour)
        img = img * (1 - m[..., None]) + (c * (0.55 + 0.45 * (img / paper_))) * m[..., None]
    tint(g.m('eaccent', 'eglow'), '#c2261c', 0.95)
    tint(g.m('accent') & (g.obj == 1), '#c96a2a', 0.75)
    tint(g.m('ore'), '#d99a16', 0.95)
    tint(g.m('glow'), '#2b86a8', 0.95)
    lay = effects(g, dict(engine=('#2b7fa0', '#7fc4d8'), enemy=('#c22a1c', '#e8904a'), beam='#1f9a80', bolt='#c2261c',
                          ore='#d99a16', lamp='#c2261c', sparks='#2a2630', length=1.05))
    a, c = flat_fx(lay, 1.8)
    a = bend(np.maximum(a, dilate(a, max(1, int(2 * px))) * 0.6).astype(F)) * (0.8 + 0.6 * fbm(x / (8 * px), y / (8 * px), octaves=3, seed=30))
    img = mix(img, np.clip(bend(c) * 0.8, 0, 1), np.clip(a, 0, 0.92))
    # the red seal
    sx, sy, s = g.w * 0.945, g.h * 0.89, 34 * px
    seal = (np.abs(x - sx) < s) & (np.abs(y - sy) < s)
    glyph = (np.abs(np.mod((x - sx) / (s * 0.5), 1.0) - 0.5) < 0.17) | (np.abs(np.mod((y - sy) / (s * 0.62), 1.0) - 0.5) < 0.12)
    glyph &= (np.abs(x - sx) < s * 0.7) & (np.abs(y - sy) < s * 0.7)
    img = put(img, seal & ~glyph & (wash > 0.3), lin('#b02a1e'))
    out = srgb(img) * (0.86 + 0.14 * paper(g.h, g.w, 7, 1.6))[..., None]
    return ('srgb', np.clip(out, 0, 1))


# ================================================================ 19 risograph
@look('riso')
def riso(g):
    px = g.px
    x, y = grid(g.h, g.w)
    line, rnd = g.panels(0.95, 0.024)
    lit = np.clip(g.ndl, 0, 1) * (0.2 + 0.8 * g.shadow) * (0.4 + 0.6 * g.ao)
    shade = 1 - smooth(0.12, 0.8, lit)
    blue = g.table(dict(hull=0.0, hull2=0.55, accent=0.0, dark=0.9, metal=0.25, glass=1.0, container=0.7, ehull=0.45,
                        eaccent=0.1, station=0.1, sdark=0.6, rock=0.25, solar=0.95, planet=0.4, decal=1.0), 0.3)
    pink = g.table(dict(hull=0.0, hull2=0.0, accent=0.95, dark=0.35, metal=0.0, glass=0.1, container=0.0, ehull=1.0,
                        eaccent=1.0, station=0.0, sdark=0.3, rock=0.55, solar=0.0, hazard=0.3, planet=0.5, decal=0.0), 0.0)
    yel = g.table(dict(hull=0.14, hull2=0.0, accent=0.9, container=0.75, station=0.1, rock=0.35, hazard=1.0, ore=1.0,
                       gold=1.0, window=1.0, lamp=1.0), 0.0)
    pn = g.noise(0.14, 5, 40)
    pm = g.mat == ID['planet']
    blue = np.where(pm, smooth(0.45, 0.62, pn) * 0.8 + 0.2, blue)
    pink = np.where(pm, smooth(0.55, 0.40, pn) * 0.75, pink)
    blue = np.clip(blue + shade * 0.52 + (1 - g.cav) * 0.25, 0, 1) * g.solid
    blue = np.maximum(blue, line * 0.9)
    pink = np.clip(pink * (0.85 + 0.3 * shade), 0, 1) * g.solid
    yel = yel * g.solid * (1 - 0.3 * shade)
    ol = dilate(g.outline(0.45, 0.5, True), max(1, int(round(1.2 * px))))
    blue = np.maximum(blue, ol)
    neb = nebula(g.h, g.w, '#000000', [('#ffffff', 0.78, 0.15, 0.55, 1.2), ('#ffffff', 0.12, 0.9, 0.48, 1.0),
                                        ('#ffffff', 0.4, 0.45, 0.65, 0.5)], seed=151, dust=0.4)[..., 0]
    neb2 = nebula(g.h, g.w, '#000000', [('#ffffff', 0.66, 0.06, 0.4, 1.2), ('#ffffff', 0.04, 0.6, 0.42, 1.0)], seed=152,
                  dust=0.2)[..., 0]
    empty = ~dilate(g.solid.astype(F), max(2, int(round(3 * px)))).astype(bool)
    blue = np.where(empty, np.clip(0.80 - neb * 0.5, 0, 1), blue)
    pink = np.where(empty, np.clip(smooth(0.05, 0.6, neb2) * 0.85, 0, 1), pink)
    yel = np.where(empty, smooth(0.35, 0.8, neb) * 0.55, yel)
    st = smooth(0.04, 0.15, dilate(stars(g.h, g.w, 0.00035, 19, glints=18, size=px * 1.7).max(-1), 1))
    for plate in (blue, pink):
        plate[empty] *= (1 - st[empty])
    a, c = flat_fx(effects(g, dict(engine=('#00ffff', '#ffffff'), enemy=('#ff00ff', '#ffffff'), beam='#ffff00',
                                   bolt='#ff00ff', ore='#ffff00', lamp='#ff00ff', sparks='#ffff00', hard=True)))
    blue = blue * (1 - a) + np.clip(1 - c[..., 1], 0, 1) * 0.0 * a
    pink = pink * (1 - a) + np.clip(1 - c[..., 1], 0, 1) * a
    yel = yel * (1 - a) + np.clip(1 - c[..., 2], 0, 1) * a
    blue = np.where((a > 0.5) & (c[..., 0] < 0.5) & (c[..., 2] > 0.6), 0.55, blue)

    def screen(plate, angle, cell):
        ca, sa = np.cos(angle), np.sin(angle)
        u, v = (x * ca + y * sa) / cell, (-x * sa + y * ca) / cell
        d = np.hypot(u - np.floor(u) - 0.5, v - np.floor(v) - 0.5)
        r = np.sqrt(np.clip(plate, 0, 1)) * 0.74
        return np.clip((r - d) * cell + 0.5, 0, 1).astype(F)
    paper_ = np.array([0xf1, 0xe9, 0xd8], F) / 255
    out = np.zeros((g.h, g.w, 3), F) + paper_
    for plate, ink, angle, off in ((yel, '#ffd61f', 0.0, (3, -2)), (pink, '#ff4f8b', 1.31, (-3, 1)), (blue, '#1f2f7a', 0.26, (0, 0))):
        cov = screen(plate, angle, 5.6 * px)
        cov = shift(cov, off[0] * px, off[1] * px)
        tex = 0.82 + 0.3 * fbm(x / (3.2 * px), y / (3.2 * px), octaves=3, seed=int(angle * 100) + 5)
        cov = np.clip(cov * tex, 0, 1)
        col = np.array([int(ink[i:i + 2], 16) / 255 for i in (1, 3, 5)], F)
        out = out * (1 - cov[..., None] * (1 - col))
    out = out * (0.92 + 0.08 * paper(g.h, g.w, 9, 1.4))[..., None]
    return ('srgb', np.clip(out, 0, 1))


# ================================================================ 20 paper cut-out
@look('papercut', 'flat')
def papercut(g):
    px = g.px
    x, y = grid(g.h, g.w)
    t = base_table(hull='#efe6d2', hull2='#7fa6b8', accent='#e8743b', dark='#2e3556', metal='#b4c0cc', glass='#2a6a86',
                   container='#4e9a7c', ehull='#7c2f52', eaccent='#d8404f', station='#d9d2e4', sdark='#645c8a',
                   rock='#a8705c', solar='#34508e', gold='#e8ae3c', planet='#4d7ea8', decal='#2e3556', glow='#bdf4ff',
                   lamp='#ff6a50', window='#ffd47a', eglow='#ff9a40', ore='#f6b32b')
    alb = g.table(t, '#888888')
    alb = put(alb, g.m('hazard'), mix(lin('#2e3556'), lin('#f2b832'), g.stripes(0.3).astype(F)))
    zr = g.pos[..., 2]
    alb = put(alb, g.m('rock'), ramp(np.clip((zr + 2) / 3.6, 0, 1), [(0, '#5a3648'), (0.3, '#7c4a4e'), (0.55, '#a46a56'), (0.8, '#c48c66'), (1, '#dcae80')]))
    # rocks as stacked sheets: one colour per height step
    step = np.floor(zr / 0.33)
    alb = put(alb, g.m('rock'), ramp(np.clip((step + 6) / 11, 0, 1), [(0, '#4c2c42'), (0.35, '#7c4650'), (0.65, '#b0705a'), (1, '#e2b284')]))
    pm = g.mat == ID['planet']
    px_, py_ = g.opos[..., 0], g.opos[..., 1]
    wav = g.opos[..., 1] * 0.22 + np.sin(g.opos[..., 0] * 0.33) * 0.35
    band = np.mod(np.floor(wav), 4).astype(int)
    pcols = np.array([lin(c) for c in ('#2f5f8e', '#4f8fae', '#e9c794', '#b0586a')])
    alb = put(alb, pm, pcols[band])
    # light: two flat tones per sheet and a soft shadow where a higher sheet overhangs
    hgt = np.where(g.solid, g.pos[..., 2], -9.0).astype(F)
    hgt = np.where(pm, -8.0, hgt)
    hgt = np.where(g.m('rock'), (step + 0.5) * 0.33, hgt).astype(F)
    sh = np.zeros_like(hgt)
    for d, wgt in ((5, 0.35), (10, 0.3), (18, 0.2), (30, 0.15)):
        other = shift(hgt, d * px, d * px * 1.15)
        sh += wgt * smooth(0.06, 0.28, other - hgt)
    sh = blur(sh, 2.5 * px)
    tone_ = np.where(g.ndl > 0.45, 1.06, 0.84).astype(F)
    fg = alb * tone_[..., None] * (0.88 + 0.12 * g.ao)[..., None]
    band_line = pm & (band != shift(band, 0, 3 * px))
    fg = put(fg, band_line, fg * 1.35)
    cut = g.outline(0.14, 0, True)
    cut = np.maximum(cut, ((np.abs(shift(hgt, -2 * px, -2 * px) - hgt) > 0.1) & g.solid).astype(F))
    lite = np.clip((hgt - shift(hgt, -2 * px, -2 * px)) * 6, 0, 1) * g.solid
    fg = mix(fg, np.minimum(fg * 1.5 + 0.12, 1), lite * 0.7)
    dk = np.clip((hgt - shift(hgt, 2 * px, 2 * px)) * 6, 0, 1) * g.solid
    fg = fg * (1 - dk * 0.35)[..., None]
    # the sky: torn sheets one behind another, each shading the next
    bg = np.zeros((g.h, g.w, 3), F) + lin('#141a3c')
    sheets = (('#1c2650', 0.16, 61), ('#25376a', 0.30, 62), ('#3a3170', 0.43, 63), ('#5a3470', 0.55, 64))
    corner_a = np.hypot((x / g.w - 0.88) * 1.5, y / g.h - 0.02)
    corner_b = np.hypot((x / g.w - 0.06) * 1.5, y / g.h - 1.02)
    torn = fbm(x / (210 * px), y / (210 * px), octaves=3, seed=65, gain=0.45) - 0.5
    for i, (col, thr, seed) in enumerate(sheets):
        r = 0.86 - i * 0.17
        m = ((np.minimum(corner_a, corner_b * 1.1) + torn * 0.7 + (fbm(x / (9 * px), y / (9 * px), octaves=2, seed=seed) - 0.5) * 0.02) < r).astype(F)
        drop = blur(shift(m, 7 * px, 9 * px), 6 * px)
        bg = bg * (1 - (drop * (1 - m)) * 0.45)[..., None]
        bg = mix(bg, lin(col), m)
    rn = np.random.default_rng(15)
    for _ in range(70):
        p = np.array([rn.uniform(0, g.w), rn.uniform(0, g.h)], F)
        r = rn.uniform(3, 9) * px

        def star(x_, y_, p=p, r=r):
            d = np.sqrt(np.abs(x_ - p[0]) / r) + np.sqrt(np.abs(y_ - p[1]) / r)
            d2 = np.sqrt(np.abs(x_ - p[0] - 2) / r) + np.sqrt(np.abs(y_ - p[1] - 3) / r)
            a_ = smooth(1.12, 0.95, d)
            sh_ = smooth(1.12, 0.95, d2) * (1 - a_) * 0.5
            return (lin('#f2e2b4') - lin('#1c2650')) * a_[..., None] - lin('#1c2650') * sh_[..., None]
        stamp(bg, p[0], p[1], p[0], p[1], r * 1.5, star)
    bg = np.clip(bg, 0, 1)
    soft = blur(shift(g.solid.astype(F) * (~pm), 14 * px, 18 * px), 9 * px)
    bg = bg * (1 - soft * 0.42)[..., None]
    planet_sh = blur(shift(pm.astype(F), 14 * px, 18 * px), 12 * px)
    bg = bg * (1 - planet_sh * 0.3 * ~pm)[..., None]
    img = over(g, fg * (1 - sh * 0.55)[..., None], bg)
    a, c = flat_fx(effects(g, dict(engine=('#46b8e0', '#fdf3d4'), enemy=('#ee6a44', '#ffe4a8'), beam='#8fe8a0',
                                   bolt='#ff5468', ore='#f6b32b', lamp='#ff6a50', sparks='#fdf3d4', hard=True)))
    a = a.astype(F)
    drop = blur(shift(a, 8 * px, 10 * px), 3 * px)
    img = img * (1 - drop * (1 - a) * 0.4)[..., None]
    img = mix(img, c, a)
    tex = paper(g.h, g.w, 4, 1.25)
    out = srgb(img) * tex[..., None]
    return ('srgb', np.clip(vignette(out, 0.18), 0, 1))


# ---------------------------------------------------------------- run
def save(result, path, size):
    kind, img = result if isinstance(result, tuple) else ('linear', result)
    if kind == 'linear':
        img = srgb(img)
    img = (np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8)
    pic = Image.fromarray(img)
    pic = pic.resize(size, Image.LANCZOS)
    pic.save(path, 'WEBP', quality=90, method=6)


def main():
    args = sys.argv[1:]
    views = ['wide', 'close']
    if '--view' in args:
        i = args.index('--view')
        views = [args[i + 1]]
        del args[i:i + 2]
    src, out, slugs = args[0], args[1], args[2:] or list(LOOKS)
    cache = {}
    for slug in slugs:
        geo, fn = LOOKS[slug]
        for view in views:
            name = f'{geo}_{view}'
            if name not in cache:
                cache[name] = G(src, name)
            g0 = cache[name]
            g = G.__new__(G)
            g.__dict__.update(g0.__dict__)
            save(fn(g), f'{out}/{slug}_{view}.webp', (1600, 900) if view == 'wide' else (1200, 900))
            print('look', slug, view, flush=True)


if __name__ == '__main__':
    main()
