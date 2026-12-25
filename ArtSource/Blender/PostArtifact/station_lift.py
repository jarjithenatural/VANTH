"""Memory Station, Room 380: the freight lift in the east wall. Two leaves that meet in the middle: one goes up, one sinks.
Origin of every part: floor, middle of the opening, face of the wall (y = 0; the room is at -y, the shaft at +y). Opening 2.70 x 2.64 m, wall .34 thick."""
from station_new import *
W2, H = 1.35, 2.64; D0, D1 = .375, .430        # half the opening, its height; the plane the leaves run in
L, LI, FR, SP = 'lift', 'liftin', 'machd', 'bright'
def stripes(m, x0, x1, z0, z1, y, step=.16):
    """hazard stripes on a strip that faces -y"""
    m.quad((x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1), 'yellow'); h = z1 - z0; x = x0 - h; k = m.keep; m.part(keep=False)
    while x < x1:
        P = [(x, z0), (x + step / 2, z0), (x + step / 2 + h, z1), (x + h, z1)]; P = [(min(max(a, x0), x1), b) for a, b in P]
        if P[1][0] - P[0][0] + P[2][0] - P[3][0] > .004: m.quad(*[(a, y - .0006, b) for a, b in P], 'black')
        x += step
    m.part(keep=k)
def vstripes(m, x0, x1, z0, z1, y, step=.18):
    """the same on a narrow upright strip"""
    m.quad((x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1), 'yellow'); w = x1 - x0; z = z0 - w; k = m.keep; m.part(keep=False)
    while z < z1:
        c = lambda v: min(max(v, z0), z1); P = [(x0, c(z)), (x1, c(z + w)), (x1, c(z + w + step / 2)), (x0, c(z + step / 2))]
        if abs(P[2][1] - P[1][1]) + abs(P[3][1] - P[0][1]) > .004: m.quad(*[(a, y - .0006, b) for a, b in P], 'black')
        z += step
    m.part(keep=k)
def leaf(name, z0, z1, up):
    m = Mod(name); w = W2 - .025; m.box(-w, w, D0 + .018, D0 + .024, z0, z1, L, .001); m.box(-w, w, D1 - .006, D1, z0, z1, L, .001)
    for a, b in ((z0, z0 + .10), (z1 - .10, z1)): m.box(-w, w, D0, D1 + .004, a, b, L, .005)
    for s in (-1, 1): m.box(*sorted((s * w, s * (w - .09))), D0, D1 + .004, z0 + .1, z1 - .1, L, .005); [m.lathe([(.0, 0), (.032, 0), (.032, .02), (0, .02)], (s * (w + .004), (D0 + D1) / 2, z), (s, 0, 0), SP, 18) for z in (z0 + .14, z1 - .14)]
    for i in range(1, 8):          # pressed ribs
        x = -w + 2 * w * i / 8
        if up and i == 4: continue
        m.extr([(-.045, 0), (.045, 0), (.028, .017), (-.028, .017)], (x, D0 + .018, z0 + .10), (x, D0 + .018, z1 - .10), (0, -1, 0), L, (0, 0)); m.box(x - .03, x + .03, D1, D1 + .014, z0 + .10, z1 - .10, L, .005, '-y-z+z')
    m.part(keep=False)
    for i in range(12): x = -w + .08 + (2 * w - .16) * i / 11; [m.bolt((x, D0, z), (0, -1, 0), .007, .005) for z in (z0 + .03 if up else z0 + .05, z1 - .05 if up else z1 - .03)]
    m.part(keep=True); e = z0 if up else z1; a, b = (e + .001, e + .075) if up else (e - .075, e - .001); stripes(m, -w, w, a, b, D0 - .0008); m.box(-w, w, D0 + .004, D1 - .004, *((e - .012, e) if up else (e, e + .002)), 'rubber', .002)
    if up:                         # a small wired window
        zc = (z0 + z1) / 2; m.box(-.24, .24, D0 - .004, D0 + .02, zc - .17, zc + .17, FR, .005); m.box(-.20, .20, D0 - .0046, D0 - .004, zc - .13, zc + .13, 'black', 0); m.part(keep=False)
        for i in range(1, 12): x = -.20 + .40 * i / 12; m.box(x - .0006, x + .0006, D0 - .005, D0 - .0046, zc - .13, zc + .13, 'steelw', 0)
        for i in range(1, 8): z = zc - .13 + .26 * i / 8; m.box(-.20, .20, D0 - .005, D0 - .0046, z - .0006, z + .0006, 'steelw', 0)
        [m.bolt((sx * .22, D0 - .004, zc + sz * .15), (0, -1, 0), .006, .004) for sx in (-1, 1) for sz in (-1, 1)]; m.part(keep=True); plate(m, .78, z0 + .26, .26, D0 + .001, 'doors')
        m.tube(arc([(-.80, D0 + .004, z0 + .13), (-.80, D0 - .055, z0 + .15), (-.80, D0 - .055, z0 + .37), (-.80, D0 + .004, z0 + .39)], .03, 5), .012, SP, 12)
    else: m.tube(arc([(-.80 - .17, D0 + .004, z1 - .20), (-.80 - .15, D0 - .055, z1 - .20), (-.80 + .15, D0 - .055, z1 - .20), (-.80 + .17, D0 + .004, z1 - .20)], .03, 5), .012, SP, 12)
    return m
def front():
    """frame, sill, dial, call station, and the motor with its chains above"""
    m = Mod('Lift_Front')
    for s in (-1, 1):
        a, b = W2, W2 + .19; m.box(*sorted((s * a, s * b)), -.055, .0, 0, H + .02, FR, .008, '-z+y'); m.box(*sorted((s * (a - .004), s * a)), -.05, .34, 0, H, FR, .002, '-z'); vstripes(m, *sorted((s * (a + .03), s * (b - .03))), .02, 1.10, -.0556)
        m.box(*sorted((s * (a - .055), s * (a - .004))), .345, .368, 0, H, SP, .003, '-z'); m.box(*sorted((s * (a - .055), s * (a - .004))), .437, .460, 0, H, SP, .003, '-z')           # the rails the leaves run between
        m.part(keep=False); [m.bolt((s * x, -.055, z), (0, -1, 0), .011, .010) for z in (1.3, 1.9, 2.5) for x in (a + .035, b - .035)]; [m.bolt((s * a - s * .004, y, z), (-s, 0, 0), .008, .007) for z in (.3, 1.3, 2.3) for y in (.08, .24)]; m.part(keep=True)
        m.box(*sorted((s * (b + .03), s * (b + .13))), -.075, 0, H - .45, 3.86, FR, .006, '+y'); m.part(keep=False); [m.bolt((s * (b + .08), -.075, z), (0, -1, 0), .007, .006) for z in (H - .40, 2.9, 3.4, 3.8)]; m.part(keep=True)      # chain guards
    m.box(-W2 - .19, W2 + .19, -.055, 0, H + .02, H + .24, FR, .008, '+y'); m.box(-W2, W2, -.05, .34, H - .004, H, FR, .002); m.part(keep=False); [m.bolt((x, -.055, z), (0, -1, 0), .011, .010) for x in (-1.45, -.95, .95, 1.45) for z in (H + .06, H + .20)]; m.part(keep=True); plate(m, 0, H + .13, .92, -.056, 'lift')
    # sill: worn plate with ribs, and the slot the lower leaf goes into
    m.box(-W2 - .19, W2 + .19, -.30, .362, -.01, .008, SP, .003, '-z'); m.box(-W2, W2, .362, .452, -.012, .001, 'void', 0); m.box(-W2, W2, .452, .53, -.01, .008, SP, .002, '-z'); m.part(keep=False)
    for i in range(9): y = -.26 + i * .072; m.box(-W2 + .02, W2 - .02, y - .006, y + .006, .008, .0115, SP, .0015, '-z')
    m.part(keep=True)
    # the dial over the door
    z0, z1 = H + .30, H + .72; m.box(-.46, .46, -.16, 0, z0, z1, FR, .012, '+y'); w, h = .56, .336; m.box(-w / 2 - .02, w / 2 + .02, -.168, -.16, z0 + .03, z0 + .05 + h, SP, .003, '+y'); pic(m, (-w / 2, -.1686, z0 + .04), (w / 2, -.1686, z0 + .04), (w / 2, -.1686, z0 + .04 + h), (-w / 2, -.1686, z0 + .04 + h), 'floors'); m.part(keep=False); [m.bolt((x, -.16, z), (0, -1, 0), .007, .005) for x in (-.43, .43) for z in (z0 + .03, z1 - .03)]; m.part(keep=True)
    for s in (-1, 1): bezel(m, s * .375, z0 + .21, -.16, .024)
    # operator: motor, gear, shaft with two sprockets, and the chains
    y = -.21; zc = 3.86; m.box(-1.0, .62, -.30, 0, 3.56, 3.60, FR, .004); [m.box(x - .02, x + .02, -.28, 0, 3.40, 3.56, FR, .003, '+y+z') for x in (-.9, -.2, .52)]
    m.box(-.18, .30, -.33, -.06, 3.60, 4.02, L, .016, '-z'); m.lathe([(0, 0), (.10, 0), (.115, .012), (.115, .05), (.07, .06)], (.06, -.33, 3.80), (0, -1, 0), L, 28); hexring(m, (.06, -.38, 3.80), (0, -1, 0), .092, 6, .007, .006); plate(m, .06, 3.965, .20, -.3306, 'nameplate', screws=False)
    m.lathe([(0, -.86), (.12, -.86), (.135, -.845), (.135, -.72), (.128, -.715), (.128, -.24), (.145, -.235), (.145, -.18)], (0, y, 3.79), (1, 0, 0), L, 36)
    for i in range(28):
        with m.at(m=RX(2 * PI * i / 28, (0, y, 3.79))): m.part(); m.box(-.70, -.26, -.003, .003, .124, .148, L, .001, '-z-x+x')
    m.box(-.58, -.40, -.10, -.02, 3.60, 3.70, FR, .004); m.cyl((-1.60, -.045, zc), (1.60, -.045, zc), .020, SP, 20, .002)
    for x in (-1.30, -.55, .75, 1.30): m.box(x - .035, x + .035, -.10, 0, zc - .06, zc + .06, FR, .006, '+y'); m.part(keep=False); [m.bolt((x, -.10, zc + q), (0, -1, 0), .007, .006) for q in (-.04, .04)]; m.part(keep=True)
    for s in (-1, 1):
        x = s * (W2 + .27); m.lathe([(0, -.012), (.085, -.012), (.092, -.004), (.092, .004), (.085, .012), (0, .012)], (x, -.045, zc), (1, 0, 0), SP, 28)
        for e in (-1, 1): m.box(x - .007, x + .007, -.045 + e * .088 - .004, -.045 + e * .088 + .004, 3.85 - .02, zc, 'steelw', .001)
    # call station on the right, with its pipe
    x = W2 + .52; m.box(x - .11, x + .11, -.075, 0, 1.00, 1.46, 'grey', .010, '+y'); m.box(x - .098, x + .098, -.079, -.075, 1.012, 1.448, 'grey', .002, '+y'); plate(m, x, 1.385, .14, -.079, 'liftB' if False else 'call', screws=False); m.lathe([(.036, 0), (.036, .006), (.030, .012), (.0265, .012), (.0265, .001), (0, .001)], (x, -.079, 1.23), (0, -1, 0), SP, 28); bezel(m, x - .045, 1.09, -.079); bezel(m, x + .045, 1.09, -.079)
    m.part(keep=False); [m.bolt((x + a * .085, -.079, 1.23 + b * .20), (0, -1, 0), .005, .004, 'steel', False) for a in (-1, 1) for b in (-1, 1)]; m.part(keep=True); conduit(m, [(x, -.035, 1.46), (x, -.035, 3.14), (.46, -.035, 3.14)], .014, 'galv', .10); [m.box(x - .028, x + .028, -.052, 0, z - .010, z + .010, 'galv', .002, '+y') for z in (1.7, 2.5)]
    plate(m, -W2 - .52, 1.62, .34, -.002, 'liftB'); plate(m, -W2 - .52, 1.40, .22, -.002, 'hv'); return m
def button():
    """green push button; origin on its panel, facing -y; goes in by .008 (turned into a tilt of nothing: the script slides it)"""
    m = Mod('Lift_Button'); m.lathe([(.0255, 0), (.0255, .014), (.0225, .0185), (0, .020)], (0, 0, 0), (0, -1, 0), 'green', 28); return m
def car():
    """the car, .53 to 2.98 behind the wall's face, 2.6 m wide, 2.42 m high inside"""
    m = Mod('Lift_Car'); w, y0, y1, h = 1.30, .53, 2.98, 2.42; m.dens = .8
    m.quad((-w, y0, .004), (w, y0, .004), (w, y1, .004), (-w, y1, .004), 'steelw'); m.part(keep=False)
    for i in range(12): x = -w + .11 + i * .2164; m.box(x - .045, x + .045, y0 + .05, y1 - .03, .004, .0085, 'steelw', .002, '-z')
    m.part(keep=True); n = 5
    def wall(P, u, k, N):
        """panels between pilasters; P: start on the floor, u: direction, N: towards the inside"""
        P, u, N = V(P), V(u), V(N); q = lambda a, b, z: tuple(P + u * a + N * b + V((0, 0, z))); w_ = k
        for i in range(n):
            a, b = w_ * i / n, w_ * (i + 1) / n; m.quad(q(a, 0, 0), q(b, 0, 0), q(b, 0, h), q(a, 0, h), LI) if (V(q(b, 0, 0)) - V(q(a, 0, 0))).cross(V((0, 0, 1))).dot(N) > 0 else m.quad(q(b, 0, 0), q(a, 0, 0), q(a, 0, h), q(b, 0, h), LI)
        for i in range(n + 1):
            a = min(max(w_ * i / n, .03), w_ - .03); c0, c1 = V(q(a - .028, 0, 0)), V(q(a + .028, .018, h)); m.box(c0.x, c1.x, c0.y, c1.y, 0, h, LI, .004, '-z+z')
        for z, t, r, mt in ((.0, .12, .024, 'dark'), (.34, .18, .050, 'wood'), (.92, .18, .050, 'wood'), (h - .10, .10, .024, LI)): c0, c1 = V(q(.0, 0, 0)), V(q(w_, r, 0)); m.box(c0.x, c1.x, c0.y, c1.y, z, z + t, mt, .006)
        m.part(keep=False)
        for i in range(n):
            for z in (.43, 1.01): c = V(q(w_ * (i + .5) / n, .050, z)); m.bolt(c, N, .010, .003, 'steelw', False)
        m.part(keep=True)
    wall((-w, y1, 0), (1, 0, 0), 2 * w, (0, -1, 0)); wall((-w, y0 + .02, 0), (0, 1, 0), y1 - y0 - .02, (1, 0, 0)); wall((w, y0 + .02, 0), (0, 1, 0), y1 - y0 - .02, (-1, 0, 0))
    m.quad((-w, y0, h), (-w, y1, h), (w, y1, h), (w, y0, h), LI); m.box(-.75, .75, 1.60, 1.90, h - .07, h, FR, .008, '+z'); [m.box(x - .03, x + .03, y0 + .02, y1 - .02, h - .035, h, LI, .004, '+z') for x in (-1.0, 1.0)]; m.box(-.10, .10, .75, .95, h - .03, h, FR, .004, '+z'); [m.box(-.08 + i * .032, -.064 + i * .032, .77, .93, h - .0305, h - .03, 'void', 0) for i in range(5)]
    for s in (-1, 1): m.box(*sorted((s * w, s * (w - .05))), y0, y0 + .05, 0, h, FR, .006, '-z')
    m.box(-w, w, y0, y0 + .05, h - .09, h, FR, .006)
    m.dens = 1.                                   # the panel in the car, on the side wall to the left as one looks in
    with m.at(m=Matrix.Translation((-w + .018, 1.05, 0)) @ Matrix.Rotation(PI / 2, 4, 'Z')):
        m.box(-.15, .15, -.055, 0, 1.12, 1.80, 'grey', .010, '+y'); m.box(-.138, .138, -.059, -.055, 1.132, 1.788, 'grey', .002, '+y'); plate(m, 0, 1.735, .20, -.059, 'liftB', screws=False); m.lathe([(.036, 0), (.036, .006), (.030, .012), (.0265, .012), (.0265, .001), (0, .001)], (0, -.059, 1.40), (0, -1, 0), SP, 28); plate(m, 0, 1.325, .11, -.059, 'doors', screws=False); bezel(m, -.05, 1.56, -.059); bezel(m, .05, 1.56, -.059)
        for i in range(3): m.lathe([(.017, 0), (.017, .008), (.013, .012), (0, .013)], (-.07 + i * .07, -.059, 1.22), (0, -1, 0), 'black', 18)
        conduit(m, [(0, -.03, 1.80), (0, -.03, 2.42)], .012, 'galv')
    plate(m, 0, 1.62, .34, y1 - .001, 'liftB') if False else None
    # the shaft around it, only seen through the gaps
    a, b, t = W2 + .001, .341, 2.72; m.dens = .1
    for s in (-1, 1): P = [(s * a, b, -.02), (s * a, y0 + .06, -.02), (s * a, y0 + .06, t), (s * a, b, t)]; m.quad(*(P if s < 0 else P[::-1]), 'void'); m.quad(*(P if s > 0 else P[::-1]), 'void')
    m.quad((-a, b, t), (-a, y0 + .06, t), (a, y0 + .06, t), (a, b, t), 'void'); m.dens = 1.; return m
def lift(): return [front(), leaf('Lift_Upper', H / 2 + .006, H + .02, True), leaf('Lift_Lower', .002, H / 2 - .006, False), button(), car(), needle('Lift_Needle', .20, .16, .009)]
STILL = ('Lift_Front', 'Lift_Car')
def at_lift(name):
    T = Matrix.Translation; o = T((0, 0, 0)); f = T((4.2, 0, 0)); u = 1.32
    return dict(Lift_Front=[o, f], Lift_Upper=[o, f @ T((0, 0, u * .7))], Lift_Lower=[o, f @ T((0, 0, -u * .7))], Lift_Button=[o @ T((W2 + .52, -.080, 1.23)), f @ T((-1.3 + .018 + .060, 1.05, 1.40)) @ RZ(PI / 2)], Lift_Car=[o, f], Lift_Needle=[o @ T((0, -.153, H + .34 + .0336 * 1.0 + .0)) @ RY(-.3)]).get(name, [])
views_lift = [((-.7, -4.2, 1.65), (.1, 0, 1.75), 60), ((1.2, -1.6, 1.62), (.9, 0, 1.35), 60), ((4.1, -1.7, 1.62), (4.2, 1.6, 1.25), 70), ((-.5, -2.3, 2.2), (0, 0, 3.4), 60)]
lamps_lift = [(-1., -2.6, 4.6), (2.4, -2.4, 4.6), (4.2, 1.75, 2.30), (4.2, -2.4, 4.6)]
