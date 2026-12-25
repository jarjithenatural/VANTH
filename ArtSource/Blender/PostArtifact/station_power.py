"""Memory Station: what turns between the two tanks, the stand it is run from, and the transfer switch on the wall.
Both tanks lie on one axis (y = 294.55, 1.72 m up) with 3.1 m between their heads: x 29.6 to 32.7. Middle: x 31.15.
Local axes as everywhere: fronts towards -y. Parts that move have their origin on their own pivot."""
import random
from station_new import *
AX = 1.72                      # height of the shaft
G, GC, SP = 'mach', 'machd', 'bright'
def seal():
    """bolted shaft seal on the head of a tank; origin: the pole of the head, shaft towards +x"""
    m = Mod('Twin_Seal'); m.lathe([(.335, -.055), (.335, -.012), (.327, -.004), (.215, -.004), (.215, .030), (.205, .038), (.150, .038), (.150, .115), (.140, .125), (.066, .125)], (0, 0, 0), (1, 0, 0), G, 56)
    hexring(m, (-.004, 0, 0), (1, 0, 0), .285, 16, .013, .014); hexring(m, (.038, 0, 0), (1, 0, 0), .178, 8, .009, .010); m.lathe([(.118, .125), (.118, .140), (.066, .146)], (0, 0, 0), (1, 0, 0), 'steelw', 32); hexring(m, (.140, 0, 0), (1, 0, 0), .098, 3, .008, .02)
    m.part(keep=False); m.tube(arc([(.075, 0, .148), (.075, 0, .20), (.075, .07, .235)], .03, 5), .008, 'brass', 10); m.lathe([(.013, 0), (.013, .012), (.007, .016), (.007, .026), (0, .028)], (.075, .07, .235), (0, .6, .8), 'brass', 12); return m
def frame():
    """base, four pedestals with their bearings, drip trays, guards behind. origin: floor under the middle"""
    m = Mod('Twin_Frame'); rnd = random.Random(4)
    for y in (-.31, .31):
        ibeam(m, (-1.46, y, .012), (1.46, y, .012), .17, .11, GC)
        for x in (-1.34, -.45, .45, 1.34): m.box(x - .10, x + .10, y - .12, y + .12, 0, .012, GC, .003, '-z'); m.part(keep=False); [m.bolt((x + i * .072, y + j * .088, .012), (0, 0, 1), .012, .014) for i, j in ((-1, -1), (1, 1), (-1, 1), (1, -1))]; m.part(keep=True)
    for x in (-1.30, -.62, .62, 1.30): ibeam(m, (x, -.255, .03), (x, .255, .03), .14, .10, GC)
    for x in (-.73, .73):      # drip trays under the wheels
        m.box(x - .27, x + .27, -.36, .36, .184, .188, 'steelw', 0); [m.box(*q, .184, .222, 'steelw', .001, '-z') for q in ((x - .27, x + .27, -.364, -.36), (x - .27, x + .27, .36, .364), (x - .274, x - .27, -.364, .364), (x + .27, x + .274, -.364, .364))]
        m.box(x - .262, x + .262, -.352, .352, .186, .191, 'oil', 0, '-z')
    for x in (-1.15, -.36, .36, 1.15):      # a pedestal: two tapering cheeks, web, foot and head plate
        a, b = .24, .15; z0, z1 = .184, AX - .165
        for s in (-1, 1):
            y0, y1 = s * a, s * b; n = V((0, s * (z1 - z0), (a - b))).normalized(); P = [(x - .075, y0, z0), (x + .075, y0, z0), (x + .075, y1, z1), (x - .075, y1, z1)]; P = P if s < 0 else P[::-1]; m.part(); m.poly(P, [n] * 4, [(p[0], p[2]) for p in P], G); Q = [(p[0], p[1] - s * .014, p[2]) for p in P][::-1]; m.poly(Q, [-n] * 4, [(p[0], p[2]) for p in Q], G)
            for e in (-1, 1): E_ = [(x + e * .075, y0, z0), (x + e * .075, y0 - s * .014, z0), (x + e * .075, y1 - s * .014, z1), (x + e * .075, y1, z1)]; m.poly(E_, [V((e, 0, 0))] * 4, [(p[1], p[2]) for p in E_], G, 1.)
        for e in (-1, 1): P = [(x + e * .006, -a + .014, z0), (x + e * .006, a - .014, z0), (x + e * .006, b - .014, z1), (x + e * .006, -b + .014, z1)]; m.part(); m.poly(P if e > 0 else P[::-1], [V((e, 0, 0))] * 4, [(p[1], p[2]) for p in P], G)
        for z in (.62, 1.08): w = a + (b - a) * (z - z0) / (z1 - z0) - .014; m.box(x - .07, x + .07, -w, w, z - .006, z + .006, G, .001, '-y+y')
        m.box(x - .10, x + .10, -.27, .27, z0, z0 + .016, G, .003, '-z'); m.box(x - .095, x + .095, -.215, .215, z1, z1 + .022, G, .003)
        m.part(keep=False); [m.bolt((x + i * .078, j * .20, z0 + .016), (0, 0, 1), .011, .012) for i in (-1, 1) for j in (-1, 1)]; m.part(keep=True)
        z = z1 + .022      # pillow block: foot, split housing, cap bolts, grease nipple, end covers
        m.box(x - .062, x + .062, -.195, .195, z, z + .040, GC, .006, '-z'); m.lathe([(.055, -.078), (.108, -.078), (.118, -.068), (.118, .068), (.108, .078), (.055, .078)], (x, 0, AX), (1, 0, 0), GC, 40); m.box(x - .058, x + .058, -.112, .112, z + .03, AX, GC, .004, '-z+z'); m.box(x - .062, x + .062, -.150, .150, AX - .018, AX + .018, GC, .003)
        for s in (-1, 1): m.lathe([(.056, .078), (.092, .078), (.092, .086), (.085, .090), (.058, .090)], (x, 0, AX), (s, 0, 0), 'steelw', 32)
        m.part(keep=False); [m.bolt((x, s * .134, AX + .018), (0, 0, 1), .013, .018) for s in (-1, 1)]; [m.bolt((x, s * .165, z + .040), (0, 0, 1), .014, .018) for s in (-1, 1)]
        for s in (-1, 1): hexring(m, (x + s * .086, 0, AX), (s, 0, 0), .076, 6, .005, .005)
        m.lathe([(.009, 0), (.009, .014), (.005, .018), (.005, .024), (.007, .027), (0, .031)], (x, 0, AX + .117), (0, 0, 1), 'brass', 12); m.part(keep=True)
    # oil streaks and rags are the shader's work. Guards: railing behind the wheels and on both flanks
    m.part(keep=True)
    for a, b in (((-1.52, .98), (1.52, .98)), ((-1.52, -1.33), (-1.12, -1.33)), ((1.12, -1.33), (1.52, -1.33))):
        n = max(1, round(abs(b[0] - a[0]) / 1.0))
        for z, r in ((1.10, .0215), (.60, .017)): m.cyl((a[0] - (.02 if z > 1 else 0), a[1], z), (b[0] + (.02 if z > 1 else 0), b[1], z), r, 'yellow', 14, .004)
        for i in range(n + 1): x = a[0] + (b[0] - a[0]) * i / n; m.cyl((x, a[1], .012), (x, a[1], 1.10), .0195, 'yellow', 14, 0, (0, 0)); m.box(x - .055, x + .055, a[1] - .055, a[1] + .055, 0, .012, 'yellow', .002, '-z'); m.part(keep=False); [m.bolt((x + i_ * .038, a[1] + j * .038, .012), (0, 0, 1), .006, .006, 'steel', False) for i_, j in ((-1, -1), (1, 1), (1, -1), (-1, 1))]; m.part(keep=True)
    m.part(keep=False); plate(m, 1.32, .85, .26, -1.33 - .022, 'rot', .003); m.part(keep=True); [m.box(1.32 + s * .09 - .012, 1.32 + s * .09 + .012, -1.352, -1.31, .60, .62, 'yellow', .001) for s in (-1, 1)]
    # the shift shaft under the coupling and the rod that comes from the stand
    m.cyl((.13, -.24, .33), (.13, .24, .33), .022, SP, 18, .003); [m.box(.09, .17, s * .20 - .02, s * .20 + .02, .16, .37, GC, .004, '-z') for s in (-1, 1)]; m.cyl((.06, -1.22, .27), (.06, -.30, .27), .013, SP, 12, 0); m.box(.045, .15, -.31, -.27, .25, .345, SP, .004)
    for x in (-1.15, 1.15):    # the two flexible shafts that turn the marker discs on the stand
        s = 1 if x > 0 else -1; m.tube(smooth([(x + s * .03, -.10, AX - .06), (x + s * .05, -.30, 1.25), (x + s * .01, -.52, .55), (s * .92, -.85, .16), (s * .78, -1.0, .30), (s * .70, -1.02, .80), (s * .70, -.99, 1.20)], 8), .011, 'rubber', 10)
    return m
def wheel(n):
    """flywheel, shaft and (1) the fixed half of the coupling. Origin: middle of the wheel on the axis, turns around x. 1: tank at -x, 2: tank at +x"""
    m = Mod(f'Twin_Wheel_{n}'); s = 1 if n == 1 else -1; R = .66; X = (s, 0, 0)
    m.lathe([(.548, -.072), (.640, -.072), (.652, -.064), (R, -.058), (R, .058), (.652, .064), (.640, .072), (.548, .072), (.536, .060), (.530, .0), (.536, -.060), (.548, -.072)], (0, 0, 0), X, G, 96)
    m.lathe([(R + .0006, -.052), (R + .0006, .052)], (0, 0, 0), X, 'dark', 96)      # a dark band, so the mark is seen from far
    for q in (-.0725, .0725): m.lathe([(.556, abs(q)), (.632, abs(q))], (0, 0, 0), (1 if q > 0 else -1, 0, 0), 'dark', 96)
    m.lathe([(.062, -.105), (.118, -.105), (.128, -.095), (.140, -.03), (.140, .03), (.128, .095), (.118, .105), (.062, .105)], (0, 0, 0), X, G, 48)
    for i in range(6):         # spokes: flat ovals, thicker at the hub
        with m.at(m=RX(2 * PI * i / 6)):
            m.part(); N = 14; A = [(.030 * math.cos(2 * PI * k / N), .050 * math.sin(2 * PI * k / N)) for k in range(N)]
            for k in range(N):
                a, b = A[k], A[(k + 1) % N]; na, nb = V((a[0] / .03 ** 2, a[1] / .05 ** 2, 0)).normalized(), V((b[0] / .03 ** 2, b[1] / .05 ** 2, 0)).normalized(); m.poly([(a[0], a[1], .125), (b[0], b[1], .125), (b[0] * .74, b[1] * .74, .545), (a[0] * .74, a[1] * .74, .545)], [na, nb, nb, na], [(a[1], .125), (b[1], .125), (b[1], .545), (a[1], .545)], G)
    # the mark: one broad white field over the rim and both its faces, so a turn is seen from any side
    k0 = 9
    for i in range(k0):
        a, b = math.radians(-13 + 26 * i / k0), math.radians(-13 + 26 * (i + 1) / k0); f = lambda t, r, x: (x, -r * math.sin(t), r * math.cos(t)); d = lambda t: V((0, -math.sin(t), math.cos(t)))
        m.part(); r = R + .0014; m.poly([f(a, r, -.0525), f(a, r, .0525), f(b, r, .0525), f(b, r, -.0525)], [d(a), d(a), d(b), d(b)], [(-.05, a), (.05, a), (.05, b), (-.05, b)], 'white')
        for e in (-1, 1): m.poly([f(a, .557, e * .0738), f(a, .631, e * .0738), f(b, .631, e * .0738), f(b, .557, e * .0738)], [V((e, 0, 0))] * 4, [(.5, a), (.6, a), (.6, b), (.5, b)], 'white')
    m.part(keep=False); [m.lathe([(.017, 0), (.017, .004), (.010, .004), (.010, .001), (0, .001)], (e * .0726, .592 * math.sin(t), .592 * math.cos(t)), (e, 0, 0), 'steelw', 14) for e in (-1, 1) for t in (.7, 1.1, 2.4, 4.0, 4.5)]; hexring(m, (.105, 0, 0), (1, 0, 0), .092, 6, .008, .009); hexring(m, (-.105, 0, 0), (-1, 0, 0), .092, 6, .008, .009); m.part(keep=True)
    m.cyl((-.80 * s, 0, 0), ((.585 if n == 1 else .768) * s, 0, 0), .055, SP, 32, .003, (0, 1))
    m.box(-.03 + s * .30, .03 + s * .30, -.012, .012, .050, .062, 'steelw', .002)
    if n == 1:
        m.lathe([(.055, .545), (.095, .545), (.100, .552), (.100, .575), (.178, .575), (.186, .583), (.186, .625), (.180, .631), (.055, .631)], (0, 0, 0), X, GC, 56); teeth(m, .631, 1, 0.); hexring(m, (.575, 0, 0), (-1, 0, 0), .142, 6, .009, .010)
        m.lathe([(.1862, .592), (.1870, .592), (.1870, .616), (.1862, .616)], (0, 0, 0), X, 'red', 56)
    else:
        for i in range(8):     # the splines the sliding half runs on
            with m.at(m=RX(2 * PI * (i + .5) / 8)): m.box(-.764, -.46, -.007, .007, .050, .063, SP, .0015, '-z')
    return m
def teeth(m, x, s, off):
    """six dogs with slanted flanks, .046 long, from the face at x towards s"""
    for i in range(6):
        a0 = 2 * PI * i / 6 + off; w0, w1 = math.radians(14.2), math.radians(12.6); r0, r1 = .098, .176; f = lambda r, t, h: V((x + s * h, -r * math.sin(t), r * math.cos(t))); h = .046; N = 4; m.part()
        for k in range(N):
            a, b = a0 - w1 + 2 * w1 * k / N, a0 - w1 + 2 * w1 * (k + 1) / N; m.poly([f(r0, a, h), f(r1, a, h), f(r1, b, h), f(r0, b, h)], [V((s, 0, 0))] * 4, [(r0, a), (r1, a), (r1, b), (r0, b)], SP)
            for r, e in ((r1, 1), (r0, -1)):
                c, d = a0 - w0 + 2 * w0 * k / N, a0 - w0 + 2 * w0 * (k + 1) / N; n = [V((0, -math.sin(t), math.cos(t))) * e for t in (c, d, d, c)]; m.poly([f(r, c, 0), f(r, d, 0), f(r, b, h), f(r, a, h)], n, [(c * r, 0), (d * r, 0), (d * r, h), (c * r, h)], SP)
        for e in (-1, 1): c, d = a0 + e * w0, a0 + e * w1; t = a0 + e * PI / 2; n = V((s * .1, -math.sin(t), math.cos(t))).normalized(); m.poly([f(r0, c, 0), f(r1, c, 0), f(r1, d, h), f(r0, d, h)], [n] * 4, [(r0, 0), (r1, 0), (r1, h), (r0, h)], SP, 1.)
def dog():
    """the sliding half. Origin: the axis, at its face (the plane its teeth stand on), which looks towards -x"""
    m = Mod('Twin_Dog'); m.lathe([(.066, .0), (.180, .0), (.186, .006), (.186, .046), (.178, .054), (.112, .054), (.112, .074), (.088, .074), (.088, .106), (.112, .106), (.112, .130), (.104, .138), (.066, .138)], (0, 0, 0), (1, 0, 0), GC, 56)
    teeth(m, 0., -1, PI / 6); hexring(m, (.054, 0, 0), (1, 0, 0), .148, 6, .009, .010); m.lathe([(.1862, .014), (.1870, .014), (.1870, .038), (.1862, .038)], (0, 0, 0), (1, 0, 0), 'red', 56); return m
def fork():
    """swings the sliding half. Origin: the shaft it hangs on, .33 above the floor"""
    m = Mod('Twin_Fork'); h = AX - .33; m.lathe([(.024, -.05), (.040, -.05), (.040, .05), (.024, .05)], (0, 0, 0), (0, 1, 0), GC, 24); m.box(-.018, .018, -.032, .032, .03, h - .17, G, .008)
    n = 14; P = [(0, .145 * math.sin(t), h - .145 * math.cos(t)) for t in [-PI * .52 + PI * 1.04 * i / n for i in range(n + 1)]]
    for a, b in zip(P, P[1:]):
        a, b = V(a), V(b); c = V((0, 0, h)); m.part(); na, nb = (a - c).normalized(), (b - c).normalized(); q = .026
        for e in (-1, 1): X = V((e * .013, 0, 0)); m.poly([a - na * q + X, a + na * q + X, b + nb * q + X, b - nb * q + X], [V((e, 0, 0))] * 4, [(0, 0), (.05, 0), (.05, .03), (0, .03)], G)
        for e, f in ((1, q), (-1, -q)): X = V((.013, 0, 0)); m.poly([a + na * f - X, a + na * f + X, b + nb * f + X, b + nb * f - X], [na * e, na * e, nb * e, nb * e], [(0, 0), (.026, 0), (.026, .03), (0, .03)], G, .4)
    for s in (-1, 1): m.cyl((0, s * .092, h), (0, s * .176, h), .013, SP, 16, .002); m.box(-.016, .016, s * .145 - .03, s * .145 + .03, h - .02, h + .02, G, .004)
    return m
# ------------------------------------------------------------------------------------------------ the stand
DY, PY = .10, .27              # pivot of the handles, face of the instrument board (from the stand's front at y = 0)
TILT = math.radians(9)
def stand():
    """control stand, 2.1 m wide. origin: floor, middle, front face. Three gauges, two marker discs, seven lamps, five levers (separate parts)"""
    m = Mod('Stand'); C_ = 'cab'
    for s in (-1, 1):
        x0, x1 = sorted((s * .17, s * 1.05)); q0, q1 = sorted((s * .33, s * 1.01))
        m.box(q0, q1, .035, .36, 0, .09, 'dark', .003, '-z+z'); m.box(q0 - .012, q1 + .012, .012, .38, .09, .885, C_, .008, '-z+z'); m.part(keep=False)      # cabinet with a door each
        m.box(q0 + .025, q1 - .025, -.006, .012, .125, .855, C_, .005, '+y'); E.louvres(m, q0 + .12, q1 - .12, .17, .36, -.006, C_, .042); [E.hinge(m, (q0 if s < 0 else q1 - .02) + .012, z, -.004) for z in (.24, .74)]; [E.fastener(m, (q1 if s < 0 else q0) - (.055 if s < 0 else -.055), z, -.006) for z in (.30, .68)]; m.part(keep=True)
        # desk: a folded sheet with a rolled front edge, sloping up to the board
        P = [(-.012, .868), (.0, .905), (.012, .916), (PY, .975), (PY, .885), (.012, .868)]; m.extr([(-y, z) for y, z in P], (x1, 0, 0), (x0, 0, 0), (0, 0, 1), C_, (1, 1))
        slope = math.atan2(.059, PY - .012)
        with m.at(m=Matrix.Translation((0, .012, .916)) @ Matrix.Rotation(slope, 4, 'X')):      # on the desk: x across, y away from the player, z up
            t = .0025; cx = s * .47      # regulator: slotted arc plate
            m.box(cx - .235, cx + .235, .045, .145, 0, t, 'steelw', .001, '-z'); m.box(cx - .205, cx + .205, .080, .096, t, t + .0008, 'void', 0, '-z')
            pic(m, (cx - .19, .012, .0006), (cx + .19, .012, .0006), (cx + .19, .012 + .034, .0006), (cx - .19, .012 + .034, .0006), 'reg', (0, .28, 1, .75)); m.part(keep=False); [m.bolt((cx + a * .222, .058 + b * .074, t), (0, 0, 1), .0045, .003, 'steel', False) for a in (-1, 1) for b in (0, 1)]
            for i in range(13): a = cx - .19 + .38 * i / 12; m.box(a - .0012, a + .0012, .100, .118 if i % 3 else .128, t, t + .0008, 'black', 0, '-z')
            m.part(keep=True); lx = s * .88      # start lever: guard box with a slot, RUN towards the board, STOP towards the player
            m.box(lx - .055, lx + .055, .030, .190, 0, .030, 'dark', .006, '-z'); m.box(lx - .011, lx + .011, .045, .175, .030, .0308, 'void', 0, '-z')
            pic(m, (lx - .05, .195, .0008), (lx + .05, .195, .0008), (lx + .05, .235, .0008), (lx - .05, .235, .0008), 'run'); pic(m, (lx - .05, .002, .0008), (lx + .05, .002, .0008), (lx + .05, .026, .0008), (lx - .05, .026, .0008), 'stop', (0, .12, 1, .88))
    # board: one tilted panel over the whole width, with a hood
    w = 1.05
    with m.at(m=Matrix.Translation((0, PY, .96)) @ Matrix.Rotation(-TILT, 4, 'X')):
        m.box(-w, w, 0, .09, 0, .50, C_, .008); m.box(-w - .012, w + .012, -.055, .10, .50, .512, C_, .004); m.part(keep=False)
        for x in (-w + .025, -.19, .19, w - .025): [m.bolt((x, 0, z), (0, -1, 0), .006, .004, 'steel', False) for z in (.03, .47)]
        m.part(keep=True); gauge(m, 0, .30, 0, .135, 'sync'); plate(m, 0, .092, .20, 0, 'coupling')
        for s, k in ((-1, 'm1'), (1, 'm2')):
            gauge(m, s * .36, .30, 0, .125, 'tach'); m.lathe([(.160, 0), (.160, .016), (.153, .022), (.143, .022), (.143, .004), (0, .004)], (s * .69, 0, .30), (0, -1, 0), 'black', 44); plate(m, s * .525, .092, .19, 0, k)
            for i in range(3): bezel(m, s * .935, .39 - i * .085, 0)
        for x in (-w, w): m.box(x - (.0 if x < 0 else .016), x + (.016 if x < 0 else 0), .09, .13, .0, .46, C_, .002) 
    # between the two halves: the floor lever's quadrant and the front of the plinth
    m.box(-.33, .33, .30, .36, 0, .95, 'dark', .003, '-z'); m.box(-.17, .17, -.17, .30, 0, .022, GC, .004, '-z')
    for e in (-1, 1):
        m.part(); n = 12; r0, r1 = .33, .375; f = lambda r, t: (e * .040, .085 - r * math.sin(t), .10 + r * math.cos(t)); A = [math.radians(-16 + 64 * i / n) for i in range(n + 1)]
        for a, b in zip(A, A[1:]):
            for o, nn in ((e * .005, e), (-e * .005, -e)): P = [V(f(r0, a)) + V((o, 0, 0)), V(f(r1, a)) + V((o, 0, 0)), V(f(r1, b)) + V((o, 0, 0)), V(f(r0, b)) + V((o, 0, 0))]; m.poly(P, [V((nn, 0, 0))] * 4, [(p.y, p.z) for p in P], GC)
            for r, g in ((r1, 1), (r0, -1)): d = lambda t: V((0, -math.sin(t), math.cos(t))) * g; P = [V(f(r, a)) - V((.005, 0, 0)), V(f(r, a)) + V((.005, 0, 0)), V(f(r, b)) + V((.005, 0, 0)), V(f(r, b)) - V((.005, 0, 0))]; m.poly(P, [d(a), d(a), d(b), d(b)], [(0, a), (.01, a), (.01, b), (0, b)], GC, .6)
        for t in (-15, 47): P = f(r0, math.radians(t)); m.box(P[0] - .006, P[0] + .006, P[1] - .016, P[1] + .016, .02, P[2] + .03, GC, .003, '-z')
        m.box(e * .040 - .008, e * .040 + .008, .045, .125, .02, .145, GC, .004, '-z')
    m.part(keep=False); m.cyl((-.062, .085, .10), (.062, .085, .10), .014, SP, 16, .003); [m.bolt((a, b, .022), (0, 0, 1), .011, .012) for a in (-.14, .14) for b in (-.14, .02, .25)]
    for i in range(3): m.lathe([(.034, 0), (.034, .02), (.029, .026), (.029, .05)], (.44 + i * .11, .30, .02), (0, 1, 0), 'galv', 16)
    return m
def lever_start():
    """short throw lever; origin: its pivot in the guard box. Upright; turns around x"""
    m = Mod('Stand_Start'); m.box(-.0065, .0065, -.010, .010, -.02, .115, SP, .003); m.lathe([(.010, .11), (.0165, .118), (.0195, .135), (.0195, .172), (.0165, .185), (.008, .192), (0, .193)], (0, 0, 0), (0, 0, 1), 'black', 24); return m
def lever_reg():
    """regulator handle; origin: its pivot under the desk, .16 below the plate. Swings left and right around y"""
    m = Mod('Stand_Regulator'); m.cyl((0, 0, 0), (0, 0, .315), .0085, SP, 16, .001); m.lathe([(.0085, .16), (.019, .162), (.019, .172), (.0085, .176)], (0, 0, 0), (0, 0, 1), 'steelw', 20)
    m.lathe([(.0085, .300), (.013, .303), (.024, .318), (.0295, .338), (.0285, .358), (.020, .374), (.009, .380), (0, .381)], (0, 0, 0), (0, 0, 1), 'red', 28); m.box(-.0015, .0015, -.034, -.008, .158, .162, 'white', 0); return m
def lever_couple():
    """the floor lever of the coupling; origin: its pivot, .10 above the floor. Upright; turns around x"""
    m = Mod('Stand_Couple'); m.box(-.011, .011, -.026, .026, -.04, .84, 'red', .005); m.lathe([(.030, -.022), (.030, .022)], (0, 0, 0), (1, 0, 0), GC, 24); m.lathe([(0, .022), (.030, .022)], (0, 0, 0), (1, 0, 0), GC, 24); m.lathe([(0, .022), (.030, .022)], (0, 0, 0), (-1, 0, 0), GC, 24)
    m.lathe([(.012, .82), (.0175, .826), (.0175, .985), (.013, .996), (0, .998)], (0, 0, 0), (0, 0, 1), 'black', 24); [m.lathe([(.0182, z), (.0182, z + .003)], (0, 0, 0), (0, 0, 1), 'dark', 24) for z in (.85, .88, .91, .94, .97)]
    # latch: a second small grip in front of the handle with its rod down to the quadrant
    m.tube(arc([(0, -.030, .80), (0, -.050, .84), (0, -.050, .95), (0, -.034, .965)], .012, 4), .0055, SP, 10); m.cyl((0, -.034, .37), (0, -.034, .80), .0045, SP, 10, 0, (0, 0)); m.box(-.046, .046, -.044, -.026, .335, .372, SP, .003); [m.box(-.013, .013, -.040, .027, z - .008, z + .008, SP, .002) for z in (.42, .74)]; return m
def marker():
    """the disc that turns with its machine; origin: its middle on the board, faces -y, turns around y"""
    m = Mod('Stand_Marker'); m.lathe([(0, .0), (.138, .0), (.138, .008)], (0, -.006, 0), (0, -1, 0), 'black', 48); disc(m, (0, -.0142, 0), .138, 'marker', seg=48); m.lathe([(.017, 0), (.017, .007), (.013, .010), (0, .010)], (0, -.0142, 0), (0, -1, 0), 'steel', 24); return m
def pointer():
    m = Mod('Stand_Pointer'); r = .118; w = .013; y = -.018; m.part(); P = [(-.004, y, -.045), (.004, y, -.045), (.005, y, r - .03), (w, y, r - .03), (0, y, r), (-w, y, r - .03), (-.005, y, r - .03)]
    for a, b, c in ((0, 1, 2), (0, 2, 6), (3, 4, 5)): T = [P[a], P[b], P[c]]; m.poly(T, [V((0, -1, 0))] * 3, [(p[0], p[2]) for p in T], 'red')
    m.lathe([(.016, 0), (.016, .012), (.012, .015), (0, .015)], (0, y + .005, 0), (0, -1, 0), 'black', 24); return m
# ------------------------------------------------------------------------------------------------ the transfer switch
TW, TH, TD, TZ = 1.30, 2.02, .36, .22
def transfer():
    """steel cabinet on a wall at y = 0, 1.3 m wide, bottom .22 above the floor. Behind the window: three open blades"""
    m = Mod('Transfer_Box'); C_ = 'cab'; x0, x1, z0, z1, F = -TW / 2, TW / 2, TZ, TZ + TH, -TD; a0, a1, b0, b1 = -.56, .20, .92, 1.62      # window
    m.box(x0, x1, F, 0, z0, b0, C_, .007, '+y+z'); m.box(x0, x1, F, 0, b1, z1, C_, .007, '+y-z'); m.box(x0, a0, F, 0, b0, b1, C_, .007, '+y-z+z'); m.box(a1, x1, F, 0, b0, b1, C_, .007, '+y-z+z')
    for q in ((a0, a1, b0, 1), (a0, a1, b1, -1)): m.quad(*[(x, y, q[2]) for x, y in ((q[0], F), (q[1], F), (q[1], -.02), (q[0], -.02))][::q[3]], 'in')
    m.quad((a0, -.02, b0), (a1, -.02, b0), (a1, -.02, b1), (a0, -.02, b1), 'in')
    m.box(a0 + .03, a1 - .03, -.055, -.02, b0 + .04, b1 - .04, 'slate', .004, '+y')
    m.box(x0 - .012, x1 + .012, F - .018, 0, z1, z1 + .014, C_, .003, '+y')      # drip edge
    for x in (x0 + .08, x1 - .08): m.box(x - .05, x + .05, -.30, -.04, 0, z0, GC, .004, '-z'); m.box(x - .08, x + .08, -.33, 0, 0, .012, GC, .002, '-z+y')
    f = .028      # window frame
    for q in ((a0 - f, a1 + f, b0 - f, b0), (a0 - f, a1 + f, b1, b1 + f), (a0 - f, a0, b0, b1), (a1, a1 + f, b0, b1)): m.box(q[0], q[1], F - .014, F, q[2], q[3], 'frame', .003, '+y')
    m.part(keep=False); [m.bolt((x, F - .014, z), (0, -1, 0), .006, .005, 'steel', False) for x in (a0 - f / 2, (a0 + a1) / 2, a1 + f / 2) for z in (b0 - f / 2, b1 + f / 2)]; m.part(keep=True)
    for i, x in enumerate((-.42, -.18, .06)):      # per phase: hinge clips below, jaws above, porcelain, cable lug
        for z, t in ((1.12, 0), (1.42, 1)):
            m.lathe([(.036, 0), (.036, .012), (.027, .018), (.036, .026), (.027, .034), (.036, .042), (.030, .050), (0, .050)], (x, -.055, z), (0, -1, 0), 'porc', 28)
            for s in (-1, 1): m.box(x + s * .0115 - .0035, x + s * .0115 + .0035, -.180 if t else -.165, -.103, z - .030, z + .030, 'copper', .002); m.part(keep=False); m.cyl((x - .024, -.140, z), (x + .024, -.140, z), .006, 'brass', 12, .001); m.part(keep=True)
            m.box(x - .022, x + .022, -.112, -.103, z - .030 if t else z - .115, z + .115 if t else z + .030, 'copper', .002); m.part(keep=False); m.bolt((x, -.112, z + (.095 if t else -.095)), (0, -1, 0), .010, .009, 'brass'); m.part(keep=True)
        pic(m, (x - .035, -.0555, 1.255), (x + .035, -.0555, 1.255), (x + .035, -.0555, 1.292), (x - .035, -.0555, 1.292), 'phases', (i / 4, .1, (i + 1) / 4, .9))
        m.tube(arc([(x, -.125, 1.53), (x, -.125, 1.59), (x + .01, -.08, 1.64)], .03, 4), .013, 'rubber', 12); m.tube(arc([(x, -.125, 1.01), (x, -.125, .95), (x + .01, -.08, .90)], .03, 4), .013, 'rubber', 12)
    # right field: bearing of the handle, end stops, a voltmeter, lamps
    hx = .43; m.lathe([(.088, 0), (.088, .012), (.078, .018), (.046, .018), (.046, .060), (.041, .066), (.026, .066)], (hx, F, 1.27), (0, -1, 0), GC, 40); hexring(m, (hx, F - .018, 1.27), (0, -1, 0), .064, 6, .007, .007)
    gauge(m, hx, 1.90, F, .105, 'g_volt'); plate(m, hx, 1.02 - .20, .15, F, 'open'); plate(m, hx, 1.70, .15, F, 'closed')
    plate(m, -.18, 2.10, .50, F, 'transfer'); plate(m, -.18, .80, .50, F, 'feeder'); plate(m, -.48, .56, .20, F, 'hv')
    for x in (-.42, -.18, .06): bezel(m, x, 1.86, F)
    m.part(keep=False); [E.hinge(m, x0 + .016, z, F) for z in (.42, .74)]; m.box(x0 + .03, .20, F - .006, F, z0 + .05, .70, C_, .004, '+y'); [E.fastener(m, .165, z, F - .006) for z in (.40, .58)]; E.louvres(m, .27, .59, .34, .60, F, C_, .042); [m.bolt((x, F, z), (0, -1, 0), .007, .006, 'steel', False) for x in (x0 + .025, x1 - .025) for z in (z0 + .03, .86, 1.30, 1.74, z1 - .03)]
    m.part(keep=True); return m
def handle():
    """origin: its bearing on the front of the cabinet; the arm stands up when closed. It turns around y (the axis that goes into the box)... seen from the front like a clock hand"""
    m = Mod('Transfer_Handle'); y = -.080; m.lathe([(.038, .052), (.038, .100), (.032, .106), (0, .106)], (0, 0, 0), (0, -1, 0), 'steelw', 30); m.box(-.017, .017, y - .012, y + .012, .0, .33, 'red', .005); m.box(-.028, .028, y - .014, y + .014, -.045, .045, 'red', .008)
    m.lathe([(.013, 0), (.013, .020), (.0215, .028), (.0235, .060), (.0235, .125), (.019, .142), (.008, .150), (0, .151)], (0, y - .010, .310), (0, -1, 0), 'black', 26); return m
def blades():
    """three copper blades on their bar; origin: the hinge line, z 1.12, .140 before the wall. Upright = closed, turns around x"""
    m = Mod('Transfer_Blades')
    for x in (-.42, -.18, .06): m.box(x - .0065, x + .0065, -.018, .018, -.02, .325, 'copper', .002); m.box(x - .017, x + .017, -.030, -.012, .19, .235, 'porc', .003)
    m.box(-.45, .09, -.052, -.030, .195, .230, 'slate', .005); m.cyl((-.47, 0, 0), (.11, 0, 0), .0065, 'brass', 14, .001); return m
def pilot():
    """small signal lamp in its own housing (on the switchgear and over doors); origin: its back"""
    m = Mod('Pilot'); m.box(-.036, .036, -.030, 0, -.036, .036, 'dark', .005, '+y'); bezel(m, 0, 0, -.030); return m
def twin(): return [seal(), frame(), wheel(1), wheel(2), dog(), fork()]
OFF = V((0, -1.53, 0)); BOARD = Matrix.Translation((0, PY, .96)) @ Matrix.Rotation(-TILT, 4, 'X')
def at_twin(name):
    """where the preview puts them (matrices), around the middle between the tanks"""
    T = Matrix.Translation; o = T(OFF); w = T((3.2, -.4, 0)); D = dict(Twin_Seal=[T((-1.55, 0, AX)), T((1.55, 0, AX)) @ RZ(PI)], Twin_Frame=[Matrix()], Twin_Wheel_1=[T((-.73, 0, AX)) @ RX(.9)], Twin_Wheel_2=[T((.73, 0, AX)) @ RX(.2)], Twin_Dog=[T((.115, 0, AX))], Twin_Fork=[T((.13, 0, .33)) @ RY(.056)], Stand=[o], Transfer_Box=[w])
    D['Stand_Start'] = [o @ T((x, .119, .941)) @ RX(q) for x, q in ((-.88, .35), (.88, -.35))]; D['Stand_Regulator'] = [o @ T((x, .098, .776)) @ RY(q) for x, q in ((-.47, -.35), (.47, .4))]; D['Stand_Couple'] = [o @ T((0, .085, .10)) @ RX(-.14)]
    D['Stand_Marker'] = [o @ BOARD @ T((x, 0, .30)) @ RY(q) for x, q in ((-.69, .4), (.69, 2.))]; D['Stand_Needle'] = [o @ BOARD @ T((x, 0, .30)) @ RY(q) for x, q in ((-.36, -2.), (.36, .7))]; D['Stand_Pointer'] = [o @ BOARD @ T((0, 0, .30)) @ RY(.8)]
    D['Transfer_Handle'] = [w @ T((.43, -.36, 1.27)) @ RY(2.3)]; D['Transfer_Blades'] = [w @ T((0, -.14, 1.12)) @ RX(.9)]; D['Transfer_Needle'] = [w @ T((.43, -.36, 1.90)) @ RY(-2.)]; D['Pilot'] = [T((4.3, -.4, 1.5))]; return D.get(name, [])
views_twin = [((-1.7, -2.9, 1.9), (.1, 0, 1.3), 50), ((.75, -1.0, 2.2), (.0, 0, 1.6), 55)]
lamps_twin = [(-1., -2.4, 3.2), (3., -2.6, 3.1), (0, 1.6, 3.3)]
STILL = ('Twin_Frame', 'Twin_Seal')      # these take baked light
