"""Memory Station: what ties the power chain and Room 380 together and belongs to the building: conduits, plinth, stairwell, fence, hoist beam, lenses, panes.
   blender -b --factory-startup --python station_extra.py -- <root>      writes Models/Sta_Extra.fbx and Textures/Sta_Chain.png
Building parts and conduits are in world metres (x = Unity x, y = Unity z). These use the station's own surface materials, not a baked set."""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import random, numpy as np, bpy
from station_new import *
import station_work as W
ROOT = sys.argv[sys.argv.index('--') + 1]; OUT = ROOT + '/Assets/PostArtifact/Station'
LIFT = (286.15, 288.85, 0., 2.64); STAIR = (291.6, 295., 0., 3.1)      # openings in the east wall of Room 380 (station_rooms cuts them)
X0, X1, Y0, Y1, YM = 102.74, 108.5, 291.4, 295.2, 293.3                  # the shaft of the stairs
def flight(m, x0, z0, s, y0, y1, n=10, t=.28, r=.17):
    """concrete steps going up from (x0, z0) towards s"""
    P = lambda i, k: (x0 + s * t * i, z0 + r * k); under = .20
    for i in range(n):
        (a, za), (b, zb) = P(i, i + 1), P(i + 1, i + 1); lo, hi = min(y0, y1), max(y0, y1)
        m.quad(*[(x, y, zb) for x, y in (((a, lo), (b, lo), (b, hi), (a, hi)) if s > 0 else ((b, lo), (a, lo), (a, hi), (b, hi)))], 'plain'); q = [(a, lo, za - r), (a, hi, za - r), (a, hi, za), (a, lo, za)]; m.quad(*(q[::-1] if s > 0 else q), 'plain')
        ua, ub = za - r - under, zb - under + 0.
        for y, e in ((lo, -1), (hi, 1)): p = [(a, y, ua), (b, y, ub), (b, y, zb), (a, y, zb)]; p = p if (e < 0) == (s > 0) else p[::-1]; m.quad(*p, 'plain')
        m.part(keep=False); c = (a - s * .004, a + s * .036); m.box(min(c), max(c), lo + .05, hi - .05, zb - .003, zb + .003, 'steelw', .001); m.part(keep=True)
    a, za = P(0, 0); b, zb = P(n, n); lo, hi = min(y0, y1), max(y0, y1); q = [(a, lo, za - under), (b, lo, zb - under), (b, hi, zb - under), (a, hi, za - under)]; m.quad(*(q[::-1] if s > 0 else q), 'plain')
def handrail(m, x0, z0, s, y, n=10, t=.28, r=.17, posts=True):
    f = lambda k, h: (x0 + s * t * k, y, z0 + r * k + h); m.tube([f(-.4, .95), f(n + .4, .95)], .021, 'beam', 12)
    if posts:
        m.tube([f(0, .50), f(n, .50)], .012, 'beam', 8)
        for k in (.5, 3.5, 6.5, 9.5): p = f(k, 0); m.cyl((p[0], y, p[2] + .02), f(k, .95), .016, 'beam', 10, 0, (0, 0)); m.box(p[0] - .05, p[0] + .05, y - .03, y + .03, p[2] - .02, p[2] + .025, 'beam', .003)
    else:
        for k in (1, 5, 9): p = f(k, .95); m.box(p[0] - .012, p[0] + .012, min(y, y + (.07 if y > YM else -.07)), max(y, y + (.07 if y > YM else -.07)), p[2] - .05, p[2] - .02, 'beam', .002)
def shells():
    L = []; new = lambda n: (L.append(Mod(n)), L[-1])[1]
    m = new('Stair_Walls'); face(m, 'x', X0, 1, Y0, Y1, -3.4, 6.2, 'wall2', [STAIR]); face(m, 'x', X1, -1, Y0, Y1, -3.4, 6.2, 'wall2'); face(m, 'y', Y0, 1, X0, X1, -3.4, 6.2, 'wall2'); face(m, 'y', Y1, -1, X0, X1, -3.4, 6.2, 'wall2'); reveal(m, 'x', 102.4, X0, STAIR, 'plain'); plan(m, -3.4, 1, [(X0, X1, Y0, Y1)], 'plain'); plan(m, 6.2, -1, [(X0, X1, Y0, Y1)], 'ceil')
    m = new('Stair_Steps'); a, b = 104.2, 107.0
    for z in (0., 3.4): m.box(X0, a, Y0, Y1, z - .20, z, 'plain', .006, '-x-y+y')
    m.quad((102.4, STAIR[0], 0), (X0, STAIR[0], 0), (X0, STAIR[1], 0), (102.4, STAIR[1], 0), 'plain')
    for z in (-1.7, 1.7): m.box(b, X1, Y0, Y1, z - .20, z, 'plain', .006, '+x-y+y')
    flight(m, a, 0., 1, Y0, YM - .1); flight(m, b, 1.7, -1, YM + .1, Y1); flight(m, b, -1.7, -1, YM + .1, Y1); flight(m, a, -3.4, 1, Y0, YM - .1)
    m = new('Gen_Plinth'); m.box(87.75, 93.35, 280.72, 282.88, 0, .22, 'plain', .022, '-z')
    return L
def rails():
    m = Mod('Stair_Rails'); a, b = 104.2, 107.0
    handrail(m, a, 0., 1, YM - .16); handrail(m, b, 1.7, -1, YM + .16); handrail(m, b, -1.7, -1, YM + .16); handrail(m, a, -3.4, 1, YM - .16)
    for z in (.95, 2.65, -.75): m.tube([(b + .12, YM - .16, z), (b + .20, YM - .10, z), (b + .20, YM + .10, z), (b + .12, YM + .16, z)], .021, 'beam', 12)
    handrail(m, a, 0., 1, Y0 + .07, posts=False); handrail(m, b, -1.7, -1, Y1 - .07, posts=False)
    for y, r, t in ((Y1 - .16, .055, 'pgreen'), (Y1 - .32, .040, 'rustp')):      # risers in the far corner
        m.tube([(X1 - .12, y, -3.4), (X1 - .12, y, 6.2)], r, t, 18)
        for z in (-2.4, -.6, 1.2, 3.0, 4.8): m.box(X1 - .12 - r * 1.3, X1, y - r * 1.3, y + r * 1.3, z - .02, z + .02, 'galv', .002)
    conduit(m, [(103.4, Y1 - .025, 6.2), (103.4, Y1 - .025, 2.66)], .013); conduit(m, [(X1 - .025, 292.2, 6.2), (X1 - .025, 292.2, 4.16)], .013); conduit(m, [(X1 - .025, 294.0, 1.4), (X1 - .025, 294.0, .76)], .013); return m
def fence():
    """chain-link closure of the stairs. Origin: floor, middle of the opening (3.40 x 3.10), front -y, wall face at y = 0. It stands .17 inside"""
    m = Mod('Fence'); y = .17; G = 'galv'; w = 1.70
    for x in (-w + .04, -.55, .55, w - .04): m.cyl((x, y, .012), (x, y, 3.08), .030, G, 20, .002); m.lathe([(.031, 3.075), (.034, 3.08), (.030, 3.10), (0, 3.105)], (x, y, 0), (0, 0, 1), G, 18); m.box(x - .07, x + .07 if x < w - .1 else w, y - .07, y + .07, 0, .012, G, .002, '-z'); m.part(keep=False); [m.bolt((x + a * .05, y + b * .05, .012), (0, 0, 1), .008, .010) for a in (-1, 1) for b in (-1, 1) if abs(x + a * .05) < w - .02]; m.part(keep=True)
    for x0, x1, zs in ((-w + .04, -.55, (.07, 1.55, 3.0)), (.55, w - .04, (.07, 1.55, 3.0)), (-.55, .55, (2.16, 3.0))):
        for z in zs: m.cyl((x0, y, z), (x1, y, z), .021, G, 16, 0, (0, 0)); [m.lathe([(.028, 0), (.028, .06), (.022, .066)], (x, y, z), (s, 0, 0), G, 16) for x, s in ((x0 + .028, 1), (x1 - .028, -1))]
        z0, z1 = zs[0] + .01, zs[-1] - .01; m.dens = 1.
        for e in (-1, 1): P = [(x0 + .02, y - .024, z0), (x1 - .02, y - .024, z0), (x1 - .02, y - .024, z1), (x0 + .02, y - .024, z1)]; m.quad(*(P if e < 0 else P[::-1]), 'chain') if e < 0 else None
        m.part(keep=False)
        for x in (x0 + .036, x1 - .036): m.box(x - .009, x + .009, y - .030, y - .025, z0, z1, 'steelw', .001); [m.lathe([(.0335, -.006), (.037, -.006), (.037, .006), (.0335, .006)], (x0 if x < (x0 + x1) / 2 else x1, y, z), (0, 0, 1), 'steelw', 16) for z in np.arange(z0 + .18, z1, .38)]
        m.part(keep=True)
    for s in (-1, 1):                                               # brackets into the reveal
        for z in (.40, 1.55, 2.80): m.box(*sorted((s * (w - .006), s * w)), y - .06, y + .06, z - .045, z + .045, 'steel', .002); m.box(*sorted((s * (w - .04), s * w)), y - .036, y - .030, z - .02, z + .02, 'steel', .001); m.part(keep=False); [m.bolt((s * (w - .006), y + a * .042, z), (-s, 0, 0), .009, .010) for a in (-1, 1)]; m.part(keep=True)
    # the gate: frame, brace, mesh, hinges
    g0, g1, z0, z1 = -.475, .475, .07, 2.08; m.tube(arc([(g0, y, 1.), (g0, y, z1), (g1, y, z1), (g1, y, z0), (g0, y, z0), (g0, y, 1.)], .07, 6), .019, G, 14); m.cyl((g0, y, 1.05), (g1, y, 1.05), .015, G, 12, 0, (0, 0)); m.cyl((g0, y, .10), (g1, y, 1.04), .012, G, 12, 0, (0, 0)); m.quad((g0 + .01, y - .021, z0), (g1 - .01, y - .021, z0), (g1 - .01, y - .021, z1), (g0 + .01, y - .021, z1), 'chain')
    for z in (.35, 1.75): m.lathe([(.034, -.025), (.041, -.025), (.041, .025), (.034, .025)], (-.55, y, z), (0, 0, 1), 'steel', 18); m.box(-.515, -.470, y - .008, y + .008, z - .014, z + .014, 'steel', .002); m.lathe([(.026, -.02), (.026, .02)], (g0, y, z), (0, 0, 1), 'steel', 16); m.cyl((-.505, y, z - .04), (-.505, y, z + .03), .007, 'steel', 10, .001)
    m.box(.462, .600, y - .055, y - .030, 1.02, 1.20, 'panelD', .004); m.box(.488, .512, y - .0565, y - .055, 1.10, 1.14, 'black', 0); m.part(keep=False); [m.bolt((x, y - .055, z), (0, -1, 0), .006, .004, 'steel', False) for x in (.475, .587) for z in (1.035, 1.185)]; m.part(keep=True)      # lock case, bolted across gate and post
    # chain around gate and post, padlock
    N = 26; P = [V((.512 + .085 * math.cos(t), y + .012 + .062 * math.sin(t), 1.36 - .020 * (1 - math.sin(t)) + .006 * math.sin(3 * t))) for t in [2 * PI * i / N for i in range(N + 1)]]; m.part(keep=False)
    for i in range(N):
        a, b = P[i], P[i + 1]; c, d = (a + b) / 2, (b - a).normalized(); u = d.cross(V((0, 0, 1))).normalized(); v = u.cross(d); u, v = (u, v) if i % 2 else (v, u); L_ = (b - a).length * .5 + .004; m.tube([c + d * (math.copysign(max(0, L_ - .006), math.cos(t)) + .006 * math.cos(t)) + u * .007 * math.sin(t) for t in [2 * PI * j / 12 + .01 for j in range(13)]], .0028, 'steel', 6)
    m.part(keep=True); m.box(.482, .538, y - .080, y - .055, 1.225, 1.285, 'brass', .004); m.tube(arc([(.494, y - .067, 1.283), (.494, y - .067, 1.336), (.526, y - .067, 1.336), (.526, y - .067, 1.283)], .015, 5), .0045, 'steel', 10); m.box(.506, .514, y - .0808, y - .080, 1.245, 1.258, 'black', 0)
    plate(m, 0, 1.50, .46, y - .030, 'noentry', side='steelw'); [m.lathe([(.004, 0), (.004, .012)], (x, y - .031, 1.50 + z), (0, 1, 0), 'steel', 8) for x in (-.2, .2) for z in (-.09, .09)]; return m
def seg(m, P, r=.027, mat='galv', bend=.10): m.tube(arc(P, bend, 5), r, mat, 14)
def feed():
    """three conduits with yellow bands, from the stand of the machines to the transfer switch, and on into the gallery. Three pieces: each takes its light along its own line"""
    a, b, c = Mod('Hall_Feed_A'), Mod('Hall_Feed_N'), Mod('Hall_Feed_E'); R = .027; e = 296.93
    for i in range(3):
        z = 3.05 + .08 * i; x0 = 31.59 + .11 * i; n = lambda x: [(x - .62, e, z), (x - .40, 296.58, z), (x + .40, 296.58, z), (x + .62, e, z)]; k = .11 * i
        seg(a, [(x0, 293.32, .07), (x0, e, .07), (x0, e, z), (33.0, e, z)]); seg(b, [(33.0, e, z), *n(36.), *n(41.4), (43.2, e, z)]); seg(c, [(43.2, e, z), (43.93, e, z), (43.93, 291.78 - k, z), (43.83, 291.78 - k, z), (43.83, 291.78 - k, 2.22)]); y1 = 291.05 - k; seg(c, [(43.83, y1, 2.22), (43.83, y1, z), (43.83, 289.32 - k, z), (44.6, 289.32 - k, z)])
        for x in (33.4, 34.6, 37.6, 38.9, 40.1, 42.7): b.box(x - .016, x + .016, e - R * 1.3, 297., z - R * 1.3, z + R * 1.3, 'yellow', .003)
        for y in (293.1, 294.4, 295.8): c.box(43.93 - R * 1.3, 44., y - .016, y + .016, z - R * 1.3, z + R * 1.3, 'yellow', .003)
        for zz in (.6, 1.5, 2.4): a.box(x0 - R * 1.3, x0 + R * 1.3, e - R * 1.3, 297., zz - .016, zz + .016, 'yellow', .003)
        c.lathe([(.05, 0), (.05, .02), (.030, .03)], (44., 289.32 - k, z), (-1, 0, 0), 'steel', 18)
        for q in (y1, 291.78 - k): c.lathe([(.040, 0), (.040, .025), (.030, .03)], (43.83, q, 2.235), (0, 0, 1), 'steel', 16)
    for y in (293.9, 295.4, 296.6): a.box(31.53, 31.87, y - .018, y + .018, 0, .102, 'yellow', .003, '-z')
    return [a, b, c]
def feed380():
    """from the gallery through the west wall along the south side to the board, and from there to the lift"""
    a, b, c, d, u = Mod('R380_Feed_W'), Mod('R380_Feed_S'), Mod('R380_Feed_L'), Mod('R380_Feed_E'), Mod('R380_FloorDuct'); R = .027; S0 = 277.6
    for i in range(3):
        z = 4.55 + .08 * i; y = S0 + .07; k = .11 * i; bend = lambda x: [(x - .62, y, z), (x - .44, S0 + .47, z), (x + .44, S0 + .47, z), (x + .62, y, z)]
        seg(a, [(75.4, 289.32 - k, z), (75.67, 289.32 - k, z), (75.67, y, z), (76.4, y, z)]); seg(b, [(76.4, y, z), *bend(80.96), *bend(86.32), (87.5 + k, y, z), (87.5 + k, y + .20, z), (87.5 + k, y + .20, 2.38)]); a.lathe([(.05, 0), (.05, .02), (.030, .03)], (75.6, 289.32 - k, z), (1, 0, 0), 'steel', 18)
        for yy in (279.2, 281.2, 283.2, 285.2, 287.2): a.box(75.6, 75.67 + R * 1.3, yy - .016, yy + .016, z - R * 1.3, z + R * 1.3, 'yellow', .003)
        for x in (77.2, 78.8, 82.8, 84.4): b.box(x - .016, x + .016, S0, y + R * 1.3, z - R * 1.3, z + R * 1.3, 'yellow', .003)
    z = 3.62; y = S0 + .05; seg(c, [(90.7, y + .25, 2.38), (90.7, y + .25, z), (91.0, y + .40, z), (92.10, y + .40, z), (92.28, y, z), (96.44, y, z), (96.62, y + .40, z), (97.46, y + .40, z), (97.64, y, z), (101.6, y, z)], .022); seg(d, [(101.6, y, z), (102.35, y, z), (102.35, 286.62, z), (102.35, 286.62, 3.32)], .022)
    for x in (93.6, 95.2, 99.0, 100.8): c.box(x - .016, x + .016, S0, y + .03, z - .03, z + .03, 'yellow', .003)
    for q in (279.4, 281.4, 283.4, 285.4): d.box(102.32, 102.4, q - .016, q + .016, z - .03, z + .03, 'yellow', .003)
    # covered floor duct: board, generator, desk
    for (p, q_) in ((278.42, 280.70), (282.90, 284.36)):
        n = round((q_ - p) / .6); s = (q_ - p) / n
        for i in range(n): u.box(88.72, 89.12, p + i * s + .004, p + (i + 1) * s - .004, 0, .012, 'steelw', .004, '-z'); u.part(keep=False); [u.lathe([(.007, .012), (.007, .0135), (0, .0135)], (x, p + (i + .5) * s + q, 0), (0, 0, 1), 'steel', 10) for x in (88.75, 89.09) for q in (-.2, .2)]; u.part(keep=True)
    return [a, b, c, d, u]
def hoist():
    """runway beam and hand chain hoist over the generator"""
    m = Mod('R380_Hoist'); ibeam(m, (87.0, 281.8, 5.02), (94.2, 281.8, 5.02), .22, .12, 'yellow', t=.012)
    for x in (87.6, 93.6): m.box(x - .05, x + .05, 281.68, 281.92, 5.24, 5.98, 'beam', .004); m.box(x - .14, x + .14, 281.62, 281.98, 5.98, 6., 'beam', .003, '+z'); m.box(x - .10, x + .10, 281.70, 281.90, 5.24, 5.262, 'beam', .003)
    x = 92.9
    for s in (-1, 1): m.box(x - .13, x + .13, *sorted((281.8 + s * .075, 281.8 + s * .087)), 4.88, 5.12, 'panelD', .004); [m.lathe([(.0, 0), (.042, 0), (.042, .035), (.034, .04), (0, .04)], (x + q, 281.8 + s * .072, 5.075), (0, -s, 0), 'steel', 20) for q in (-.075, .075)]
    m.cyl((x, 281.70, 4.92), (x, 281.90, 4.92), .012, 'steel', 12); m.cyl((x, 281.66, 4.72), (x, 281.94, 4.72), .105, 'panelB', 32, .012); m.lathe([(.075, 0), (.125, .004), (.125, .030), (.075, .034)], (x, 281.64, 4.72), (0, -1, 0), 'steel', 30); m.box(x - .02, x + .02, 281.78, 281.82, 4.80, 4.92, 'steel', .003); rnd = random.Random(2)
    def chain(x, y, z0, z1, r=.011):
        n = int((z1 - z0) / .034)
        for i in range(n): z = z0 + .034 * (i + .5); u = V((1, 0, 0)) if i % 2 else V((0, 1, 0)); m.part(keep=False); m.tube([V((x, y, z)) + V((0, 0, 1)) * (math.copysign(.012, math.cos(t)) + .010 * math.cos(t)) + u * r * math.sin(t) for t in [2 * PI * j / 8 + .01 for j in range(9)]], .0032, 'steel', 5)
        m.part(keep=True); m.rod((x, y, z0), (x, y, z1), .004, 'steel')
    chain(x + .02, 281.80, 3.42, 4.64); chain(x - .10, 281.625, 1.5, 4.72); chain(x + .10, 281.625, 1.5, 4.72); m.box(x - .015, x + .055, 281.77, 281.83, 3.30, 3.42, 'yellow', .010); m.tube(smooth([(x + .02, 281.8, 3.30), (x + .02, 281.8, 3.24), (x + .062, 281.8, 3.19), (x + .02, 281.8, 3.13), (x - .035, 281.8, 3.17)], 6), .012, 'steel', 10, True); return m
def emer():
    """battery lamp on the wall: box and two heads (lenses are a part of their own)"""
    m = Mod('Emer_Lamp'); m.box(-.17, .17, -.10, 0, -.12, .10, 'white', .010, '+y'); m.box(-.158, .158, -.104, -.10, -.108, .088, 'white', .002, '+y'); m.lathe([(.006, 0), (.006, .004), (0, .004)], (.12, -.104, -.08), (0, -1, 0), 'lens_r', 12); m.box(.06, .09, -.106, -.104, -.09, -.07, 'black', 0)
    for s in (-1, 1): m.cyl((s * .10, -.05, .10), (s * .10, -.05, .135), .014, 'steel', 14); m.lathe([(0, -.045), (.045, -.045), (.062, -.02), (.066, .035), (.062, .040), (.058, .036)], (s * .10, -.06, .185), (s * .30, -1, -.28), 'white', 28)
    return m
def emerlens():
    m = Mod('Emer_Lens')
    for s in (-1, 1): m.lathe([(.058, .034), (.045, .042), (.022, .047), (0, .048)], (s * .10, -.06, .185), (s * .30, -1, -.28), 'warm', 24)
    return m
def liftlamp(): m = Mod('Lift_Lamp'); m.quad((-.70, 1.62, 2.349), (-.70, 1.88, 2.349), (.70, 1.88, 2.349), (.70, 1.62, 2.349), 'tube'); return m
def chainlink():
    """50 mm mesh of 3 mm wire: 4 x 4 openings, 283 mm. The wires pass over and under each other"""
    n = 1024; k = 4; p = .0707107; g = (np.arange(n) + .5) / n * k; x, y = np.meshgrid(g, g); u, v = (x + y), (x - y); R = 1.65e-3 / .05
    du, dv = np.abs(((u + .5) % 1.) - .5) / math.sqrt(2) * math.sqrt(2), np.abs(((v + .5) % 1.) - .5); px = k * math.sqrt(2) / n
    a, b = np.clip((R - du) / px + .5, 0, 1), np.clip((R - dv) / px + .5, 0, 1); iu, iv = np.floor(u + .5), np.floor(v + .5); hu, hv = np.cos(PI * (v + iu)), np.cos(PI * (u + iv) + PI); over = np.where(hu > hv, 1., 0.)
    sh = lambda d, q: .26 + .50 * np.sqrt(np.clip(1 - (d / R) ** 2, 0, 1)) + .22 * q; su = ((u + .5) % 1. - .5) / R; sv = ((v + .5) % 1. - .5) / R; cu, cv = sh(du, np.clip(su, -1, 1)) * (.82 + .18 * hu), sh(dv, np.clip(sv, -1, 1)) * (.82 + .18 * hv)
    use = np.where(a * b > .01, over, np.where(a >= b, 1., 0.)); c = np.where(use > .5, cu, cv); al = np.maximum(a, b); c = np.where(al < .004, .50, np.clip(c, .05, 1)); rng = np.random.default_rng(1); f = np.fft.fft2(rng.normal(size=(n, n))); q = np.fft.fftfreq(n) * n; s = np.real(np.fft.ifft2(f * np.exp(-(q[:, None] ** 2 + q[None] ** 2) / 2 / 14 ** 2))); s = (s - s.mean()) / s.std(); rust = np.clip((s - .9) * 1.2, 0, 1)[..., None] * .75
    rgb = np.dstack([c * .80, c * .81, c * .80]) * .78; rgb = rgb * (1 - rust) + np.dstack([c * .42, c * .22, c * .11]) * rust; px_ = np.dstack([rgb, al]).astype(np.float32); i = bpy.data.images.new('Sta_Chain', n, n, alpha=True); i.alpha_mode = 'STRAIGHT'; i.pixels.foreach_set(px_.ravel()); i.filepath_raw = OUT + '/Textures/Sta_Chain.png'; i.file_format = 'PNG'; i.save(); return round(float(al.mean()), 3)
if __name__ == '__main__':
    fresh(); print('mesh covers', chainlink()); O = []
    for m in shells() + [rails(), fence()] + feed() + feed380() + [hoist(), emer(), emerlens(), liftlamp(), lens('Lens'), W.pane(), W.screen()]:
        big = m.name in ('Stair_Walls', 'Stair_Steps', 'Gen_Plinth'); K = m.K
        if not all(K) and not big:
            o = m.build(rays=12); o.name = m.name + '_LOD0'; o.data.name = o.name; f = m.build(ao=False, only=True); f.name = m.name + '_LOD1'; f.data.name = f.name; q = [o, f]
        else: q = [m.build(ao=not big, rays=12)]
        for o in q: (lmuv(o, .20) if big else o.data.uv_layers.new(name='lm')); O.append(o); print(o.name, tris(o), end='  ')
    save(O, OUT + '/Models/Sta_Extra.fbx'); print('\nmissing materials', sorted({m.name for o in O for m in o.data.materials if not os.path.exists(OUT + '/Materials/' + m.name + '.mat')}))
