"""The messaging device: an old field terminal, about 9 x 13 x 2.5 cm. Front towards -y, x to the right, z up; origin in the middle of the body.
The screen itself is a plain square that Unity lays into the window: middle (-6.5, -9.4, 23.0) mm, 65 x 58.5 mm (160 x 144 dots).
Own design, nothing copied from an existing product."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'PostArtifact'))
import bpy
from mathutils import Vector as V, Matrix
from stkit import *
MM = .001; PI = math.pi
SCREEN = (-6.5, 23.0, 65.0, 58.5); FACE = -11.0; GLASS = -9.4      # middle x, z, width, height; front face and glass in y (mm)
ROWS = [3.2, 11.0, 18.8]; KEYX = 35.4                              # the three answer keys stand next to the three lowest lines (from the bottom edge of the screen up)


def outline(cx, cz, w, h, r, seg=6):
    """rounded rectangle, counter-clockwise from the front (x right, z up): [(x, z, nx, nz)]"""
    r = min(r, w / 2 - .01, h / 2 - .01); O = []
    for qx, qz, a0 in ((1, -1, -PI / 2), (1, 1, 0), (-1, 1, PI / 2), (-1, -1, PI)):
        for i in range(seg + 1): a = a0 + PI / 2 * i / seg; O.append((cx + qx * (w / 2 - r) + r * math.cos(a), cz + qz * (h / 2 - r) + r * math.sin(a), math.cos(a), math.sin(a)))
    return O


def slab(m, cx, cz, w, h, r, steps, mat, seg=6, front=True, back=True, hole=None, tone=None):
    """a rounded plate. steps: [(y, inset)] from the front to the back, in mm; hole: outline of a window in the front face"""
    m.part(tone); O = outline(cx, cz, w, h, r, seg); n = len(O); P = lambda o, y, i: V((o[0] - o[2] * i, y, o[1] - o[3] * i)) * MM; S = [V((b[1] - a[1], -(b[0] - a[0]))) if False else (b[0] - a[0], b[1] - a[1]) for a, b in zip(steps, steps[1:])]
    N = []      # (outwards, towards y) per ring segment
    for dy, di in S: l = math.hypot(dy, di) or 1; N.append((dy / l, di / l))
    run = 0
    for k, ((y0, i0), (y1, i1)) in enumerate(zip(steps, steps[1:])):
        a = b = N[k]; ln = math.hypot(y1 - y0, i1 - i0)
        if k and N[k - 1][0] * N[k][0] + N[k - 1][1] * N[k][1] > .55: a = tuple((p + q) / 2 for p, q in zip(N[k - 1], N[k]))
        if k + 1 < len(N) and N[k + 1][0] * N[k][0] + N[k + 1][1] * N[k][1] > .55: b = tuple((p + q) / 2 for p, q in zip(N[k + 1], N[k]))
        for j in range(n):
            p, q = O[j], O[(j + 1) % n]; f = lambda o, s: V((o[2] * s[0], s[1], o[3] * s[0])); d = math.hypot(q[0] - p[0], q[1] - p[1])
            if d < 1e-6 and abs(p[2] - q[2]) < 1e-6: continue
            m.poly((P(p, y0, i0), P(q, y0, i0), P(q, y1, i1), P(p, y1, i1)), [f(p, a), f(q, a), f(q, b), f(p, b)], [(j * MM, run * MM), ((j + 1) * MM, run * MM), ((j + 1) * MM, (run + ln) * MM), (j * MM, (run + ln) * MM)], mat, 1. if ln < 2.5 and abs(N[k][0] * N[k][1]) > .05 else 0.)
        run += ln
    y, i = steps[0]; F = V((0, -1, 0))
    if front and hole:
        for j in range(n): q = (P(O[j], y, i), P(O[(j + 1) % n], y, i), P(hole[(j + 1) % n], y, 0), P(hole[j], y, 0)); m.poly(q, [F] * 4, [(v.x, v.z) for v in q], mat)
    elif front: q = [P(o, y, i) for o in O]; m.poly(q, [F] * n, [(v.x, v.z) for v in q], mat)
    y, i = steps[-1]
    if back: q = [P(o, y, i) for o in O][::-1]; m.poly(q, [-F] * n, [(v.x, v.z) for v in q], mat)


def word(m, text, x, z, size, y, mat='ink', align='CENTER', wide=1.):
    """lettering: the outlines of a font (DIN-like) as thin flat faces just before the surface"""
    c = bpy.data.curves.new('t', 'FONT'); c.body = text; c.size = size * MM * 1.38; c.align_x = align; c.align_y = 'CENTER'; c.resolution_u = 2; c.font = bpy.data.fonts.load('C:/Windows/Fonts/bahnschrift.ttf', check_existing=True); o = bpy.data.objects.new('t', c); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.update()
    e = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); m.part()
    for p in e.polygons: q = [V((x * MM + e.vertices[i].co.x * wide, y * MM, z * MM + e.vertices[i].co.y)) for i in p.vertices]; m.poly(q, [V((0, -1, 0))] * len(q), [(v.x, v.z) for v in q], mat)
    bpy.data.objects.remove(o); bpy.data.meshes.remove(e)


def key(m, x, z, w, h, mat='key', up=1.5, r=1.1, label=None, size=2.4, base=FACE, ink='ink'):
    """a key with a soft dish, standing in a dark gap"""
    k = m.keep; m.keep = k; slab(m, x, z, w + .9, h + .9, r + .4, [(base - .04, 0), (base + .2, 0)], 'void', 4, back=False)
    slab(m, x, z, w, h, r, [(base - up, .75), (base - up + .18, .32), (base - up + .55, .06), (base + .1, 0)], mat, 4, back=False)
    if label: word(m, label, x, z, size, base - up - .03, ink)


def body():
    m = Mod('Msg_Body'); m.keep = True; W, H = 92, 128; sx, sz, sw, sh = SCREEN
    window = outline(sx, sz, sw + 7, sh + 7, 3.4, 9); C = 'case'
    slab(m, 0, 0, W, H, 10, [(FACE, 2.2), (FACE + .5, .95), (FACE + 1.6, .15), (FACE + 3.0, 0), (.2, 0), (.5, .7)], C, 9, back=False, hole=window)      # the front shell
    slab(m, 0, 0, W, H, 10, [(.5, .7), (1.3, .7)], 'void', 9, front=False, back=False)                                                                      # the seam
    slab(m, 0, 0, W, H, 10, [(1.3, .7), (1.6, 0), (9.0, 0), (11.0, 1.4), (12.0, 4.0)], 'back', 9, front=False)                                               # the back shell
    # the window: a sloping frame down to the glass
    O = window; I = outline(sx, sz, sw + 1.6, sh + 1.6, 1.4, 9); n = len(O)
    for j in range(n):
        p, q, a, b = O[j], O[(j + 1) % n], I[j], I[(j + 1) % n]; f = lambda o: V((-o[2] * .5, -.87, -o[3] * .5)); P = [V((p[0], FACE, p[1])), V((q[0], FACE, q[1])), V((b[0], GLASS + .1, b[1])), V((a[0], GLASS + .1, a[1]))]; m.part(); m.poly([v * MM for v in P], [f(p), f(q), f(b), f(a)], [(v.x * MM, v.z * MM) for v in P], 'bezel', 0.)
    x0, x1, z0, z1 = sx - sw / 2 - 1.2, sx + sw / 2 + 1.2, sz - sh / 2 - 1.2, sz + sh / 2 + 1.2; y = (GLASS + .15) * MM; m.quad((x0 * MM, y, z0 * MM), (x1 * MM, y, z0 * MM), (x1 * MM, y, z1 * MM), (x0 * MM, y, z1 * MM), 'void')
    # rubber boots at both ends, thicker than the case
    for cz, hh in ((57.8, 14.4), (-58.6, 12.8)): slab(m, 0, cz, W + 3.2, hh, 6.2, [(FACE - 1.3, 2.4), (FACE - .9, 1.1), (FACE, .25), (FACE + 1.4, 0), (10.6, 0), (12.6, 1.0), (13.2, 2.6)], 'rub', 7)
    for i in range(7): x = -26 + i * 8.667; slab(m, x, -58.6, 4.6, 7.4, 1.6, [(FACE - 1.9, .7), (FACE - 1.6, .25), (FACE - 1.2, 0)], 'rub', 3, back=False)
    # head: loudspeaker, the socket of the lamp, the name
    for i in range(9): slab(m, -26 + i * 2.6, 58.0, 1.2, 7.4, .59, [(FACE - 1.34, 0), (FACE - 1.0, 0)], 'void', 3, back=False)
    m.lathe([(3.9 * MM, 0), (3.9 * MM, .5 * MM), (3.4 * MM, .9 * MM), (2.7 * MM, .9 * MM), (2.6 * MM, .2 * MM)], (33 * MM, (FACE - 1.28) * MM, 58 * MM), (0, -1, 0), 'metalc', 28)
    word(m, 'FT-2', 12.5, 58.2, 4.3, FACE - 1.36, 'ink', wide=1.05)
    # answer keys next to the lowest lines; above them a slider for the volume
    for i, dz in enumerate(ROWS[::-1]):
        z = sz - sh / 2 + dz; m.box(30.4 * MM, 31.4 * MM, (FACE - .03) * MM, FACE * MM, (z - .35) * MM, (z + .35) * MM, 'ink', 0)
    slab(m, KEYX, 34.0, 5.2, 21, 2.5, [(FACE - .05, 0), (FACE + .2, 0)], 'void', 5, back=False); slab(m, KEYX, 39.5, 4.2, 6.4, 1.6, [(FACE - 1.7, 1.0), (FACE - 1.4, .3), (FACE, 0)], 'metalc', 4, back=False)
    for i in range(3): m.box((KEYX - 1.7) * MM, (KEYX + 1.7) * MM, (FACE - 1.85) * MM, (FACE - 1.6) * MM, (38 + i * 1.5 - .3) * MM, (38 + i * 1.5 + .3) * MM, 'void', 0)
    for i in range(6): m.box((KEYX - 5.2) * MM, (KEYX - 3.6 + (i % 5 == 0) * .4) * MM, (FACE - .03) * MM, FACE * MM, (26 + i * 3.2 - .16) * MM, (26 + i * 3.2 + .16) * MM, 'ink', 0)
    # keyboard
    A = ['QWERTYUIOP', 'ASDFGHJKL', 'ZXCVBNM']
    for r, row in enumerate(A):
        for i, ch in enumerate(row): key(m, -37.0 + i * 8.0 + (0, 2.6, 6.6)[r], -16.4 - r * 7.6, 6.7, 6.0, 'key', 1.35, 1.3, ch, 2.7)
    key(m, 37.6, -24.0, 6.7, 6.0, 'keyd', 1.35, 1.3, '<', 2.7); key(m, 32.0, -31.6, 14.6, 6.0, 'keyd', 1.35, 1.3, 'DEL', 2.0); key(m, -31.6, -39.2, 17.6, 6.0, 'keyd', 1.35, 1.3, 'SHIFT', 2.0); key(m, -1.6, -39.2, 39.6, 6.0, 'key', 1.35, 1.3)
    slab(m, -28.5, -46.6, 26, 4.0, .6, [(FACE - .35, .1), (FACE, 0)], "plate", 3, back=False); word(m, 'FIELD TERMINAL', -28.5, -46.6, 1.75, FACE - .38, 'inkd')
    # screws, the wheel on the left, the wake button on the right, the aerial
    for x in (-41.3, 41.3):
        for z in (47.0, -47.8): m.lathe([(2.6 * MM, 0), (2.6 * MM, .15 * MM), (2.3 * MM, .5 * MM), (1.2 * MM, .5 * MM), (1.05 * MM, -.3 * MM), (0, -.3 * MM)], (x * MM, FACE * MM, z * MM), (0, -1, 0), 'metalc', 18)
    m.box(-46.35 * MM, -45.8 * MM, -8.2 * MM, -.8 * MM, 13 * MM, 31 * MM, 'void', 0); w = [(6.6 * MM, 0), (7.2 * MM, .5 * MM), (7.2 * MM, 4.6 * MM), (6.6 * MM, 5.1 * MM)]; c = V((-40.6, -4.5 - 2.55, 22)) * MM; m.lathe([(0, 0)] + w + [(0, 5.1 * MM)], c, (0, 1, 0), 'rub', 40)
    for i in range(30): a = 2 * PI * i / 30; q = c + V((math.cos(a) * 7.2, 0, math.sin(a) * 7.2)) * MM; m.cyl(q + V((0, .7, 0)) * MM, q + V((0, 4.4, 0)) * MM, .42 * MM, 'rub', 6, 0)
    m.box(45.8 * MM, 47.3 * MM, -7.4 * MM, -1.6 * MM, 26 * MM, 38 * MM, 'keyd', .7 * MM); m.box(45.8 * MM, 46.06 * MM, -8.2 * MM, -.8 * MM, 25.2 * MM, 38.8 * MM, 'void', 0)
    p = V((-34.5, 1.5, 64)) * MM; m.lathe([(6.4 * MM, 0), (6.4 * MM, 2.2 * MM), (5.6 * MM, 3.0 * MM), (5.0 * MM, 3.0 * MM), (5.0 * MM, 4.4 * MM)], p, (0, 0, 1), 'metalc', 28); pr = [(5.0, 4.4)]
    for i in range(6): h = 5.0 + i * 3.6; pr += [(5.0 - i * .12, h), (5.0 - i * .12, h + 2.5), (4.3 - i * .12, h + 2.8), (4.3 - i * .12, h + 3.4)]
    pr += [(4.35, 27.2), (4.2, 31), (3.2, 33.2), (0, 33.8)]; m.lathe([(r * MM, h * MM) for r, h in pr], p, (0, 0, 1), 'rub', 26)
    # the back: battery cover, clip
    slab(m, 0, -6, 66, 74, 5, [(12.0, 0), (13.6, .2), (14.4, 1.2)], 'back', 6, front=False)
    for i in range(6): slab(m, 0, -34 + i * 5.4, 46, 2.2, 1.0, [(14.4, 0), (15.1, .3)], 'back', 3, front=False)
    m.part(); return m


def answer(i):
    """origin on the face of the case. No digit on it: the number keys of the keyboard belong to the inventory"""
    m = Mod(f'Msg_Key{i}'); key(m, 0, 0, 7.6, 6.2, 'keya', 2.1, 1.4, None, 3.1, 0.); m.box(-1.7 * MM, 1.7 * MM, -2.13 * MM, -2.0 * MM, -.42 * MM, .42 * MM, 'inkg', 0); return m
def send(): m = Mod('Msg_Send'); key(m, 0, 0, 16.6, 6.0, 'keya', 1.6, 1.3, 'SEND', 2.1, 0., 'inkg'); return m
def lamp():
    m = Mod('Msg_Lamp'); m.lathe([(2.6 * MM, 0), (2.5 * MM, .7 * MM), (2.0 * MM, 1.3 * MM), (1.1 * MM, 1.7 * MM), (0, 1.8 * MM)], (0, 0, 0), (0, -1, 0), 'lens', 24); return m


SPOT = dict(Msg_Body=(0, 0, 0), Msg_Send=(28.2, FACE, -39.2), Msg_Lamp=(33, FACE - 1.4, 58), **{f'Msg_Key{i + 1}': (KEYX, FACE, SCREEN[1] - SCREEN[3] / 2 + ROWS[::-1][i]) for i in range(3)})      # mm
def device(): return [body(), answer(1), answer(2), answer(3), send(), lamp()]
