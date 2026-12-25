"""Memory Station: helpers shared by the power, generator, lift and workplace models. Fronts look towards -y."""
import json, os, math
from mathutils import Vector as V, Matrix
from stkit import *
import station_equip as E
PI = math.pi; CELLS = json.load(open(os.path.dirname(os.path.abspath(__file__)) + '/station_paper.json')); SHEET_N = 4096
RX = lambda a, p=(0, 0, 0): Matrix.Translation(p) @ Matrix.Rotation(a, 4, 'X')
RY = lambda a, p=(0, 0, 0): Matrix.Translation(p) @ Matrix.Rotation(a, 4, 'Y')
RZ = lambda a, p=(0, 0, 0): Matrix.Translation(p) @ Matrix.Rotation(a, 4, 'Z')
def uvcell(name, e=2., f=(0, 0, 1, 1)):
    """uv corners of a cell: lower left, lower right, upper right, upper left. f: only a part of it (x0, y0, x1, y1, from the top left)"""
    x, y, w, h, k = CELLS[name]; x, y, w, h = x + w * f[0], y + h * f[1], w * (f[2] - f[0]), h * (f[3] - f[1]); n = SHEET_N; u0, u1, v0, v1 = (x + e) / n, (x + w - e) / n, 1 - (y + h - e) / n, 1 - (y + e) / n; return (u0, v0), (u1, v0), (u1, v1), (u0, v1)
FINE = 4.      # lettering gets four times the pixels of the metal around it
def pic(m, a, b, c, d, name, f=(0, 0, 1, 1), mat='paper'): k = m.dens; m.dens = FINE; m.quad(a, b, c, d, mat, uvcell(name, 2., f)); m.dens = k
def plate(m, cx, cz, w, y, name, t=.003, h=None, screws=True, side='black'):
    """an engraved plate on a face at y; h follows from the picture"""
    q = CELLS[name]; h = h or w * q[3] / q[2]; x0, x1, z0, z1 = cx - w / 2, cx + w / 2, cz - h / 2, cz + h / 2; k = m.keep; m.box(x0, x1, y - t, y, z0, z1, side, 0, '+y-y'); pic(m, (x0, y - t, z0), (x1, y - t, z0), (x1, y - t, z1), (x0, y - t, z1), name)
    if screws: m.part(keep=False); [m.bolt((x, y - t, cz), (0, -1, 0), .0035, .0016, 'steel', False) for x in (x0 + .008, x1 - .008)]; m.part(keep=k)
def disc(m, c, r, name, n=(0, -1, 0), seg=36, mat='paper', f=.98):
    """a round picture facing n (default -y)"""
    x, y, w, h, k = CELLS[name]; N = SHEET_N; cx, cy, R = (x + w / 2) / N, 1 - (y + h / 2) / N, min(w, h) / 2 / N * f; n = V(n); u = V((0, 0, 1)).cross(n).normalized() if abs(n.z) < .9 else V((1, 0, 0)); u = -u if u.cross(V((0, 0, 1))).dot(n) < 0 else u; w2 = V((0, 0, 1)) if abs(n.z) < .9 else V((0, 1, 0)); c = V(c); m.part(); k0 = m.dens; m.dens = FINE
    for i in range(seg):
        a, b = 2 * PI * i / seg, 2 * PI * (i + 1) / seg; p = [c, c + (u * math.cos(a) + w2 * math.sin(a)) * r, c + (u * math.cos(b) + w2 * math.sin(b)) * r]; m.poly(p, [n] * 3, [(cx, cy), (cx + R * math.cos(a), cy + R * math.sin(a)), (cx + R * math.cos(b), cy + R * math.sin(b))], mat)
    m.dens = k0
def gauge(m, x, z, y, r, name, rim='black'):
    """round instrument on a face at y: rim, face; the needle is a part of its own. The face lies .012 before y"""
    m.lathe([(r * 1.13, 0), (r * 1.13, .020), (r * 1.09, .026), (r * 1.0, .026), (r * .985, .012)], (x, y, z), (0, -1, 0), rim, 40); disc(m, (x, y - .012, z), r * .985, name); k = m.keep; m.part(keep=False); [m.bolt((x + r * 1.06 * math.cos(a), y - .024, z + r * 1.06 * math.sin(a)), (0, -1, 0), .004, .002, 'steel', False) for a in (.8, 2.3, 3.9, 5.5)]; m.part(keep=k)
def needle(name, r, tail=.25, w=.006, mat='black'):
    """points up, turns around y; origin: the middle of the dial, on the panel"""
    m = Mod(name); y = -.017; m.part(); P = [(-w * .5, y, -r * tail), (w * .5, y, -r * tail), (w * .55, y, 0), (.0012, y, r), (-.0012, y, r), (-w * .55, y, 0)]; m.poly(P, [V((0, -1, 0))] * 6, [(p[0], p[2]) for p in P], mat); m.lathe([(r * .10, 0), (r * .10, .010), (r * .08, .012), (0, .012)], (0, y + .006, 0), (0, -1, 0), mat, 20); return m
def bezel(m, x, z, y, r=.017, mat='steel'): m.lathe([(r * 1.5, 0), (r * 1.5, .007), (r * 1.3, .011), (r * 1.02, .011), (r * 1.0, .002), (0, .002)], (x, y, z), (0, -1, 0), mat, 22)
def lens(name, r=.017):
    m = Mod(name); m.lathe([(r * .99, .003), (r * .99, .013), (r * .86, .0195), (r * .60, .0245), (r * .30, .0268), (0, .0275)], (0, 0, 0), (0, -1, 0), 'signal', 20); return m
def sheetbox(m, x0, x1, y0, y1, z0, z1, mat, b=.006, skip='+y', bolts=None, inset=.03, r=.006):
    m.box(x0, x1, y0, y1, z0, z1, mat, b, skip)
    if bolts:
        k = m.keep; m.part(keep=False); nx, nz = bolts
        for i in range(nx):
            for j in range(nz):
                if i in (0, nx - 1) or j in (0, nz - 1): m.bolt((x0 + inset + (x1 - x0 - 2 * inset) * i / max(1, nx - 1), y0, z0 + inset + (z1 - z0 - 2 * inset) * j / max(1, nz - 1)), (0, -1, 0), r, r * .8)
        m.part(keep=k)
def ibeam(m, p0, p1, h=.18, w=.09, mat='mach', up=(0, 0, 1), t=.010, caps=(1, 1)): m.extr([(-w/2, 0), (w/2, 0), (w/2, t), (t/2, t), (t/2, h-t), (w/2, h-t), (w/2, h), (-w/2, h), (-w/2, h-t), (-t/2, h-t), (-t/2, t), (-w/2, t)], p0, p1, up, mat, caps)
def hexring(m, c, n, R, k, r=.010, h=.009, mat='steel', a0=0.):
    n = unit(n); u = n.orthogonal().normalized(); w = n.cross(u); c = V(c); q = m.keep; m.part(keep=False)
    for i in range(k): a = a0 + 2 * PI * i / k; m.bolt(c + (u * math.cos(a) + w * math.sin(a)) * R, n, r, h, mat)
    m.part(keep=q)
def conduit(m, path, r=.025, mat='galv', bend=.12, clamps=(), seg=12):
    m.tube(arc(path, bend, 6), r, mat, seg)
    k = m.keep; m.part(keep=False)
    for p, n in clamps:      # a saddle: strip over the tube and a foot on the wall behind; n looks away from the wall
        p, n = V(p), unit(n); u = V((0, 0, 1)) if abs(n.z) < .5 else V((1, 0, 0)); d = (V(path[1]) - V(path[0])); m.box(*[v for q in zip(p - V((r * 1.35,) * 3), p + V((r * 1.35,) * 3)) for v in q], mat, .002)
    m.part(keep=k)
