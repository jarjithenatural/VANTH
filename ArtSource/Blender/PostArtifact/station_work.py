"""Memory Station, Room 380: what forty years of keeping the place running leave behind. Shelves, cabinets, files, binders, papers, terminal, bench.
Fronts look towards -y, origins: floor or table top, middle of the footprint. All on one 4K set (station_hero.py, set 'work')."""
import random
from station_new import *
SP = 'steelw'
def feet(m, w, d, r=.022, mat='rubber'): k = m.keep; m.part(keep=False); [m.cyl((x, y, 0), (x, y, .02), r, mat, 12, .003, (0, 1)) for x in (-w, w) for y in (-d, d)]; m.part(keep=k)
def shelf():
    """slotted-angle shelving, 1.00 x .46 x 2.05"""
    m = Mod('Work_Shelf'); w, d, h = .50, .23, 2.05; G = 'grey'
    for sx in (-1, 1):
        for sy in (-1, 1):
            m.box(*sorted((sx * w, sx * (w - .038))), *sorted((sy * d, sy * (d - .003))), .012, h, G, .001); m.box(*sorted((sx * w, sx * (w - .003))), *sorted((sy * d, sy * (d - .038))), .012, h, G, .001); m.box(*sorted((sx * (w + .006), sx * (w - .045))), *sorted((sy * (d + .006), sy * (d - .045))), 0, .012, 'dark', .002)
            m.part(keep=False)
            for i in range(20): z = .07 + i * .10; m.box(sx * (w - .019) - .004, sx * (w - .019) + .004, *sorted((sy * d, sy * (d + .0006))), z - .012, z + .012, 'void', 0)
            m.part(keep=True)
    for i, z in enumerate((.12, .58, 1.04, 1.50, 1.98)):
        m.box(-w + .003, w - .003, -d + .003, d - .003, z - .0015, z, G, 0); m.box(-w + .003, w - .003, -d + .003, d - .003, z - .0035, z - .0025, G, 0)
        for y in (-d + .0025, d - .0045): m.box(-w + .003, w - .003, y, y + .002, z - .036, z, G, .0008)
        m.part(keep=False); [m.bolt((sx * (w - .019), sy * d, z - .018), (0, sy, 0), .006, .005, 'steel') for sx in (-1, 1) for sy in (-1, 1)]; m.part(keep=True)
    for a, b in (((-w + .01, d - .002, .15), (w - .01, d - .002, 1.95)), ((w - .01, d - .001, .15), (-w + .01, d - .001, 1.95))):      # cross brace at the back
        m.extr([(-.012, 0), (.012, 0), (.012, .002), (-.012, .002)], a, b, (0, 1, 0), G, (1, 1))
    pic(m, (-.09, -d + .0018, 1.985 - .034), (.09, -d + .0018, 1.985 - .034), (.09, -d + .0018, 1.985 - .006), (-.09, -d + .0018, 1.985 - .006), 'exc', (0, .1, 1, .9)) if False else None; return m
def cabinet():
    """two-door steel cabinet, .95 x .45 x 1.95"""
    m = Mod('Work_Cabinet'); w, d, h = .475, .225, 1.95; G = 'green'; m.box(-w + .02, w - .02, -d + .03, d, 0, .06, 'dark', .002, '-z'); m.box(-w, w, -d + .018, d, .06, h, G, .008); m.box(-w - .004, w + .004, -d, d, h, h + .018, G, .005)
    for s in (-1, 1):
        a, b = sorted((s * .002, s * (w - .006))); m.box(a, b, -d, -d + .018, .075, h - .012, G, .004, '+y'); m.part(keep=False); [m.box(a + .055, b - .055, -d - .0015, -d, z0, z1, G, .0014, '+y') for z0, z1 in ((.14, .98), (1.06, 1.86))]; E.louvres(m, a + .12, b - .12, .17, .30, -d - .0015, G, .040); E.louvres(m, a + .12, b - .12, 1.70, 1.83, -d - .0015, G, .040); [E.hinge(m, (s * (w - .008)) - (.02 if s > 0 else 0), z, -d + .002) for z in (.30, 1.02, 1.72)]; m.part(keep=True)
    m.lathe([(.024, 0), (.024, .006), (.014, .010), (.014, .030)], (.045, -d, 1.02), (0, -1, 0), SP, 20); m.box(.030, .060, -d - .042, -d - .030, .955, 1.085, SP, .005); m.box(-.17, -.07, -d - .003, -d, 1.46, 1.52, SP, .001, '+y'); pic(m, (-.164, -d - .0036, 1.465), (-.076, -d - .0036, 1.465), (-.076, -d - .0036, 1.515), (-.164, -d - .0036, 1.515), 'boxB', (.05, .1, .95, .9)); return m
def locker():
    """three narrow lockers, .90 x .48 x 1.85"""
    m = Mod('Work_Locker'); w, d, h = .45, .24, 1.85; G = 'blue'; m.box(-w + .01, w - .01, -d + .02, d, 0, .10, 'dark', .002, '-z'); m.box(-w, w, -d + .016, d, .10, h, G, .006); P = [(-w, h), (w, h), (w, h + .002), (-w, h + .002)]
    for i in range(3):
        a, b = -w + .30 * i + .006, -w + .30 * (i + 1) - .006; m.box(a, b, -d, -d + .016, .112, h - .012, G, .004, '+y'); m.part(keep=False); E.louvres(m, a + .05, b - .05, 1.60, 1.76, -d, G, .036); E.louvres(m, a + .05, b - .05, .20, .32, -d, G, .036); m.box(b - .055, b - .035, -d - .016, -d, .92, 1.04, SP, .004, '+y'); [E.hinge(m, a - .002, z, -d + .001) for z in (.35, 1.0, 1.6)]
        m.box(a + .08, b - .08, -d - .002, -d, 1.50, 1.545, SP, .001, '+y'); m.part(keep=True)
        if i == 1: m.tube(arc([(b - .045, -d - .018, .975), (b - .045, -d - .034, .985), (b - .045, -d - .034, .945), (b - .045, -d - .018, .955)], .01, 4), .003, 'steel', 8); m.box(b - .063, b - .027, -d - .042, -d - .026, .905, .950, 'brass', .003)
    return m
def filing(name, out):
    """four-drawer filing cabinet, .47 x .62 x 1.32; out: the drawer that stands open"""
    m = Mod(name); w, d, h = .235, .31, 1.32; G = 'beige'; m.box(-w + .015, w - .015, -d + .03, d - .01, 0, .04, 'dark', .002, '-z'); m.box(-w, w, -d + .020, d, .04, h, G, .008)
    for i in range(4):
        z0, z1 = .055 + i * .314, .055 + i * .314 + .304; e = .40 if i == out else 0.; y = -d - e; m.box(-w + .006, w - .006, y, y + .020, z0, z1, G, .005, '+y' if not e else ''); m.part(keep=False)
        m.box(-.052, .052, y - .003, y, z0 + .205, z0 + .250, SP, .001, '+y'); pic(m, (-.047, y - .0035, z0 + .209), (.047, y - .0035, z0 + .209), (.047, y - .0035, z0 + .246), (-.047, y - .0035, z0 + .246), ('boxA', 'boxB', 'boxC', 'boxA')[i], (.05, .1, .95, .9))
        m.tube(arc([(-.055, y, z0 + .16), (-.055, y - .028, z0 + .155), (.055, y - .028, z0 + .155), (.055, y, z0 + .16)], .014, 4), .005, SP, 8); m.lathe([(.011, 0), (.011, .006), (0, .006)], (w - .05, y, z1 - .035), (0, -1, 0), SP, 14); m.part(keep=True)
        if e:                      # the drawer, full of hanging folders
            m.box(-w + .03, w - .03, y + .02, -d + .03, z0 + .01, z0 + .014, G, 0)
            for s in (-1, 1): m.box(*sorted((s * (w - .03), s * (w - .033))), y + .02, -d + .03, z0 + .012, z0 + .20, G, .0005)
            m.box(-w + .03, w - .03, y + .04, -d + .03, z0 + .07, z0 + .16, 'void', 0); r = random.Random(3); yy = y + .035
            while yy < -d + .02: t = r.uniform(-.06, .06); hh = r.uniform(.225, .245); o = r.uniform(-.006, .006); c = r.choice(('folder', 'folder', 'folder2')); m.part(); p = [(-w + .04 + o, yy, z0 + .10), (w - .04 + o, yy, z0 + .10), (w - .04 + o, yy + t * .2, z0 + hh), (-w + .04 + o, yy + t * .2, z0 + hh)]; m.quad(*p, 'sleeve'); m.quad(*[(a, b + .0008, c_) for a, b, c_ in p[::-1]], 'sleeve'); q = r.choice((-.13, -.05, .04, .11)); m.box(q - .03, q + .03, yy + t * .2 - .0006, yy + t * .2 + .0006, z0 + hh - .002, z0 + hh + .014, 'sheetw', 0); yy += r.uniform(.009, .019)
    return m
MB = ('kblack', 'kblue', 'kgrey', 'kgreen', 'kblack', 'maroon')
def binder(m, x, y, z, t, k, lean=0., d=.285, h=.318, mat=None, back=0.):
    """lever arch file standing on z, spine to the front (-y) at y; x: its left side; t: thickness; k: which label"""
    mat = mat or MB[k % 6]; T = Matrix.Translation((x, y + back, z)) @ Matrix.Rotation(lean, 4, 'Y'); keep = m.keep
    with m.at(m=T):
        m.box(0, .0028, 0, d, 0, h, mat, .001); m.box(t - .0028, t, 0, d, 0, h, mat, .001); m.box(0, t, -.0012, .0016, 0, h, mat, .001, tone=.4 + .1 * (k % 3))
        m.part(keep=False); m.box(.004, t - .004, .012, d - .012, .006, h - .012, 'pages', .001); w = min(t * .78, .060); hh = w * 4 * .8
        if hh > h - .09: hh = h - .09
        pic(m, (t / 2 - w / 2, -.0018, h - .025 - hh), (t / 2 + w / 2, -.0018, h - .025 - hh), (t / 2 + w / 2, -.0018, h - .025), (t / 2 - w / 2, -.0018, h - .025), f'spine{k % 12}', (0, 0, 1, hh / (w * 4) if hh < w * 4 else 1))
        if t > .05: m.lathe([(.0125, 0), (.0125, .0008), (.0095, .0010), (.0095, -.0002), (0, -.0002)], (t / 2, -.0014, .045), (0, -1, 0), 'steel', 18); m.lathe([(.0093, 0), (0, 0)], (t / 2, -.0017, .045), (0, -1, 0), 'void', 14) if False else None
        for e in (0, t - .012): m.box(e, e + .012, -.0018, .010, -.0004, .008, 'steel', .0006) if k % 3 == 0 else None
    m.part(keep=keep)
def book(m, x, y, z, t, k, h=.30, d=.215, lean=0., mat='maroon'):
    keep = m.keep
    with m.at(m=Matrix.Translation((x, y, z)) @ Matrix.Rotation(lean, 4, 'Y')):
        m.box(0, .003, 0, d, 0, h, mat, .001); m.box(t - .003, t, 0, d, 0, h, mat, .001); n = 6; P = [(t * (.5 - .5 * math.cos(PI * i / n)), -.006 * math.sin(PI * i / n)) for i in range(n + 1)]; m.part()
        for a, b in zip(P, P[1:]): na, nb = [V(((p[0] - t / 2) * 1.2, -.02 - .4 * abs(p[1]), 0)).normalized() for p in (a, b)]; u = lambda q: q[0] / t; c = uvcell(f'book{k % 6}', 2); D = m.dens; m.dens = 3.; m.poly([(a[0], a[1], 0), (b[0], b[1], 0), (b[0], b[1], h), (a[0], a[1], h)], [na, nb, nb, na], [(c[0][0] + (c[1][0] - c[0][0]) * u(q), v) for q, v in ((a, c[0][1]), (b, c[0][1]), (b, c[2][1]), (a, c[2][1]))], 'paper'); m.dens = D
        m.part(keep=False); m.box(.003, t - .003, .004, d - .006, .005, h - .005, 'pages', .001); m.part(keep=keep)
def row(name, seed, kinds, w=.92):
    """a shelf's worth of files in one piece. Origin: shelf, middle, its front edge; .03 behind it the spines"""
    m = Mod(name); r = random.Random(seed); x = -w / 2; k = seed * 5
    for q in kinds:
        k += 1
        if q == 'B': t = r.choice((.078, .078, .060, .045)); binder(m, x, .035, 0, t, k, 0, back=r.uniform(-.006, .018)); x += t + r.uniform(.001, .004)
        if q == 'L': t = .060; a = r.uniform(.13, .19); binder(m, x + .002, .04, .318 * 0 + math.sin(a) * 0, t, k, -a, back=.004); x += t * math.cos(a) + .318 * math.sin(a) + .004                 # leans to the left
        if q == 'K': t = r.uniform(.022, .048); book(m, x, .045 + r.uniform(0, .02), 0, t, k, r.uniform(.24, .30), mat=r.choice(('maroon', 'kblack', 'kblue'))); x += t + .0015
        if q == 'G': x += r.uniform(.06, .12)
        if q == 'F': stack(m, x + .16, .20, 0, r.randint(5, 9), r, .30, .22); x += .34
    return m
def stack(m, x, y, z, n, r, w=.297, d=.21, mats=('folder', 'folder2', 'folder', 'typed')):
    """folders and loose sheets lying on each other"""
    keep = m.keep
    for i in range(n):
        t = r.uniform(.004, .016); a = r.uniform(-.09, .09) if i else 0; dx, dy = r.uniform(-.012, .012), r.uniform(-.012, .012); c = r.choice(mats)
        with m.at(m=Matrix.Translation((x + dx, y + dy, z)) @ Matrix.Rotation(a, 4, 'Z')):
            if c.startswith('folder'): m.box(-w / 2, w / 2, -d / 2, d / 2, t - .0012, t, 'sleeve', .0004); m.box(-w / 2, w / 2, -d / 2, d / 2, 0, .001, 'sleeve', .0004)
            m.part(keep=False); m.box(-w / 2 + .006, w / 2 - .008, -d / 2 + .005, d / 2 - .005, .001, t - .0012, 'pages', 0); m.part(keep=keep)
            if i == n - 1 or not c.startswith('folder'): pic(m, (-w / 2, -d / 2, t + .0004), (w / 2, -d / 2, t + .0004), (w / 2, d / 2, t + .0004), (-w / 2, d / 2, t + .0004), c if c.startswith('folder') else 'folder2') if c.startswith('folder') else page(m, c, w, d, t + .0004)
        z += t + .0006
    return z
def page(m, name, w, d, z, curl=0.):
    """a sheet lying flat; pictures are upright (portrait): turned so that their long side follows w"""
    q = CELLS[name]; c = uvcell(name, 2.); uv = c if q[2] > q[3] else (c[1], c[2], c[3], c[0]); k = m.dens; m.dens = FINE; m.quad((-w / 2, -d / 2, z), (w / 2, -d / 2, z), (w / 2, d / 2, z + curl), (-w / 2, d / 2, z), 'paper', uv); m.dens = k
def papers(name, seed, names):
    """a stack with single sheets around it, for a desk"""
    m = Mod(name); r = random.Random(seed); z = stack(m, 0, 0, 0, 7, r, mats=('folder', 'folder2', 'folder')) 
    for i, n in enumerate(names):
        a, b, t = ((.0, -.01, .12), (.31, .05, -.35), (-.33, .03, .22), (.16, -.24, 1.9))[i]; h = z + .0008 if i == 0 else .0015 + i * .0004
        with m.at(m=Matrix.Translation((a, b, h)) @ Matrix.Rotation(t, 4, 'Z')): page(m, n, .297, .21, 0, .006); m.part(); m.quad((-.1485, .105, 0), (.1485, .105, .006), (.1485, -.105, 0), (-.1485, -.105, 0), 'sheetw')
    return m
def openlog():
    m = Mod('Work_Log')
    m.box(-.232, .232, -.160, .160, 0, .003, 'dark', .001, '-z')
    for s, n in ((-1, 'log'), (1, 'schedule')):
        c = uvcell(n, 2); N = 6; k = m.dens; H_ = lambda t: .004 + .016 * (1 - (1 - t) ** 3) * math.exp(-1.6 * (t - .25) ** 2) * (1 if s < 0 else .7); m.part(); P = [i / N for i in range(N + 1)]; m.dens = FINE
        for a, b in zip(P, P[1:]):
            x0, x1 = s * .222 * a, s * .222 * b; f = lambda t: (t if s > 0 else 1 - t); u = lambda t: c[0][0] + (c[1][0] - c[0][0]) * f(t); q = [(x0, -.152, H_(a)), (x1, -.152, H_(b)), (x1, .152, H_(b)), (x0, .152, H_(a))]; uv = [(u(a), c[0][1]), (u(b), c[0][1]), (u(b), c[2][1]), (u(a), c[2][1])]; g = lambda t: V((-(H_(t + .01) - H_(t - .01)) / .02 / .222 * s, 0, 1)).normalized(); m.poly(q, [g(a), g(b), g(b), g(a)], uv, 'paper')
        m.dens = k; m.box(*sorted((s * .004, s * .220)), -.150, .150, .003, .0075, 'pages', .0005)
    return m
def clip():
    m = Mod('Work_Clip'); m.box(-.115, .115, -.160, .160, 0, .0035, 'wood', .001); pic(m, (-.105, -.150, .0045), (.105, -.150, .0045), (.105, .135, .0045), (-.105, .135, .0045), 'check'); m.box(-.055, .055, .118, .150, .0035, .012, 'steel', .003); m.cyl((-.045, .130, .014), (.045, .130, .014), .005, 'steel', 12, .001); return m
def archive(k):
    """a cardboard archive box with a lid, .33 x .40 x .27"""
    m = Mod('Work_Box_' + 'ABC'[k]); w, d, h = .165, .20, .25; m.box(-w, w, -d, d, 0, h, 'card', .003); m.box(-w - .006, w + .006, -d - .006, d + .006, h - .055, h + .012, 'card', .004); pic(m, (-.105, -d - .0006, .055), (.105, -d - .0006, .055), (.105, -d - .0006, .160), (-.105, -d - .0006, .160), 'box' + 'ABC'[k]); m.lathe([(.022, .0006), (0, .0006)], (0, -d - .006, h - .022), (0, -1, 0), 'void', 20)
    if k == 1: m.box(-w - .0065, w + .0065, -d - .0065, d + .0065, h - .0535, h - .010, 'tape', .001)
    return m
def chair():
    """office chair, vinyl, five castors"""
    m = Mod('Work_Chair'); B = 'rubber'
    for i in range(5):
        with m.at(m=RZ(2 * PI * i / 5 + .3)): m.box(.02, .29, -.018, .018, .062, .092, SP, .006); m.lathe([(0, -.012), (.022, -.012), (.026, -.008), (.026, .008), (.022, .012), (0, .012)], (.285, 0, .027), (0, 1, 0), 'black', 18); m.cyl((.285, 0, .045), (.285, 0, .075), .008, SP, 10, .001)
    m.cyl((0, 0, .06), (0, 0, .30), .028, SP, 20, .002); m.cyl((0, 0, .28), (0, 0, .42), .018, 'steel', 18, .001); m.box(-.13, .13, -.12, .12, .41, .435, 'dark', .005)
    m.box(-.23, .23, -.23, .21, .435, .455, 'dark', .008); m.box(-.235, .235, -.235, .215, .450, .525, B, .024); m.part(keep=False); m.tube([(-.236, y, .488) for y in (-.21, .19)], .004, 'dark', 6); m.tube([(.236, y, .488) for y in (-.21, .19)], .004, 'dark', 6); m.tube([(x, -.236, .488) for x in (-.21, .21)], .004, 'dark', 6); m.part(keep=True)
    m.tube(arc([(0, .10, .42), (0, .27, .42), (0, .285, .84)], .08, 7), .014, SP, 12)
    with m.at(m=Matrix.Translation((0, .262, .80)) @ Matrix.Rotation(-.14, 4, 'X')): m.box(-.205, .205, -.045, .018, -.14, .16, B, .022); m.box(-.18, .18, .016, .024, -.11, .13, 'dark', .004)
    m.box(-.036, .012, -.232, -.2345, .47, .4735, 'foam', 0) if False else m.poly([(-.13, -.12, .5254), (-.02, -.135, .5254), (.00, -.10, .5254), (-.10, -.075, .5254)], [V((0, 0, 1))] * 4, [(0, 0), (.1, 0), (.1, .05), (0, .05)], 'foam'); return m
def terminal():
    """a terminal: tube housing on a foot, keyboard with its cable. The picture on the tube is a part of its own"""
    m = Mod('Work_Terminal'); G = 'beige'; m.box(-.15, .15, -.02, .24, 0, .035, G, .008); m.cyl((0, .11, .035), (0, .11, .055), .09, 'dark', 28, .002)
    P = [(-.055, .055), (.245, .080), (.245, .335), (-.055, .395)]; m.extr([(-y, z) for y, z in P], (.19, 0, 0), (-.19, 0, 0), (0, 0, 1), G, (1, 1))      # the housing tapers to the back
    m.box(-.195, .195, -.085, -.050, .052, .400, G, .010); m.box(-.162, .162, -.0865, -.080, .098, .368, 'dark', .003); m.box(-.146, .146, -.0868, -.0862, .112, .354, 'black', 0); m.part(keep=False)
    for i in range(9): m.box(-.12, .12, .245, .2456, .12 + i * .021, .128 + i * .021, 'void', 0)
    for i in range(3): m.lathe([(.009, 0), (.009, .010), (.007, .012), (0, .012)], (.095 + i * .028, -.085, .074), (0, -1, 0), 'black', 14)
    m.box(-.170, -.090, -.0862, -.085, .066, .082, SP, 0); m.part(keep=True)
    with m.at(m=Matrix.Translation((0, -.27, 0)) @ Matrix.Rotation(.09, 4, 'X')):
        m.box(-.215, .215, -.085, .085, .002, .030, G, .006); m.box(-.202, .135, -.072, .060, .030, .0306, 'dark', 0); m.box(.146, .204, -.072, .060, .030, .0306, 'dark', 0); m.part(keep=False)
        for j in range(5):
            y = -.060 + j * .0265; xs = [(-.193 + .0232 * i + (.0, .006, .003, 0, 0)[j], .0208) for i in range(14)] if j else [(-.150, .055), (-.050, .130), (.075, .055)]
            for x, w in xs:
                if x + w / 2 < .137 + .01: m.box(x - w / 2, x + w / 2, y - .0105, y + .0105, .0306, .0385, 'key', .0025, '-z')
            for i in range(2): m.box(.150 + i * .026, .172 + i * .026, y - .0105, y + .0105, .0306, .0385, 'key', .0025, '-z')
        m.part(keep=True)
    m.tube(smooth([(.16, -.19, .012), (.21, -.10, .008), (.17, .02, .008), (.10, .06, .02)], 6), .004, 'black', 8); return m
def screen():
    """the glass of the tube: slightly domed; runtime material Sta_term"""
    m = Mod('Work_Screen'); n = 6; w, h = .145, .1205; c = uvcell('term_a', 2); f = lambda u, v: V((-w + 2 * w * u, -.087 - .006 * (1 - (2 * u - 1) ** 2) * (1 - (2 * v - 1) ** 2) ** .6, .233 - h + 2 * h * v)); m.part()
    for i in range(n):
        for j in range(n):
            q = [(i / n, j / n), ((i + 1) / n, j / n), ((i + 1) / n, (j + 1) / n), (i / n, (j + 1) / n)]; m.poly([f(*a) for a in q], [V(((2 * a[0] - 1) * .10, -1, (2 * a[1] - 1) * .10)).normalized() for a in q], q, 'term')
    return m
def board():
    """notice board, 1.25 x .92; origin: its middle, on the wall"""
    m = Mod('Work_Board'); w, h = .625, .46; m.quad((-w, -.012, -h), (w, -.012, -h), (w, -.012, h), (-w, -.012, h), 'cork')
    for a in ((-w - .02, w + .02, -h - .02, -h + .015), (-w - .02, w + .02, h - .015, h + .02), (-w - .02, -w + .015, -h, h), (w - .015, w + .02, -h, h)): m.box(a[0], a[1], -.024, 0, a[2], a[3], 'wood', .003)
    r = random.Random(8)
    for i, (n, x, z, s) in enumerate((('shift', -.36, .22, .40), ('schedule', -.42, -.18, .25), ('memo', -.12, -.16, .24), ('cal', .13, .20, .26), ('inventory', .20, -.20, .25), ('circuit', .47, .16, .26), ('check', .47, -.24, .22), ('grid', -.05, .22, .19))):
        q = CELLS[n]; hh = s * q[3] / q[2]; a = r.uniform(-.045, .045); y = -.0135 - i * .0005
        with m.at(m=Matrix.Translation((x, 0, z)) @ Matrix.Rotation(a, 4, 'Y')):
            pic(m, (-s / 2, y - .004, -hh / 2), (s / 2, y - .008, -hh / 2), (s / 2, y, hh / 2), (-s / 2, y, hh / 2), n); m.part(keep=False); m.lathe([(.006, 0), (.0045, .006), (.0055, .010), (0, .011)], (0, y, hh / 2 - .012), (0, -1, 0), ('red', 'blue', 'yellow')[i % 3], 10); m.part(keep=True)
    return m
def framed(name, cell, w):
    m = Mod(name); q = CELLS[cell]; h = w * q[3] / q[2]; m.box(-w / 2, w / 2, -.004, 0, -h / 2, h / 2, 'steelw', .001, '+y'); pic(m, (-w / 2 + .004, -.0046, -h / 2 + .004), (w / 2 - .004, -.0046, -h / 2 + .004), (w / 2 - .004, -.0046, h / 2 - .004), (-w / 2 + .004, -.0046, h / 2 - .004), cell); m.part(keep=False); [m.bolt((sx * (w / 2 - .014), -.0046, sz * (h / 2 - .014)), (0, -1, 0), .004, .002, 'steel', False) for sx in (-1, 1) for sz in (-1, 1)]; m.part(keep=True); return m
def bench():
    """workbench, 2.10 x .72, top at .90, perforated back panel to 1.85"""
    m = Mod('Work_Bench'); w, d = 1.05, .36; G = 'grey'
    for x in (-w + .07, .28, w - .07):
        for y in (-d + .06, d - .05): m.box(x - .025, x + .025, y - .025, y + .025, 0, .845, G, .004, '-z'); m.box(x - .05, x + .05, y - .05, y + .05, 0, .008, G, .002, '-z')
        m.box(x - .02, x + .02, -d + .085, d - .075, .14, .18, G, .003); m.box(x - .02, x + .02, -d + .085, d - .075, .80, .845, G, .003)
    m.box(-w + .02, w - .02, -d + .03, -d + .07, .795, .845, G, .003); m.box(-w + .04, w - .04, -d + .05, d - .05, .18, .20, 'wood', .003)
    for i in range(4): y0 = -d + i * .18; m.box(-w, w, y0 + .001, y0 + .179, .845, .900, 'wood', .005, tone=.3 + .13 * i)
    m.box(.33, w - .12, -d + .02, d - .10, .34, .795, G, .006); m.part(keep=False)
    for i in range(3): z = .35 + i * .148; m.box(.345, w - .135, -d + .004, -d + .02, z, z + .138, G, .004, '+y'); m.box(.52, .75, -d - .014, -d + .004, z + .088, z + .100, SP, .003, '+y')
    m.part(keep=True); m.box(-w, w, d - .03, d - .022, .93, 1.85, G, .002)
    for x in (-w, w): m.box(*sorted((x, x - math.copysign(.03, x))), d - .05, d, .90, 1.87, G, .003)
    m.box(-w, w, d - .045, d - .005, 1.85, 1.88, G, .003); m.part(keep=False)
    for i in range(20):
        for j in range(8): m.box(-w + .055 + i * .105 - .005, -w + .055 + i * .105 + .005, d - .0306, d - .03, .99 + j * .11 - .005, .99 + j * .11 + .005, 'void', 0)
    for x in (-.85, -.62, -.40, -.15, .10, .45, .75): m.tube(arc([(x, d - .03, 1.62), (x, d - .075, 1.612), (x, d - .078, 1.645)], .012, 4), .0035, 'steel', 7)
    for k, (x, L_, t) in enumerate(((-.85, .22, .020), (-.62, .19, .017), (-.40, .25, .023), (.45, .20, .018))):      # ring spanners on their hooks
        m.lathe([(t * .55, -.004), (t, -.004), (t, .004), (t * .55, .004), (t * .55, -.004)], (x, d - .066, 1.622 - t * .5), (0, -1, 0), 'steel', 14); m.box(x - t * .33, x + t * .33, d - .069, d - .063, 1.62 - L_, 1.62 - t * 1.3, 'steel', .002); m.lathe([(t * .5, -.004), (t * .9, -.004), (t * .9, .004), (t * .5, .004), (t * .5, -.004)], (x, d - .066, 1.62 - L_ - t * .6), (0, -1, 0), 'steel', 14)
    m.tube([(.10 + .055 * math.cos(t), d - .070 - .004 * math.sin(3 * t), 1.565 + .055 * math.sin(t)) for t in [2 * PI * i / 40 for i in range(121)]], .004, 'red', 6); m.tube([(-.15 + .045 * math.cos(t), d - .068 - .003 * math.sin(2 * t), 1.575 + .06 * math.sin(t)) for t in [2 * PI * i / 40 for i in range(81)]], .005, 'black', 6); m.part(keep=True); return m
def wallpart(name, door=False):
    """office partition, 1.20 wide, 2.50 high: sheet steel below, glass above. door: an open passage .96 wide instead"""
    m = Mod(name); w, G = .60, 'grey'; m.dens = .8
    for s in (-1, 1): m.box(*sorted((s * w, s * (w - .05))), -.03, .03, 0, 2.50, G, .004, '-z')
    m.box(-w + .05, w - .05, -.03, .03, 2.44, 2.50, G, .004)
    if door: m.box(-w + .05, w - .05, -.03, .03, 2.08, 2.12, G, .003); return m
    m.box(-w + .05, w - .05, -.03, .03, 0, .08, G, .004, '-z'); m.box(-w + .05, w - .05, -.03, .03, .98, 1.04, G, .004); m.box(-w + .05, w - .05, -.014, .014, .08, .98, G, .001); m.part(keep=False)
    for y in (-1, 1): m.box(-w + .11, w - .11, *sorted((y * .014, y * .020)), .15, .91, G, .003, '-y' if y > 0 else '+y'); [m.box(-w + .05, w - .05, *sorted((y * .010, y * .024)), z, z + .014, G, .002) for z in (1.04, 2.426)]; [m.box(*sorted((s * (w - .05), s * (w - .064))), *sorted((y * .010, y * .024)), 1.04, 2.44, G, .002) for s in (-1, 1)]
    m.part(keep=True); return m
def pane(): m = Mod('Work_Glass'); [m.quad((-.55, y, 1.045), (.55, y, 1.045), (.55, y, 2.435), (-.55, y, 2.435), 'glass') if y < 0 else m.quad((.55, y, 1.045), (-.55, y, 1.045), (-.55, y, 2.435), (.55, y, 2.435), 'glass') for y in (-.003, .003)]; return m
def work():
    return [shelf(), cabinet(), locker(), filing('Work_File', -1), filing('Work_FileOpen', 2), row('Work_Row_A', 1, 'BBBBLBBBGBBB'), row('Work_Row_B', 2, 'BBKKKKKGFBB'), row('Work_Row_C', 3, 'KKKBBBBBLGBB'), row('Work_Row_D', 4, 'FGBBLKKKK'), papers('Work_Papers_A', 1, ('typed', 'circuit', 'inventory', 'memo')), papers('Work_Papers_B', 5, ('memo', 'grid', 'check')), openlog(), clip(), archive(0), archive(1), archive(2), chair(), terminal(), board(), framed('Work_Notice_A', 'n_shock', .42), framed('Work_Notice_B', 'n_ear', .30), framed('Work_Plan', 'n_plan', .95), bench(), wallpart('Work_Wall'), wallpart('Work_WallDoor', True)]
STILL = ('Work_Shelf', 'Work_Cabinet', 'Work_Locker', 'Work_File', 'Work_FileOpen', 'Work_Bench', 'Work_Wall', 'Work_WallDoor', 'Work_Board')
AT = dict(Work_Shelf=(-3, 0, 0), Work_Cabinet=(-1.9, 0, 0), Work_Locker=(-.9, 0, 0), Work_File=(-.1, .08, 0), Work_FileOpen=(.42, .08, 0), Work_Row_A=(-3, -.23, 1.50), Work_Row_B=(-3, -.23, 1.04), Work_Row_C=(-3, -.23, .58), Work_Row_D=(-3, -.23, .12), Work_Box_A=(-3.2, .0, 1.98), Work_Box_B=(-2.82, .0, 1.98), Work_Box_C=(.42, .1, 1.32), Work_Bench=(2.2, 0, 0), Work_Papers_A=(1.75, -.05, .90), Work_Log=(2.45, -.08, .90), Work_Clip=(2.9, -.05, .90), Work_Terminal=(-.9, -1.7, .75), Work_Papers_B=(-.2, -1.7, .75), Work_Chair=(-.6, -2.6, 0), Work_Board=(-1.5, .4, 2.5), Work_Notice_A=(.2, .4, 2.3), Work_Notice_B=(.75, .4, 2.3), Work_Plan=(3.9, .4, 1.7), Work_Wall=(4.2, -.6, 0), Work_WallDoor=(5.4, -.6, 0))
def at_work(name): p = AT.get(name); return [Matrix.Translation(p)] if p else []
views_work = [((-1.6, -3.4, 1.7), (-1.6, 0, 1.1), 62), ((2.3, -2.9, 1.65), (2.4, 0, 1.0), 62), ((-3.0, -1.35, 1.5), (-3., 0, 1.25), 55), ((-.7, -2.75, 1.5), (-.6, -1.6, .85), 55)]
lamps_work = [(-2.4, -2.2, 3.2), (.6, -2.6, 3.2), (2.6, -2.2, 3.2)]
