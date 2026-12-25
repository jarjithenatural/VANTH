"""Memory Station, Room 380: the motor-generator set and the desk it is run from.
The set stands on a plinth (station_rooms). Its axis runs along x, 1.06 m above the plinth; fronts look towards -y; origin: plinth top, middle.
Motor on the left (-x), coupling under a cage, generator, exciter on the right. Everything that turns is one part: Gen_Rotor."""
import random
from station_new import *
AZ = 1.06; G, GC, SP = 'green', 'machd', 'bright'
Xa = (1, 0, 0)
def ringlift(m, x, z, r=.05, mat='steelw'):
    """a lifting eye"""
    m.lathe([(.034, 0), (.034, .012), (.022, .022), (.022, .035)], (x, 0, z), (0, 0, 1), mat, 16); m.tube([(x, r * math.cos(t), z + .035 + r + r * math.sin(t)) for t in [2 * PI * i / 18 for i in range(19)]], .014, mat, 10)
def panel(m, x0, x1, z0, z1, y, mat, n=(3, 2), lv=None):
    """a bolted cover on a face at y"""
    m.box(x0, x1, y - .014, y, z0, z1, mat, .004, '+y'); k = m.keep; m.part(keep=False); nx, nz = n
    for i in range(nx):
        for j in range(nz):
            if i in (0, nx - 1) or j in (0, nz - 1): m.bolt((x0 + .03 + (x1 - x0 - .06) * i / max(1, nx - 1), y - .014, z0 + .03 + (z1 - z0 - .06) * j / max(1, nz - 1)), (0, -1, 0), .007, .006)
    if lv: E.louvres(m, *lv, y - .014, mat, .042)
    m.part(keep=k)
def base():
    """bedplate with its feet and holding-down bolts, oil tray, conduits. It does not move"""
    m = Mod('Gen_Base'); m.dens = .7
    for y in (-.60, .60):
        ibeam(m, (-2.45, y, .02), (2.72, y, .02), .20, .14, GC)
        for x in (-2.3, -1.15, 0, 1.15, 2.56):
            m.box(x - .12, x + .12, y - .14, y + .14, 0, .02, GC, .003, '-z'); m.part(keep=False); [m.bolt((x + i * .085, y + j * .105, .02), (0, 0, 1), .014, .03) for i, j in ((-1, -1), (1, 1), (-1, 1), (1, -1))]; m.part(keep=True)
    for x in (-2.38, -1.9, -.62, .34, 1.98, 2.62): ibeam(m, (x, -.55, .04), (x, .55, .04), .16, .12, GC)
    m.box(-2.40, 2.66, -.53, .53, .035, .045, 'dark', .002)                      # drip tray between the beams
    for x0, x1 in ((-1.98, -.44), (.36, 1.96)):                                   # raised pads: the machines stand on these
        for y in (-.46, .46): m.box(x0, x1, y - .10, y + .10, .22, .25, SP if False else GC, .004); m.part(keep=False); [m.bolt((x, y + .055, .25), (0, 0, 1), .016, .034, 'steelw') for x in (x0 + .09, x1 - .09)]; m.part(keep=True)
    m.box(2.06, 2.68, -.22, .22, .22, .60, GC, .010, '-z')                         # pedestal of the exciter
    for x in (2.12, 2.62): m.part(keep=False); [m.bolt((x, y, .60), (0, 0, 1), .012, .02) for y in (-.17, .17)]; m.part(keep=True)
    plate(m, -1.2, .12, .34, -.671, 'gen'); plate(m, 1.25, .12, .26, -.671, 'phases')
    for i, (x, z) in enumerate(((-1.62, .10), (-1.54, .10), (1.62, .10))): conduit(m, [(x, .60, .42), (x, .80, .42), (x, .80, -.24)], .026, 'galv')
    m.part(keep=False); m.tube(arc([(-.60, -.30, .50), (-.60, -.50, .46), (-.60, -.50, .06)], .06, 5), .009, 'copper', 8); m.tube(arc([(.40, -.30, .50), (.40, -.50, .46), (.40, -.50, .06)], .06, 5), .009, 'copper', 8)
    m.lathe([(0, 0), (.055, 0), (.055, .012), (.048, .12), (.044, .125)], (-.92, -.86, 0), (0, 0, 1), 'steelw', 20); return m          # a tin left under the drain
def body():
    """housings of motor, generator and exciter, terminal boxes, cage"""
    m = Mod('Gen_Body'); rnd = random.Random(9); o = (0, 0, AZ)
    # motor: finned
    r = .47; m.lathe([(.085, -.46), (.30, -.44), (.30, -.50), (.44, -.52), (.505, -.535), (.505, -.60), (r, -.605), (r, -1.80), (.505, -1.805), (.505, -1.87), (.48, -1.885)][::-1], o, Xa, G, 64); hexring(m, (-.52, 0, AZ), Xa, .468, 12, .011, .012); m.lathe([(.12, -.45), (.12, -.40), (.10, -.385), (.075, -.385)], o, Xa, GC, 32)
    for i in range(60):
        a = 2 * PI * i / 60; deg = math.degrees(a) % 360
        if 332 < deg or deg < 28 or 138 < deg < 222: continue      # the terminal box above, the feet below
        with m.at(m=RX(a, o)): m.part(); m.box(-1.79, -.62, -.0045, .0045, r - .004, r + .034, G, .0028, '-z')
    for y in (-1, 1):                                              # feet
        m.box(-1.86, -.56, *sorted((y * .36, y * .54)), .25, .285, G, .005)
        for x in (-1.82, -1.21, -.60): m.box(x - .012, x + .012, *sorted((y * .16, y * .50)), .285, .72, G, .003, '-z')
        m.part(keep=False); [m.bolt((x, y * .50, .285), (0, 0, 1), .016, .03, 'steelw') for x in (-1.7, -.72)]; m.part(keep=True)
    m.box(-1.55, -.85, -.17, .17, AZ + r - .03, AZ + r + .06, G, .006, '-z'); m.box(-1.52, -.88, -.20, .20, AZ + r + .06, AZ + r + .31, G, .010); m.box(-1.535, -.865, -.215, .215, AZ + r + .31, AZ + r + .325, G, .004); m.part(keep=False)
    [m.bolt((x, y, AZ + r + .325), (0, 0, 1), .009, .008) for x in (-1.49, -.91) for y in (-.17, .17)]; m.part(keep=True); plate(m, -1.2, AZ + r + .19, .24, -.20, 'hv')
    for x in (-1.62 + .30, -1.54 + .42): conduit(m, [(x, .20, AZ + r + .18), (x, .62, AZ + r + .18), (x, .80, AZ + r - .1), (x, .80, -.24)], .026, 'galv'); m.lathe([(.040, 0), (.040, .03), (.032, .036)], (x, .20, AZ + r + .18), (0, 1, 0), 'steelw', 16)
    ringlift(m, -.72, AZ + r + .0); ringlift(m, -1.72, AZ + r + .0)
    # fan cowl with a grille at its end
    m.lathe([(.44, -2.33), (.500, -2.33), (.515, -2.315), (.515, -1.86), (.500, -1.845)], o, Xa, G, 64); m.lathe([(.44, -2.33), (.44, -1.90), (0, -1.90)], o, Xa, 'void', 40)
    for k in range(7): m.part(keep=k % 2 == 0); q = .07 + .057 * k; m.tube([(-2.332, q * math.sin(t), AZ + q * math.cos(t)) for t in [2 * PI * i / 40 for i in range(41)]], .0045, 'steelw', 6)
    m.part(keep=True); [m.cyl((-2.336, 0, AZ), (-2.336, .455 * math.sin(t), AZ + .455 * math.cos(t)), .006, 'steelw', 8, 0, (0, 0)) for t in [PI / 3 * i + .3 for i in range(6)]]; m.lathe([(0, .012), (.055, .012), (.062, .004), (.062, 0)][::-1], (-2.33, 0, AZ), (-1, 0, 0), G, 24)
    # generator: ribbed housing
    R_ = .70; pr = [(.085, .34), (.26, .30), (.26, .34), (.52, .355), (.655, .40), (.735, .405), (.735, .47), (R_, .475)]
    for x in (.76, 1.16, 1.56): pr += [(R_, x - .024), (R_ + .035, x - .020), (R_ + .035, x + .020), (R_, x + .024)]
    pr += [(R_, 1.845), (.735, 1.85), (.735, 1.915), (.655, 1.92), (.52, 1.965), (.26, 1.98), (.26, 2.02), (.085, 2.0)]; m.lathe(pr, o, Xa, G, 72)
    for x, n in ((.405, -1), (1.915, 1)): hexring(m, (x, 0, AZ), (n, 0, 0), .695, 16, .013, .014)
    for s, x in ((-1, .345), (1, 1.974)):                          # ventilation slots in the end shields
        for i in range(10):
            a = 2 * PI * (i + .5) / 10
            if math.cos(a) < -.6: continue
            with m.at(m=RX(a, o)): m.part(keep=False); m.box(x - .006, x + .006, -.085, .085, .30, .47, GC, .003); [m.box(x + s * .006 - .001, x + s * .006 + .001, -.070, .070, .32 + .029 * j, .333 + .029 * j, 'void', 0) for j in range(5)]
    m.part(keep=True)
    for y in (-1, 1):                                              # feet
        m.box(.48, 1.84, *sorted((y * .34, y * .56)), .25, .295, G, .006)
        for x in (.52, .96, 1.36, 1.80): m.box(x - .014, x + .014, *sorted((y * .20, y * .53)), .295, .62, G, .003, '-z')
        m.part(keep=False); [m.bolt((x, y * .515, .295), (0, 0, 1), .018, .036, 'steelw') for x in (.62, 1.16, 1.70)]; m.part(keep=True)
        # service covers on both sides, on a frame that stands off the round housing
        m.box(.80, 1.52, *sorted((y * .55, y * .765)), AZ - .30, AZ + .24, G, .008); 
        with m.at(m=RZ(0 if y < 0 else PI, (1.16, 0, 0))): panel(m, -.33, .33, AZ - .27, AZ + .21, -.765, G, (4, 3), (-.25, .02, AZ - .22, AZ + .16)); E.fastener(m, .27, AZ - .02, -.779); plate(m, .15, AZ + .06, .19, -.779, 'nameplate' if y < 0 else 'hv')
    # outlet hood on top, terminal box behind it
    m.box(.60, 1.06, -.26, .26, AZ + R_ - .06, AZ + R_ + .26, G, .010, '-z'); [m.box(.592, .60, -.20, .20, AZ + R_ + .06 + i * .038, AZ + R_ + .078 + i * .038, 'void', 0) for i in range(5)]
    with m.at((.83, 0, 0)): E.louvres(m, -.19, .19, AZ + R_ + .05, AZ + R_ + .23, -.26, G, .042)
    m.box(1.22, 1.78, -.21, .21, AZ + R_ - .05, AZ + R_ + .36, G, .010, '-z'); m.box(1.205, 1.795, -.225, .225, AZ + R_ + .36, AZ + R_ + .375, G, .004); panel(m, 1.26, 1.74, AZ + R_ + .06, AZ + R_ + .33, -.21, G, (3, 2)); plate(m, 1.50, AZ + R_ + .20, .20, -.224, 'hv')
    for x in (1.34, 1.46, 1.58): conduit(m, [(x, .21, AZ + R_ + .20), (x, .66, AZ + R_ + .20), (x, .90, AZ + R_ - .05), (x, .90, -.24)], .034, 'galv', .16); m.lathe([(.050, 0), (.050, .035), (.040, .042)], (x, .21, AZ + R_ + .20), (0, 1, 0), 'steelw', 16)
    ringlift(m, 1.14, AZ + R_ + .034); ringlift(m, .54, AZ + R_ - .002)
    # exciter: open at the sides, its brushes to be seen
    m.lathe([(.05, 2.02), (.26, 2.02), (.275, 2.03), (.275, 2.13), (.26, 2.14), (.235, 2.14), (.235, 2.03)], o, Xa, G, 44); m.lathe([(.235, 2.50), (.235, 2.40), (.26, 2.40), (.275, 2.41), (.275, 2.55), (.24, 2.60), (.13, 2.61), (.13, 2.66), (.06, 2.67)], o, Xa, G, 44); hexring(m, (2.605, 0, AZ), Xa, .19, 6, .010, .010)
    for a in (.25 * PI, .75 * PI, 1.25 * PI, 1.75 * PI):
        with m.at(m=RX(a, o)): m.part(); m.box(2.12, 2.42, -.045, .045, .238, .268, G, .004)
    for a in (0, .5 * PI, 1.5 * PI):
        with m.at(m=RX(a, o)): m.part(keep=False); m.box(2.16, 2.36, -.02, .02, .165, .215, 'brass', .003); m.box(2.18, 2.34, -.012, .012, .148, .168, 'black', .001); m.cyl((2.12, 0, .225), (2.42, 0, .225), .007, SP, 10, 0, (0, 0)); m.tube(arc([(2.26, .02, .20), (2.26, .06, .23), (2.14, .07, .22)], .02, 4), .004, 'red', 6)
    m.part(keep=True); m.box(2.10, 2.62, -.16, .16, .60, AZ - .235, G, .008, '-z')
    # cage over the coupling: hoops and flat bars on two brackets
    q = .30; A = [PI * 1.22 * (i / 20 - .5) for i in range(21)]
    for x in (-.375, 0., .275):
        for a, b in zip(A, A[1:]):
            P = [V((x + e, q * math.sin(t), AZ + q * math.cos(t))) for t, e in ((a, -.014), (a, .014), (b, .014), (b, -.014))]; N = [V((0, math.sin(t), math.cos(t))) for t in (a, a, b, b)]; m.part(); m.poly(P, N, [(0, a), (.03, a), (.03, b), (0, b)], 'yellow'); m.poly([p - V((0, *(V((math.sin(t), math.cos(t))) * .005))) for p, t in zip(P, (a, a, b, b))], [-n for n in N], [(0, a), (.03, a), (.03, b), (0, b)], 'yellow')
    for i in range(1, 20): t = A[i]; m.cyl((-.385, (q - .004) * math.sin(t), AZ + (q - .004) * math.cos(t)), (.285, (q - .004) * math.sin(t), AZ + (q - .004) * math.cos(t)), .0055, 'yellow', 8, 0, (0, 0))
    for y in (-1, 1): m.box(-.385, .285, *sorted((y * .272, y * .292)), .22, AZ - .11, 'yellow', .003, '-z') if False else [m.box(x - .015, x + .015, *sorted((y * .278, y * .298)), .24, AZ - .10, 'yellow', .003, '-z') for x in (-.375, .275)]
    # greasers
    m.part(keep=False)
    for x, z in ((-.45, AZ + .30), (.33, AZ + .26), (2.0, AZ + .26)): m.cyl((x, 0, z), (x, 0, z + .05), .007, 'brass', 10); m.lathe([(.018, .05), (.018, .078), (.012, .085), (0, .086)], (x, 0, z), (0, 0, 1), 'brass', 14)
    m.part(keep=True); return m
def rotor():
    """what turns: fan, shafts, coupling, commutator, the shaft end. Origin: the axis, middle of the coupling's gap"""
    m = Mod('Gen_Rotor'); m.cyl((-2.18, 0, 0), (2.70, 0, 0), .048, SP, 28, .004); m.lathe([(.05, -.215), (.095, -.21), (.095, -.13), (.205, -.125), (.21, -.12), (.21, -.055), (.205, -.05), (.05, -.05)], (0, 0, 0), Xa, GC, 44); m.lathe([(.05, -.034), (.205, -.034), (.21, -.029), (.21, .036), (.205, .041), (.095, .046), (.095, .126), (.05, .131)], (0, 0, 0), Xa, GC, 44); m.cyl((-.052, 0, 0), (-.032, 0, 0), .165, 'rubber', 32, 0, (0, 0))
    for i in range(8): a = 2 * PI * i / 8; m.part(keep=False); m.cyl((-.145, .165 * math.sin(a), .165 * math.cos(a)), (.060, .165 * math.sin(a), .165 * math.cos(a)), .010, SP, 8, .001)
    m.part(keep=True); m.lathe([(.21005, -.10), (.2106, -.10), (.2106, -.075), (.21005, -.075)], (0, 0, 0), Xa, 'yellow', 44); m.box(-.055, -.048, -.022, .022, .06, .20, 'white', 0)
    for i in range(7):                                             # fan
        a = 2 * PI * i / 7
        with m.at(m=RX(a)): m.part(); m.quad((-2.24, -.07, .10), (-2.10, .07, .10), (-2.08, .11, .42), (-2.26, -.11, .42), 'steelw'); m.quad((-2.258, -.11, .42), (-2.078, .11, .42), (-2.098, .07, .10), (-2.238, -.07, .10), 'steelw')
    m.lathe([(.05, -2.25), (.11, -2.245), (.115, -2.09), (.05, -2.08)], (0, 0, 0), Xa, GC, 28); m.cyl((2.15, 0, 0), (2.37, 0, 0), .148, 'copper', 48, .003); m.lathe([(.05, 2.37), (.12, 2.37), (.12, 2.42), (.05, 2.42)], (0, 0, 0), Xa, 'dark', 32)
    for i in range(48):
        with m.at(m=RX(2 * PI * i / 48)): m.part(keep=False); m.box(2.152, 2.368, -.0012, .0012, .1475, .1488, 'black', 0, '-z')
    m.part(keep=True); m.box(2.7005, 2.7015, -.006, .006, 0, .044, 'white', 0); return m
# ------------------------------------------------------------------------------------------------ the desk
TILT = math.radians(14); PY, PZ = .30, 1.00
def desk():
    """control desk, 1.9 m wide. Origin: floor, middle, front. Board tilted back 14 degrees from (0, .30, 1.00)"""
    m = Mod('Desk'); C_ = 'beige'; w = .95
    m.box(-w + .04, w - .04, .06, .55, 0, .10, 'dark', .003, '-z+z'); m.box(-w, w, .03, .58, .10, .90, C_, .010, '-z+z'); m.part(keep=False)
    for i in range(3): x0 = -w + .03 + i * .63; m.box(x0, x0 + .60, .012, .03, .13, .86, C_, .005, '+y'); E.fastener(m, x0 + .55, .50, .012); [E.hinge(m, x0 + .004, z, .014) for z in (.24, .75)]; (E.louvres(m, x0 + .10, x0 + .50, .17, .34, .012, C_, .042) if i != 1 else None)
    m.part(keep=True); P = [(-.03, .885), (-.018, .925), (0, .935), (PY, 1.00), (PY, .90), (-.018, .885)]; m.extr([(-y, z) for y, z in P], (w + .015, 0, 0), (-w - .015, 0, 0), (0, 0, 1), C_, (1, 1)); s = math.atan2(.065, PY)
    P = [(.27, .885), (.27, .990), (PY, .999), (.455, .959), (.576, .930), (.576, .885)]; m.extr([(-y, z) for y, z in P], (w - .004, 0, 0), (-w + .004, 0, 0), (0, 0, 1), C_, (1, 1))      # closes the cabinet behind the slope and carries the board
    with m.at(m=Matrix.Translation((0, 0, .935)) @ Matrix.Rotation(s, 4, 'X')):       # on the slope
        t = .003; m.box(-.55, -.33, .05, .27, 0, t, 'steelw', .001, '-z'); m.lathe([(.075, 0), (.075, .012), (.066, .018), (.030, .018), (.030, .03)], (-.44, .16, t), (0, 0, 1), 'dark', 32)
        for a, n in ((-.9, 0), (.35, 1)): m.box(-.44 + .092 * math.sin(a) - .004, -.44 + .092 * math.sin(a) + .004, .16 + .092 * math.cos(a) - .004, .16 + .092 * math.cos(a) + .004, t, t + .001, 'white' if n else 'red', 0, '-z')
        pic(m, (-.51, .012, .0008), (-.37, .012, .0008), (-.37, .045, .0008), (-.51, .045, .0008), 'start', (0, .1, 1, .9))
        m.box(.36, .60, .03, .28, 0, t, 'steelw', .001, '-z'); m.box(.464, .496, .045, .265, t, .022, 'dark', .004, '-z'); m.box(.475, .485, .06, .25, .022, .0225, 'void', 0, '-z'); pic(m, (.385, .008, .0008), (.575, .008, .0008), (.575, .029, .0008), (.385, .029, .0008), 'liftf', (0, .1, 1, .9))
        m.part(keep=False); [m.bolt((x, y, t), (0, 0, 1), .005, .003, 'steel', False) for x, y in ((-.54, .06), (-.34, .06), (-.54, .26), (-.34, .26), (.37, .04), (.59, .04), (.37, .27), (.59, .27))]; m.part(keep=True)
        # an open log and a pencil: the last watch left them
        pic(m, (-.20, .035, .010), (.00, .030, .004), (.00, .255, .004), (-.20, .26, .010), 'log'); pic(m, (.00, .030, .004), (.20, .028, .010), (.20, .258, .010), (.00, .255, .004), 'grid'); m.box(-.205, .205, .026, .262, 0, .0035, 'dark', .001, '-z'); m.cyl((.06, .06, .016), (.17, .12, .016), .0038, 'yellow', 6, 0)
    with m.at(m=Matrix.Translation((0, PY, PZ)) @ Matrix.Rotation(-TILT, 4, 'X')):
        m.box(-w, w, 0, .16, 0, .46, C_, .010); m.box(-w - .012, w + .012, -.05, .17, .46, .472, C_, .004); m.part(keep=False); [m.bolt((x, 0, z), (0, -1, 0), .006, .004, 'steel', False) for x in (-w + .03, -.32, .32, w - .03) for z in (.03, .43)]; m.part(keep=True)
        for x, k in ((-.66, 'g_hz'), (-.22, 'g_rpm'), (.22, 'g_volt'), (.66, 'g_amp')): gauge(m, x, .27, 0, .115, k)
        for x, k in ((-.66, 'mains'), (-.22, 'gen'), (.22, 'exc'), (.66, 'liftf')): bezel(m, x - .115, .075, 0); plate(m, x + .025, .075, .17, 0, k)
    m.box(-w + .02, w - .02, .57, .575, .16, .84, C_, .003); return m
def key():
    """the start switch: a pistol grip on a dial; origin on the plate, turns around z"""
    m = Mod('Desk_Start'); m.lathe([(.024, 0), (.024, .05), (.020, .058), (0, .058)], (0, 0, 0), (0, 0, 1), SP, 24); m.box(-.012, .012, -.038, .085, .040, .072, 'black', .009); m.box(-.002, .002, .055, .083, .0722, .0726, 'white', 0, '-z'); return m
def lever():
    """the feeder lever; origin: pivot .05 under the plate; stands up, turns around x"""
    m = Mod('Desk_Feeder'); m.box(-.004, .004, -.012, .012, 0, .20, SP, .002); m.lathe([(.009, .195), (.017, .200), (.0205, .215), (.0205, .275), (.017, .290), (.008, .297), (0, .298)], (0, 0, 0), (0, 0, 1), 'red', 24); return m
def gen(): return [base(), body(), rotor()]
STILL = ('Gen_Base', 'Gen_Body')
def at_gen(name): T = Matrix.Translation; return dict(Gen_Base=[T((0, 0, .22))], Gen_Body=[T((0, 0, .22))], Gen_Rotor=[T((0, 0, .22 + AZ))]).get(name, [])
views_gen = [((-3.6, -2.2, 1.9), (-.6, 0, 1.2), 55), ((3.6, -1.9, 1.8), (1.3, 0, 1.3), 55)]
lamps_gen = [(-1.6, -2.6, 4.2), (1.9, -2.4, 4.2), (0, 2.4, 4.2)]
