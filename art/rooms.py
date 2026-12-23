# Rooms people live and work in (docs/design/06-art-style.md -> Plan it like a real place), for a ship's pods: `pod(rooms...)` divides a pod into rooms along
# a corridor on its inner side, each with walls 2.6 m high, a doorway, its furniture and its light. A ship names its rooms from the front to the rear in its cfg
# (fleet2.py `kinds`). Furniture that repeats is a library part (shipkit.Props); the few pieces drawn into the floor come from fleet.py.
from shipkit import Props, span
import kit

ROOM_H = 2.8                                                                   # clear of a door frame's top (2.6)
WARM = {'captain', 'cabin', 'mess', 'lounge', 'bath'}

class Room:
    """One room: xw the corridor wall's inner face, xo the hull's (both as distances from the ship's middle), y0 < y1, e the side (+1 right)."""
    def __init__(s, P, Dr, u, e, xw, xo, y0, y1):
        s.P, s.Dr, s.u, s.e, s.xw, s.xo, s.y0, s.y1 = P, Dr, u, e, xw, xo, y0, y1
        s.deep = (xo - xw) / u(1)                                                          # metres from the corridor to the hull
    def x(s, m): return s.e * (s.xw + s.u(m))                                              # m metres in from the corridor's wall
    def o(s, m): return s.e * (s.xo - s.u(m))                                              # m metres in from the hull
    def front(s, kind, d, h, a=.3, z=.3):
        """A row on the front wall, facing the rear (the game's camera sees its face), from a metres off the corridor to z metres off the hull."""
        s.P.bank(s.x(a), s.y1 - .02, s.o(z), s.y1 - .02, d, h, kind, side=-1)
    def hull(s, kind, d, h, a=.3, z=.3): s.P.bank(s.e * s.xo, s.y0 + s.u(a), s.e * s.xo, s.y1 - s.u(z), d, h, kind, side=-s.e)

def captain(r):
    from fleet import bed, sofa
    bed(r.Dr, r.o(.6), r.y1 - r.u(1.4), 0)
    r.front('lockers', .5, 2.0, 2.6, 1.6)
    r.P.desk(r.x(1.3), r.y1 - r.u(.5), 0, 1.6, .7); r.P.stool(r.x(1.3), r.y1 - r.u(1.4))
    if (r.y1 - r.y0) / r.u(1) > 4.5: sofa(r.Dr, r.o(1.6), r.y0 + r.u(.7), 180, 2.2)
    r.P.plant(r.o(.5), r.y0 + r.u(.6))

def cabin(r):
    n = max(1, int((r.y1 - r.y0 - r.u(.5)) / r.u(2.35)))                                   # double bunks along the hull
    for k in range(n): r.P.bunk(r.o(.6), r.y1 - r.u(1.5 + 2.35 * k), 0)
    r.front('lockers', .55, 2.0, .3, 1.7)
    r.P.table(r.x(2.4), r.y0 + r.u(1.9), 90)

def mess(r):
    from fleet import sofa
    r.front('galley', .7, 1.0, .3, .6)
    for k, m in enumerate((1.9, 4.6)):
        if m + 1.4 < r.deep: r.P.table(r.x(m), r.y0 + r.u(1.9), 90)
    sofa(r.Dr, r.o(.5), (r.y0 + r.y1) / 2 - r.u(.5), -90 * r.e, 2.6)

def lounge(r):
    from fleet import sofa, treadmill
    r.front('screens', .5, 1.4, .6, 2.2)
    sofa(r.Dr, r.o(.5), (r.y0 + r.y1) / 2, -90 * r.e, 2.4); r.P.table(r.o(2.4), (r.y0 + r.y1) / 2 - r.u(.3), 90)
    treadmill(r.Dr, r.x(1.0), r.y0 + r.u(1.4), 0)
    r.P.plant(r.o(.5), r.y1 - r.u(.6))

def bath(r):
    from fleet import washroom
    washroom(r.Dr, (r.x(.9) + r.o(.15)) / 2, (r.y0 + r.y1) / 2, -90 * r.e, (r.y1 - r.y0) / r.u(1) - .8, r.deep - 1.05)

def store(r):
    cols = (('furn_yellow', 'furn_mid'), ('mod_cargo', None), ('furn_light', 'mod_cargo'), ('furn_mid', None), ('mod_cargo', 'mod_cargo'), ('furn_yellow', None))
    n = int((r.y1 - r.y0 - r.u(.4)) / r.u(1.4))
    for row in range(max(1, int((r.deep - 2.0) / 1.4))):
        for k in range(n):
            if row and k == n // 2: continue                                               # a gap to reach the back row
            c, top = cols[(k + row * 2) % 6]
            r.P.crate(r.o(.8 + 1.4 * row), r.y0 + r.u(.95 + 1.4 * k), 0, c, top if row < 2 else None)

def workshop(r):
    r.hull('tools', .8, 1.8, .4, 1.4)
    r.P.desk(r.o(3.2), r.y1 - r.u(.6), 0, 2.4, .9); r.P.stool(r.o(3.2), r.y1 - r.u(1.5))
    r.P.drone(r.o(3.2), r.y0 + r.u(2.0))

def fuel(r):
    n = max(1, int((r.y1 - r.y0) / r.u(3.4)))
    for k in range(n): r.P.tank(r.o(1.9), r.y0 + (k + .5) * (r.y1 - r.y0) / n, r=1.3, h=3.2, glow='engine_glow')
    r.P.pump(r.x(2.2), (r.y0 + r.y1) / 2, 0)

def power(r):
    r.front('cells', .9, 2.6, .4, .4); r.hull('cells', .9, 2.6, .4, 1.6)
    r.P.pump(r.x(2.6), r.y0 + r.u(1.6), 0)

def gunroom(r):
    """A gunner's seat under the pod's guns, and their charges."""
    r.front('charges', .7, 2.2, .3, .5)
    xm = (r.x(0) + r.o(0)) / 2
    r.P.console(xm, r.y1 - r.u(2.2), 0); r.P.seat(xm, r.y1 - r.u(3.2), 0)

ROOMS = {f.__name__: f for f in (captain, cabin, mess, lounge, bath, store, workshop, fuel, power, gunroom)}

def pod(rooms, tip=None):
    """The inside of one pod as rooms: [(kind, y0, y1, door y)] from the front to the rear, touching each other. tip: 'gunnery' puts a gunner's seat into the pod's
    nose, behind a door at the corridor's front end; 'stairs' leaves the front as the landing of the ladder between two decks, behind such a door. Returns what fleet2.deck calls for each such pod: draw(K, S, poly, e, ways)."""
    def draw(K, S, poly, e, ways):
        P, u = K.P, K.u
        Dr = Props(K.b, S, K.z, direct=True)
        inner = kit.offset_poly(poly, S.wall)
        ya, yb = rooms[-1][1], rooms[0][2]
        x0 = max(span(inner, y)[0] for y in (ya, (ya + yb) / 2, yb))
        PC, PW = x0 + .16, x0 + .20                                                        # the corridor's outer edge, the middle of the rooms' wall
        P.walk(e * (x0 + .02), ya + .02, e * PC, yb - .02)
        for sy in ways:
            if ya < sy < yb: P.walk(e * x0, sy - .16, e * PC, sy + .16)
        out = lambda y: span(inner, y)[1]
        for kind, y0, y1, g in rooms:
            if kind != 'bath':                                                             # the bathroom is a closed box with its own door
                P.wall_y(e * PW, y0, y1, h=ROOM_H, gaps=[(g, 2.0)]); P.door(e * PW, g, 90, w=2.0)
                if y0 > ya or kind != rooms[-1][0]: P.wall_x(y0, e * (PW - u(.15)), e * out(y0), h=ROOM_H)
            r = Room(P, Dr, u, e, PW + .02, min(out(y0), out(y1)), y0, y1)
            ROOMS[kind](r)
            P.lamps(e * PW, y0, e * r.xo, y1, 'warm' if kind in WARM else 'cool', 7)
        if not tip:
            P.wall_x(yb, e * x0, e * out(yb), h=ROOM_H); return
        xd = x0 + .09                                                                      # the nose: a door at the corridor's end, the gunner looks ahead
        P.wall_x(yb, e * x0, e * out(yb), h=ROOM_H, gaps=[(e * xd, 1.2)]); P.door(e * xd, yb, 0, w=1.2)
        if tip == 'stairs':
            P.lamps(e * x0, yb, e * out(yb), yb + u(3), 'cool', 7); return
        yn = yb + u(4.2); a, c = span(inner, yn); xm = e * (a + c) / 2
        P.console(xm, yn, 0); P.seat(xm, yn - u(1.0), 0)
        P.bank(e * (out(yb + .3) - .02), yb + .05, e * (out(yb + .3) - .02), yb + .3, .7, 2.2, 'charges', side=-e)
        P.lamps(e * a, yb, e * c, yn, 'cool', 7)
    return draw

# ================================================================= the big ships: rooms on both sides of a corridor
# `column` puts a row of rooms along one side of any corridor (beside the grid, in the nose, in a pod); `hall` is a pod with a corridor down its middle; `bridge` and
# `engine_hall` are the two rooms every big ship has. A room is measured in metres from its door side (a) and from its front wall (t), so one drawing fits every size:
# a strip of 1.3 m along the corridor wall stays free, the more room there is the more stands in it.
import math
from shipkit import part_def, decal_rect, _key, open_below

def lib(r, fn, x, y, rot, *a):
    """A piece drawn by a function (fleet.py's bed, sofa, treadmill) as a library part."""
    S = r.S
    r.K.b.place(part_def(_key(fn.__name__, a, {}), open_below(lambda b: fn(Props(b, S, 0, direct=True), 0, 0, 0, *a))), (x, y, r.K.z), math.radians(rot))

HOME, WORK, TECH, WET, HOLD = ('crew_1_dark', 'furn_dark'), ('tile', 'tile_edge'), ('lab_grate', 'tile'), ('tile_edge', 'metal'), ('tile', 'furn_yellow')      # a room's floor (boards where people live, plates, grating, tiles, marked bays) and its joints

class Cell:
    """One room beside a corridor: xw the corridor wall's inner face, out(y) the far wall's (distances from the ship's middle), d = +1 when the room lies further out than its corridor."""
    def __init__(s, K, S, e, d, xw, out, y0, y1, tail=0):
        s.K, s.S, s.P, s.u, s.e, s.d, s.f, s.xw, s.out, s.y0, s.y1, s.tail = K, S, K.P, K.u, e, d, e * d, xw, out, y0, y1, tail
        ys = [y0 + (y1 - y0) * k / 8 for k in range(9)]
        s.w = min(abs(out(y) - xw) for y in ys) / S.u(1)                                   # metres to the far wall where it is nearest
        s.l = (y1 - y0) / S.u(1) - .3 - tail                                               # tail: metres at the rear that stay free
        s.top = y1 - S.u(.15); s.z = 0
    def X(s, a): return s.e * (s.xw + s.d * s.u(a))
    def F(s, a, t=None):
        """a metres in from the far wall; t: at this place of a slanted wall."""
        return s.X(s.w - a) if t is None else s.e * (s.out(s.Y(t)) - s.d * s.u(a))
    def Y(s, t): return s.top - s.u(t)
    def front(s, kind, d, h, a=.2, z=.2):
        z = max(z, s.z)
        if s.w - a - z > .6: s.P.bank(s.X(a), s.top - .001, s.F(z), s.top - .001, d, h, kind, side=-1)
    def back(s, kind, d, h, a=1.5, z=.2):
        if s.w - a - z > .6: s.P.bank(s.X(a), s.Y(s.l), s.F(z), s.Y(s.l), d, h, kind, side=1)
    def far(s, kind, d, h, t0=.2, t1=None):
        t1 = s.l - .2 if t1 is None else t1
        if t1 - t0 > .6: s.P.bank(s.e * s.out(s.Y(t1)), s.Y(t1), s.e * s.out(s.Y(t0)), s.Y(t0), d, h, kind, side=-s.f)
    def floor(s, mats, step=3.4):
        """The room's own floor, so what the room is for is seen from above: plates of 4 m x step with open joints, each with one shade (a single big plate would take the
        dark of its corners); mats[1] 'furn_yellow': bay lines painted on them."""
        P, u, b = s.P, s.u, s.K.b
        ya, yb = s.y0 + u(.15), s.top; g = u(.05)
        n = max(1, round((yb - ya) / u(step)))
        for k in range(n):
            y1, y0 = yb - (yb - ya) * k / n - g, yb - (yb - ya) * (k + 1) / n + g
            w = min(abs(s.out(y) - s.xw) for y in (y0, (y0 + y1) / 2, y1)); m = max(1, round(w / u(4.0)))
            with b.flat():
                for i in range(m):
                    xa, xc = (s.e * (s.xw + s.d * (w * t / m + q)) for t, q in ((i, g), (i + 1, -g)))
                    b.decal([(xa, y0, P.z + .002), (xc, y0, P.z + .002), (xc, y1, P.z + .002), (xa, y1, P.z + .002)], mats[0], (0, 0, 1))
            if mats[1] == 'furn_yellow' and k: decal_rect(b, (s.e * (s.xw + s.d * w / 2), y1, P.z + .004), (w - u(.4), u(.1)), (0, 0, 1), 'furn_yellow')
    def rug(s, a, t, w, l, m='tile_engine'):
        decal_rect(s.K.b, (s.X(a), s.Y(t), s.P.z + .006), (s.u(w), s.u(l)), (0, 0, 1), 'furn_mid')
        decal_rect(s.K.b, (s.X(a), s.Y(t), s.P.z + .008), (s.u(w - .3), s.u(l - .3)), (0, 0, 1), m)
    def grid(s, a0, a1, t0, t1, da, dt):
        """Places for things of da x dt metres in the field a0..a1, t0..t1, spread evenly."""
        na, nt = int((a1 - a0 + .01) / da), int((t1 - t0 + .01) / dt)
        return [(a0 + (i + .5) * (a1 - a0) / na, t0 + (j + .5) * (t1 - t0) / nt, i, j) for j in range(nt) for i in range(na)] if na > 0 and nt > 0 else []

def _captain(r):
    from fleet import bed, sofa
    P = r.P
    r.floor(HOME); r.front('lockers', .55, 2.0, .3, 1.7)
    lib(r, bed, r.F(.75), r.Y(1.5), 0)
    if r.w > 4.5:
        r.rug(r.w * .5, r.l * .55, 2.8, 2.4); P.console(r.X(r.w * .5), r.Y(r.l * .5), 180); P.seat(r.X(r.w * .5), r.Y(r.l * .5 - 1.0), 180, m='furn_yellow'); P.stool(r.X(r.w * .5), r.Y(r.l * .5 + 1.1))
    elif r.l > 4: P.desk(r.F(.6), r.Y(3.6), -90 * r.f, 1.6, .7); P.stool(r.F(1.4), r.Y(3.6))
    if r.l > 5.4: lib(r, sofa, r.F(.6), r.Y(r.l - 1.6), -90 * r.f, 2.4)
    P.plant(r.F(.55), r.Y(r.l - .5) if r.l > 5.4 or r.l < 4 else r.Y(r.l - .55))

def _cabin(r):
    P = r.P
    r.floor(HOME); r.front('lockers', .55, 2.0, .3, 1.5)
    n = max(1, int((r.l - .3) / 2.35))
    for k in range(n): P.bunk(r.F(.6, 1.35 + 2.35 * k), r.Y(1.35 + 2.35 * k), 0)
    if r.w > 7.5 and r.l > 4.6:                                                            # a deep cabin: a second row of beds, back to back with lockers, between them the way
        for k in range(n - (r.l < 5.2)): P.bunk(r.X(r.w - 3.3), r.Y(r.l - 1.25 - 2.35 * k), 0)
    if r.w > 4.2:
        m = 2.6 if r.w > 7.5 else (r.w - 1.2) / 2 + .55
        r.rug(m, r.l * .58, 2.2, 2.6); P.table(r.X(m), r.Y(r.l * .58), 90)

def _mess(r):
    from fleet import sofa
    P = r.P
    r.floor(HOME); r.front('galley', .75, 1.0, .3, 1.7); P.locker(r.F(.6), r.Y(.3), 0) if not r.z else None
    if r.w > 6 and r.l > 7: P.desk(r.X(r.w * .5), r.Y(2.9), 180, min(4.0, r.w - 3.4), .8)                      # the counter where food is served
    t0 = 3.6 if r.w > 6 and r.l > 7 else 1.4
    for a, t, i, j in r.grid(1.3, r.w - .2, t0, r.l - .2, 2.7, 2.7):
        P.table(r.X(a), r.Y(t), 90)

def _lounge(r):
    from fleet import sofa
    P = r.P
    r.floor(HOME); r.front('screens', .5, 1.5, r.w * .3, r.w * .25)
    m = r.w * .52
    if r.w > 5:
        r.rug(m, 3.2, 3.4, 2.8); P.table(r.X(m), r.Y(2.6), 90, 0)
        lib(r, sofa, r.X(m), r.Y(4.5), 180, 2.8)
    else: r.rug(r.w - 1.9, r.l * .45, 2.0, 2.8); P.table(r.X(r.w - 1.9), r.Y(r.l * .45), 0, 0)
    lib(r, sofa, r.F(.6, r.l * .4), r.Y(r.l * .4), -90 * r.f, 2.6); P.plant(r.F(.6), r.Y(.6))
    if r.l > 8 and r.w > 5: P.pingpong(r.X(m), r.Y(r.l - 1.9), 90)
    elif r.w > 4.5 and r.l > 5.4: P.plant(r.F(.6), r.Y(r.l - .6))

def _gym(r):
    from fleet import treadmill, weights
    r.floor(WORK); r.front('lockers', .55, 2.0, .3, max(.3, r.w - 3.2))
    n = max(1, int((r.l - 1.0) / 1.5))
    if r.w > 3.6:
        for k in range(min(4, n)): lib(r, treadmill, r.F(1.3, 1.6 + 1.4 * k), r.Y(1.6 + 1.4 * k), -90 * r.f)
        if r.w > 5.6: r.rug(r.w * .42, r.l * .5, 2.4, min(4.4, r.l - 2.2), 'metal_black'); lib(r, weights, r.X(r.w * .42), r.Y(r.l * .45), 0)
    else: lib(r, treadmill, r.F(.6), r.Y(1.9), 0)

def _bath(r):
    P = r.P
    r.floor(WET)
    n = max(2, min(6, int((r.w - 1.4) / 1.15)))
    for k in range(n): (P.shower if k % 2 == 0 else P.toilet)(r.F(.65 + 1.15 * k), r.Y(.55), 0)
    for k in range(max(1, min(3, int((r.l - 1.7) / 1.5)))): P.sink(r.F(.36), r.Y(2.1 + 1.5 * k), -90 * r.f)

def _med(r):
    P = r.P
    r.floor(WET); r.front('lockers', .5, 2.0, .3, max(.3, r.w - 2.4))
    for k in range(max(1, int((r.l - .4) / 2.3))): P.medbed(r.F(1.35), r.Y(1.35 + 2.3 * k), -90 * r.f)
    if r.w > 5: P.console(r.X(1.9 if r.w < 6.5 else r.w * .42), r.Y(r.l * .55), 90 * r.f); P.stool(r.X(2.8 if r.w < 6.5 else r.w * .42 + .9), r.Y(r.l * .55))

def _garden(r):
    r.floor(TECH)
    for a, t, i, j in r.grid(1.4, r.w - .1, .1, r.l - .3, 2.6, 2.3): r.P.planter(r.X(a), r.Y(t), 0)

def _store(r):
    r.floor(HOLD, 3.2)
    if r.w > 4:
        for a, t, i, j in r.grid(1.4, r.w - .1, .1, r.l - .4, 2.75, 2.35): r.P.shelf(r.X(a), r.Y(t), 0, (i + j * 2) % 3)
    else:
        for k in range(int((r.l - .3) / 2.75)): r.P.shelf(r.F(.65), r.Y(1.6 + 2.75 * k), -90 * r.f, k % 3)

def _hold(r):
    """A loading floor: crates in rows and the loader that moves them."""
    cols = (('furn_yellow', 'furn_mid'), ('mod_cargo', None), ('furn_light', 'mod_cargo'), ('furn_mid', None), ('mod_cargo', 'mod_cargo'), ('furn_yellow', None))
    r.floor(HOLD, 3.2)
    load = r.w > 6 and r.l > 11 and getattr(r.K, 'loaders', 0) < 2                         # two loaders are enough for a deck
    g = r.grid(2.9 if load else 1.4, r.w - .1, .1, r.l - .2, 1.4, 1.4); na = max([i for _, _, i, _ in g] or [0]) + 1
    for a, t, i, j in g:
        if j % 3 == 2 and i < na - 1 or r.z and j == 0 or (i * 5 + j * 3) % 4 == 0: continue
        r.P.case(r.X(a), r.Y(t), 0, *cols[(i + j * 2) % 6])
    if load: r.K.loaders = getattr(r.K, 'loaders', 0) + 1; r.P.loader(r.X(1.95), r.Y(r.l * .5 - .6), 0)

def _workshop(r):
    P = r.P
    r.floor(WORK); r.front('tools', .7, 1.9, .3, .3)
    if r.w > 4.2:
        P.desk(r.F(.65), r.Y(r.l * .38), -90 * r.f, 2.6, .9); P.stool(r.F(1.7), r.Y(r.l * .38))
        P.press(r.X(r.w * .45), r.Y(r.l * .42), 0) if r.w > 6.5 else None
        if r.l > 6.5 or r.w < 6.5: P.drone(r.X(r.w * .52), r.Y(r.l - 1.8))
    else: r.far('tools', .7, 1.9, 1.2, r.l - .3)

def _power(r):
    P = r.P
    r.floor(TECH); r.front('cells', .9, 2.6, .3, .3)
    if r.w > 4: r.far('cells', .9, 2.6, 1.3, r.l - .3)
    if r.w > 6 and r.l > 6.5: P.reactor(r.X(r.w * .5), r.Y(r.l * .57), min(1.5, r.l * .17), 3.4)
    elif r.w > 4: P.pump(r.X(r.w * .5), r.Y(r.l * .6), 90)

def _fuel(r):
    P = r.P
    r.floor(TECH)
    R = 1.35 if r.w > 4.4 else .95
    for a, t, i, j in r.grid(1.4, r.w, 0, r.l, 2 * R + .55, 2 * R + .9): P.tank(r.X(a), r.Y(t), r=R, h=3.3, glow='engine_glow')

def _air(r):
    """Air and water: filter tanks, pumps, fans in the floor."""
    P = r.P
    r.floor(TECH); r.front('pipes', .8, 2.6, .3, .3)
    for a, t, i, j in r.grid(1.4, r.w - .2, 1.0, r.l - .1, 2.5, 2.4):
        if (i + j) % 3 == 0: P.tank(r.X(a), r.Y(t), r=.85, h=2.7, m='mod_engine', glow='trim_glow')
        elif (i + j) % 3 == 1: P.pump(r.X(a), r.Y(t), 0)
        else: P.fan(r.X(a), r.Y(t))

def _servers(r):
    P = r.P
    r.floor(TECH); r.front('servers', .7, 2.2, .3, .3)
    if r.w > 4:
        for k in range(1, min(2, int((r.l - 1.6) / 2.3) + 1)): P.bank(r.X(1.5), r.Y(.2 + 2.3 * k), r.F(1.4), r.Y(.2 + 2.3 * k), .8, 2.2, 'servers', side=-1)
        r.far('screens', .5, 1.4, 1.2, r.l - .2)
    else: r.far('servers', .7, 2.2, 1.2, r.l - .2)

def _magazine(r):
    """Charges for the guns above: racks along the front and the far wall, a lift under every gun of cfg['guns'] in this room."""
    P = r.P
    r.floor(HOLD, 2.4); r.front('charges', .8, 2.3, .3, .3)
    if r.w > 4: r.far('charges', .8, 2.3, 1.2, r.l - .2)

def _gunnery(r):
    P = r.P
    r.floor(TECH); r.front('screens', .5, 1.5, .4, .3)
    n = max(1, min(3, int((r.w - 1.2) / 2.7)))
    for k in range(n):
        a = 1.2 + (k + .5) * (r.w - 1.4) / n
        P.console(r.X(a), r.Y(1.5), 0); P.seat(r.X(a), r.Y(2.6), 0, m='furn_yellow' if k == 0 and n > 1 else None)
    if r.w > 4 and r.l > 4.5: r.back('charges', .7, 2.0, 1.6, .3)

def _suits(r):
    r.floor(WORK); r.front('suits', .9, 2.2, .3, .3)
    if r.w > 3.4: r.P.bench(r.X(r.w * .55), r.Y(2.3), 0, min(2.6, r.w - 2.4))
    if r.w > 4.2 and r.l > 3.6: r.far('lockers', .55, 2.0, 1.4, r.l - .2)

def _briefing(r):
    """Where the crew hears what is next: a holo table, screens and rows of benches."""
    P = r.P
    r.floor(HOME); r.front('screens', .5, 1.5, r.w * .3, r.w * .22)
    if r.w > 10:                                                                           # a wide, shallow room: the benches stand beside the table
        P.holo_table(r.X(r.w * .54), r.Y(r.l * .52), 1.4)
        for a, t, i, j in [*r.grid(1.4, r.w * .42, 1.2, r.l - .3, 1.5, 2.4), *r.grid(r.w * .66, r.w - .4, 1.2, r.l - .3, 1.5, 2.4)]: P.bench(r.X(a), r.Y(t), 90, 2.0)
        return
    m = r.w * .54; P.holo_table(r.X(m), r.Y(2.5), min(1.3, r.w * .2))
    for a, t, i, j in r.grid(1.4, r.w - .2, 4.0, r.l - .1, 2.6, 1.2): P.bench(r.X(a), r.Y(t), 0, 2.2)

def _office(r):
    P = r.P
    r.floor(WORK); r.front('racks', .5, 1.9, .3, .3)
    for a, t, i, j in r.grid(1.3, r.w - .2, 1.0, r.l - .1, 2.4, 2.4): P.console(r.X(a), r.Y(t - .4), 0); P.seat(r.X(a), r.Y(t + .6), 0)

def _guns(r):
    """Under the turrets: the power banks that feed them."""
    r.floor(TECH); r.front('cells', .9, 2.6, .3, .3)
    for a, t, i, j in r.grid(1.4, r.w - .1, 1.2, r.l - .1, *((2.9, 2.9) if r.w > 4.6 else (2.0, 2.6))): r.P.tank(r.X(a), r.Y(t), r=.95, h=3.2, m='furn_mid', glow='trim_glow')

CELLS = {'captain': _captain, 'cabin': _cabin, 'mess': _mess, 'lounge': _lounge, 'gym': _gym, 'bath': _bath, 'med': _med, 'garden': _garden, 'store': _store, 'hold': _hold,
         'workshop': _workshop, 'power': _power, 'fuel': _fuel, 'air': _air, 'servers': _servers, 'magazine': _magazine, 'gunnery': _gunnery, 'suits': _suits,
         'briefing': _briefing, 'office': _office, 'guns': _guns}
WARM2 = {'captain', 'cabin', 'mess', 'lounge', 'bath', 'garden', 'med', 'briefing'}

def lift(K, S, xy, y0, y1, x0, x1):
    """The ammunition lifts that stand in a room: one under every gun over it."""
    for gx, gy in xy:
        if y0 < gy < y1 and min(x0, x1) < gx < max(x0, x1): K.P.hoist(gx, gy)

def column(K, S, e, d, xw, out, rows, wall=True, w=1.8):
    """Rooms along one side of a corridor, from the front to the rear: rows [(kind, y0, y1, door y)]. e: the ship's side, d: +1 rooms outside the corridor, -1 inside; xw: the
    corridor's edge; out(y): the far wall. A door y of 'rear', or ('rear', m), puts the door in the rear wall, 1.3 or m metres from xw; a fifth value 'pass' keeps the far end of the front wall free for such a door of the next room. wall=False: another wall (the lab's) already stands between."""
    P, u = K.P, K.u
    pw = xw + d * u(.15); last = None
    for kind, y0, y1, g, *opt in rows:
        rear = g == 'rear' or isinstance(g, tuple)
        if wall:
            free = last is None or abs(last - y1) > .005
            P.wall_y(e * pw, y0 - u(.15), y1 + (u(.15) if free else -u(.15)), h=ROOM_H, gaps=[] if rear else [(g, w)])
            if not rear: P.door(e * pw, g, 90, w=w)
        xi = pw + d * u(.15) if wall else xw
        side = lambda y, gaps=(): P.wall_x(y, e * xi, e * out(y), h=ROOM_H, gaps=gaps)
        if (last is None or abs(last - y1) > .005) and not opt: side(y1)                      # the next room's rear wall stands there
        if rear:
            gx = e * (xi + d * u(g[1] if g != 'rear' else 1.3)); side(y0, [(gx, w)]); P.door(gx, y0, 0, w=w)
        else: side(y0)
        r = Cell(K, S, e, d, xi, out, y0, y1, tail=.9 if rear else 0)
        if opt: r.z = 2.6
        CELLS[kind](r)
        far = min(abs(out(y0)), abs(out(y1))) if d > 0 else out((y0 + y1) / 2)
        P.lamps(e * xi, y0, e * far, y1, 'warm' if kind in WARM2 else 'cool', 12)
        last = y0

def first(poly, y):
    """The two sides of the part of a pod nearest to the ship at y (a swept wing's outline can be crossed more than twice)."""
    xs = sorted(a[0] + (y - a[1]) * (c[0] - a[0]) / (c[1] - a[1]) for a, c in zip(poly, poly[1:] + poly[:1]) if (a[1] > y) != (c[1] > y))
    return xs[0], xs[1]

def hall(outer, inner=(), xc=None, w=.24, y=None, landing=None):
    """A pod with a corridor down its middle (xc, else the pod's own middle, where its ladder stands): rows of rooms outside and inside of it. Between the inner rooms the ways from the ship
    stay open. y: (rear, front) end of the corridor. landing: the pod's front end from this y on is where the ladder stands, behind a wall with a door. Returns what fleet2.deck calls for such a pod."""
    def draw(K, S, poly, e, ways):
        P, u = K.P, K.u
        cut = kit.offset_poly(poly, S.wall)
        ys = [q[1] for q in [*outer, *inner]] + [q[2] for q in [*outer, *inner]]
        ya, yb = y or (min(ys), max(ys))
        xs = [x for x, _ in poly]; m = xc or (min(xs) + max(xs)) / 2
        out, inn = (lambda q: span(cut, q)[1]), (lambda q: span(cut, q)[0])
        P.walk(e * (m - w / 2), ya, e * (m + w / 2), yb)
        for sy in ways:
            if ya < sy < yb: P.walk(e * inn(sy), sy - .15, e * (m - w / 2), sy + .15)
        if landing is not None:
            top = max(q[1] for q in cut) - .01
            P.wall_x(landing, e * inn(landing), e * out(landing), h=ROOM_H, gaps=[(e * m, 1.8)]); P.door(e * m, landing, 0, w=1.8)
            pts = [(f(q), q) for f, qs in ((inn, (landing + u(.2), (landing + top) / 2, top)), (out, (top, (landing + top) / 2, landing + u(.2)))) for q in qs]
            K.b.decal([(e * x, q, P.z + .002) for x, q in pts], 'tile', (0, 0, 1)); P.lamps(e * inn(landing), landing, e * out(landing), top, 'cool', 9.5)
        column(K, S, e, 1, m + w / 2, out, outer)
        column(K, S, e, -1, m - w / 2, inn, inner)
        for gx, gy in K.guns:
            if gx * e > 0 and any(k in ('magazine', 'guns') and y0 < gy < y1 for k, y0, y1, *_ in [*outer, *inner]) and K.f == 1: P.hoist(gx, gy)
    return draw

def bridge(K, S, yb, yf, crew=4, name_plate=True):
    """The bridge in a ship's nose, behind a wall with a door at yb: the pilots' helm across the front (its middle at yf), the captain on a step behind them, a holo table,
    and a station at each side wall. crew: 3 (captain, two pilots) to 6."""
    P, u, b = K.P, K.u, K.b
    wall = K.wall; hw = wall(yb)
    P.wall_x(yb, -hw, hw, h=ROOM_H, gaps=[(0, 2.2)]); P.door(0, yb, 0, w=2.2)
    top = max(p[1] for p in K.body) - .02
    n = max(3, round((top - yb) / u(3))); ys = [yb + u(.15) + (top - yb - u(.15)) * k / n for k in range(n + 1)] + [p[1] for p in K.body if p[0] > 0 and yb + u(.2) < p[1] < top]
    ys = sorted(set(ys))
    with b.flat():
        for y0, y1 in zip(ys, ys[1:]):
            m = max(1, round((wall(y0) + wall(y1)) / u(3.4)))
            for i in range(m):
                q = [(-1 + 2 * t / m) for t in (i, i + 1)]; e = u(.05) / max(.05, wall(y0)); q = [q[0] + e, q[1] - e]
                b.decal([(q[0] * wall(y0), y0 + u(.05), P.z + .002), (q[1] * wall(y0), y0 + u(.05), P.z + .002), (q[1] * wall(y1), y1 - u(.05), P.z + .002), (q[0] * wall(y1), y1 - u(.05), P.z + .002)], 'tile_edge', (0, 0, 1))
    decal_rect(b, (0, (yb + yf) / 2, P.z + .004), (u(1.6), yf - yb - u(2.2)), (0, 0, 1), 'tile_engine')
    P.helm(0, yf, 0, min(7.0, (2 * wall(yf + u(.5)) / u(1) - 1.0)))
    for x in ((-.8, .8) if wall(yf) > u(2.4) else (0,)): P.seat(x * u(1), yf - u(1.15), 0)
    yc = yf - u(3.3)
    if yc > yb + u(1.2):
        b.prism([(u(px), yc + u(py)) for px, py in ((-1.2, -1), (1.2, -1), (1.2, .7), (.7, 1.1), (-.7, 1.1), (-1.2, .7))], P.z + .006, P.z + u(.16), 'furn_yellow', top='furn_dark')
        with b.at((0, 0, u(.16))): P.seat(0, yc, 0, m='furn_yellow')
    if yc - yb > u(4.6): P.holo_table(0, (yb + yc) / 2 - u(.2), 1.25)
    for k in range(max(0, (crew - 2) // 2)):
        y = yb + u(2.4 + 2.6 * k)
        for e in (-1, 1):
            x = wall(y + u(.9)) - u(.75)
            if x > u(3.0): P.console(e * x, y, -90 * e, 2); P.seat(e * (x - u(1.05)), y, -90 * e)
    corners = sorted({p[1] for p in K.body if p[0] > 0 and yf < p[1] < top} | {yf + u(.9)}); corners.append(top)
    for ya, yc in zip(corners, corners[1:]):                                               # the sensors' cabinets along the nose, ahead of the helm
        while yc > ya and wall(yc) < u(1.5): yc -= .05
        xa, xc = wall(ya), wall(yc)
        if math.hypot(yc - ya, xc - xa) < u(1.6): continue
        for e in (-1, 1):
            if yc - ya > abs(xa - xc): P.bank(e * xa, ya, e * xc, yc, .6, 1.2, 'servers', side=-e)
            else: P.bank(e * (xa - u(.5)), ya, e * xc, yc - u(.1), .6, 1.2, 'servers', side=-1)
    if wall(top) > u(3): P.bank(-wall(top) + u(.8), top, wall(top) - u(.8), top, .5, 1.6, 'screens', side=-1)      # a blunt nose: the big screens
    P.lamps(-hw * .7, yb, hw * .7, yf, 'cool', 8)

def engine_hall(K, S, kind='cool'):
    """The engine room of a wide ship, either side of the engine slot tiles: on the right the reactor and its control desk, on the left the transformer and the coolant tanks."""
    P, u, b = K.P, K.u, K.b
    y0, y1 = K.ey0, K.ey1; hw = S.per / 2 + .14
    P.walk(-hw, -K.hy - .31, hw, -K.hy - .1)
    ys = sorted({y0 - .08, y0 + .3, y0 + .62, -K.hy - .34} | {p[1] for p in K.body if y0 < p[1] < -K.hy - .4})
    for e in (-1, 1):
        with b.flat():
            for ya, yc in zip(ys, ys[1:]):
                if yc - ya < u(.4): continue
                n = max(1, round((min(K.wall(ya), K.wall(yc)) - hw) / u(3.2)))
                for i in range(n):
                    f = lambda y, t: e * (hw + (K.wall(y) - hw) * t)
                    a0, a1 = i / n + .008, (i + 1) / n - .008
                    b.decal([(f(ya, a0), ya + u(.05), P.z + .002), (f(ya, a1), ya + u(.05), P.z + .002), (f(yc, a1), yc - u(.05), P.z + .002), (f(yc, a0), yc - u(.05), P.z + .002)], 'tile', (0, 0, 1))
        decal_rect(b, (e * (hw + u(.1)), (ys[0] + ys[-1]) / 2, P.z + .005), (u(.14), ys[-1] - ys[0]), (0, 0, 1), 'furn_yellow')
    xw = min(K.wall(y0 + .25), K.wall(y1)); deep = (xw - hw) / u(1); ym = (y0 + y1) / 2
    r = min(1.6, deep * .16)
    xr = hw + u(deep * .52)
    P.reactor(xr, ym + u(.2), r, 3.6)
    P.console(hw + u(1.75), ym + u(.6), -90); P.seat(hw + u(.75), ym + u(.6), -90)
    for k in (-1, 1): P.pump(xw - u(1.0), ym + k * u(1.7) + u(.4), 90)
    P.machine(-xr, ym + u(.3), min(4.2, deep * .4), 4.4, 2.6, glow='mod_power_glow')
    for k in (-1, 1): P.tank(-(xw - u(1.1)), ym + k * u(1.5) + u(.6), r=.95, h=3.0, m='mod_engine', glow='engine_glow')
    P.bank(-S.per / 2, S.end + .15, S.per / 2, S.end + .15, .6, 1.3, 'screens', side=1)
    P.lamps(-xw, y0, xw, y1, 'teal' if kind == 'cool' else 'warm', 9)
