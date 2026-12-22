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
