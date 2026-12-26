"""The gloved right hand that holds the device, and the sleeve behind it. Built in the coordinates of the device (mm, front -y), so it closes around
exactly this case. All shapes are rounded cones in a distance field; where the glove touches the case it is pressed flat. Own work, no scan, no download."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'PostArtifact'))
import bpy, bmesh, numpy as np
from mathutils import Vector as V, Matrix
from station_mats import G
H = .8; LO = np.array((-78., -46., -232.)); HI = np.array((150., 150., 48.)); N = np.ceil((HI - LO) / H).astype(int); FAR = 60.
AX = [(LO[i] + H * np.arange(N[i])).astype(np.float32) for i in range(3)]
VIEWS = [((-.04, -.40, .05), (.006, 0, -.012), 34), ((-.30, -.26, .10), (0, .01, -.015), 34), ((.33, -.20, .02), (.02, .01, -.02), 34)]
# joints: x, y, z, radius
FINGERS = [[(20, 32, 8, 11.6), (-24, 28, 17, 10.0), (-49, 19, 21, 9.1), (-55.5, -2, 22, 8.0)], [(10, 33, -11, 11.8), (-37, 28, -3, 10.2), (-57, 8, -1, 9.3), (-55, -13, 0, 8.2)],
           [(6, 33, -30, 11.4), (-37, 28, -23, 9.8), (-56.5, 8, -20.5, 8.9), (-54.5, -12, -19.5, 7.9)], [(9, 31, -48, 10.4), (-27, 29, -43, 8.9), (-48, 20, -40, 8.1), (-55, 1, -39, 7.2)]]
THUMB = [(56, 37, -85, 17.5), (61.5, 11, -55, 13.4), (58.5, -13.5, -33, 11.0), (47.5, -22.0, -13.5, 9.0)]
WRIST = [(57, 45, -98, 23.5), (64, 55, -122, 22.5), (84, 84, -190, 27), (100, 106, -240, 31)]


def smin(a, b, k): h = np.maximum(k - np.abs(a - b), 0) / k; return np.minimum(a, b) - h * h * k * .25
def smax(a, b, k): return -smin(-a, -b, k)


class Field:
    def __init__(s): s.d = np.full(N, FAR, np.float32)
    def win(s, P, m):
        lo = np.min([p[:3] for p in P], 0) - m; hi = np.max([p[:3] for p in P], 0) + m; a = np.clip(((lo - LO) / H).astype(int), 0, N - 1); b = np.clip(((hi - LO) / H).astype(int) + 2, 1, N)
        return tuple(slice(i, j) for i, j in zip(a, b)), np.meshgrid(*[AX[i][a[i]:b[i]] for i in range(3)], indexing='ij', sparse=True)
    def add(s, sl, d, k): s.d[sl] = smin(s.d[sl], d, k)


def chain(P, X, fold=0., marks=(), wave=4.6):
    """distance to a bent row of rounded cones; folds of cloth at the joints"""
    best = None; S = 0.
    for a, b in zip(P, P[1:]):
        a, b = np.array(a, np.float32), np.array(b, np.float32); u = b[:3] - a[:3]; L = float(np.linalg.norm(u)); t = np.clip(sum((X[i] - a[i]) * u[i] for i in range(3)) / (L * L), 0, 1); q = np.sqrt(sum((X[i] - a[i] - t * u[i]) ** 2 for i in range(3))) - (a[3] + t * (b[3] - a[3]))
        if fold:
            s_ = S + t * L; w = 0
            for m, g in marks: w = w + g * np.exp(-((s_ - m) / 7.5) ** 2)
            q = q + fold * w * np.sin(s_ * 2 * math.pi / wave + (X[0] * .31 + X[2] * .23 + X[1] * .17))
        best = q if best is None else smin(best, q, 5.); S += L
    return best


def welt(P, side):
    """a seam lying on the surface along a finger. side: rough direction from the bone"""
    R = []; Q = [np.array(p, float) for p in P]
    for i, p in enumerate(Q):
        t = Q[min(i + 1, len(Q) - 1)][:3] - Q[max(i - 1, 0)][:3]; t = t / np.linalg.norm(t); d = np.array(side, float); d = d - t * d.dot(t); d /= np.linalg.norm(d); R.append((*(p[:3] + d * (p[3] + .10)), .85))
    e = Q[-1][:3] - Q[-2][:3]; e /= np.linalg.norm(e); d = (np.array(R[-1][:3]) - Q[-1][:3]) / Q[-1][3]; r = Q[-1][3] + .1
    for a in (.4, .8, 1.2, 1.57): R.append((*(Q[-1][:3] + (d * math.cos(a) + e * math.sin(a)) * r), .85))
    return R


def field():
    F = Field(); length = lambda P: np.cumsum([0] + [np.linalg.norm(np.subtract(b[:3], a[:3])) for a, b in zip(P, P[1:])])
    for f in FINGERS:
        s = length(f); sl, X = F.win(f, 16); F.add(sl, chain(f, X, .42, [(s[1], 1.), (s[2], .8), (4, .7)]), 3.0)
    for f, w in zip(FINGERS, ((50, 41, -80, 15.5), (55, 45, -86, 16), (54, 48, -90, 15.5), (49, 49, -91, 14.5))): sl, X = F.win([w, f[0]], 26); F.add(sl, chain([w, f[0]], X), 9.)      # the middle of the hand
    s = length(THUMB); sl, X = F.win(THUMB, 24); F.add(sl, chain(THUMB, X, .50, [(s[1], 1.), (s[2], .9)], 5.2), 11.)
    web = [(44, 30, -44, 9.5), (58, 17, -58, 8.5)]; sl, X = F.win(web, 18); F.add(sl, chain(web, X), 10.); sl, X = F.win(WRIST[:3], 32); F.add(sl, chain(WRIST[:3], X, .9, [(6, 1.), (20, 1.)], 9.), 12.)
    for P, d in ((THUMB, (1, 0, .35)), (THUMB, (-.2, -1, .3)), *[(f[1:], (0, 0, 1)) for f in FINGERS], *[(f[1:], (0, 0, -1)) for f in FINGERS]): w = welt(P[1:] if P is THUMB else P, d); sl, X = F.win(w, 4); F.add(sl, chain(w, X), 1.3)
    # the case: whatever touches it gives way
    sl, X = F.win([(-47.4, -13.0, -65.4), (47.4, 14.8, 65.4)], 9); c, h, r = (0, .9, 0), (47.5, 13.9, 65.5), 4.; q = [np.abs(X[i] - c[i]) - (h[i] - r) for i in range(3)]; box = np.sqrt(sum(np.maximum(v, 0) ** 2 for v in q)) + np.minimum(np.maximum(np.maximum(q[0], q[1]), q[2]), 0) - r; F.d[sl] = smax(F.d[sl], .25 - box, 2.2)
    return F


def sleeve():
    F = Field(); P = [(62, 52, -114, 30), (72, 67, -148, 33), (88, 90, -204, 37), (100, 107, -245, 40)]; sl, X = F.win(P, 46); a = np.array(P[0][:3]); u = np.array(P[-1][:3], float) - a; u = u / np.linalg.norm(u); s = sum((X[i] - a[i]) * u[i] for i in range(3)); d = chain(P, X)
    ang = np.arctan2(X[0] - a[0] - s * u[0], X[1] - a[1] - s * u[1]); d = d + 1.5 * np.sin(s * .30 + 1.6 * np.sin(ang * 2 + s * .05)) * np.clip((s - 14) / 20, 0, 1) + .8 * np.sin(s * .11 + ang * 3) - 1.1 * np.exp(-((s - 6) / 5.) ** 4)
    d = smax(d, -s, 1.6); d = smax(d, -(d + 2.4) if False else -(chain([(x, y, z, r - 2.6) for x, y, z, r in P], X)), 1.2); F.d[sl] = d; F.d[-3:] = FAR; F.d[:, :, :3] = FAR; return F      # a hollow sleeve with a hem


def mesh(F, name, mat):
    import openvdb as vdb
    g = vdb.FloatGrid(FAR); g.copyFromArray(F.d); p, t, q = g.convertToPolygons(isovalue=0., adaptivity=0.); p = (p * H + LO) * .001; me = bpy.data.meshes.new(name); me.from_pydata(p.tolist(), [], [list(f)[::-1] for f in t] + [list(f)[::-1] for f in q]); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.materials.append(mat); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bmesh.ops.smooth_vert(bm, verts=bm.verts, factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True); bm.to_mesh(me); bm.free(); return o


def leather():
    g = G('Glove'); M = g.math; v = g.n.new('ShaderNodeTexVoronoi'); v.feature = 'DISTANCE_TO_EDGE'; w = g.n.new('ShaderNodeTexNoise'); g.l(g.pos, w.inputs['Vector']); w.inputs['Scale'].default_value = 260; a = g.n.new('ShaderNodeVectorMath'); a.operation = 'MULTIPLY_ADD'; g.l(w.outputs[1], a.inputs[0]); a.inputs[1].default_value = (.0016,) * 3; g.l(g.pos, a.inputs[2]); g.l(a.outputs[0], v.inputs['Vector']); v.inputs['Scale'].default_value = 620
    grain = g.ramp(v.outputs['Distance'], .0, .16); big = g.noise(g.pos, 34, 6, .6); crease = g.ramp(g.math('ABSOLUTE', M('SUBTRACT', g.noise(g.scale(g.pos, (1, 1, 1)), 95, 3, .5, .9), .5)), .0, .045)      # fine folds where the leather has bent a thousand times
    pt = g.n.new('ShaderNodeNewGeometry').outputs['Pointiness']; high = g.ramp(pt, .505, .535); low = g.ramp(pt, .492, .465); c = g.mix(g.ramp(big, .3, .7), (.017, .0165, .016, 1), (.036, .035, .033, 1)); c = g.mix(M('MULTIPLY', high, g.ramp(g.noise(g.pos, 140, 6, .7), .35, .65)), c, (.105, .098, .088, 1)); c = g.mix(M('MULTIPLY', low, .7), c, (.007, .007, .007, 1)); c = g.mix(M('MULTIPLY', M('SUBTRACT', 1., crease), .35), c, (.009, .009, .009, 1))
    dust = M('MULTIPLY', g.ramp(g.noise(g.pos, 60, 8, .7), .55, .75), .20); c = g.mix(dust, c, (.17, .155, .13, 1)); r = M('ADD', .50, M('MULTIPLY', M('SUBTRACT', big, .5), .35)); r = M('SUBTRACT', M('ADD', r, M('MULTIPLY', dust, .7)), M('MULTIPLY', high, .10)); h = M('ADD', M("MULTIPLY", grain, .50), M("MULTIPLY", crease, .55)); return g.end(c, r, 0., g.bump(h, .00022, .75))


def canvas():
    g = G('Sleeve'); M = g.math; f = 2 * math.pi / .0011; a = M('SINE', M('MULTIPLY', M('ADD', g.sep.outputs[2], M('MULTIPLY', g.sep.outputs[0], .4)), f)); b = M('SINE', M('MULTIPLY', M('SUBTRACT', g.sep.outputs[0], M('MULTIPLY', g.sep.outputs[1], .8)), f)); weave = M('MULTIPLY', M('ADD', a, b), .5); big = g.noise(g.pos, 22, 7, .65)
    c = g.mix(g.ramp(big, .3, .7), (.030, .033, .026, 1), (.058, .062, .048, 1)); c = g.mix(M('MULTIPLY', g.ramp(weave, -.2, -1.), .5), c, (.012, .013, .010, 1)); return g.end(c, .88, 0., g.bump(weave, .00016, .8))


def build():
    a = mesh(field(), 'glove_high', leather()); b = mesh(sleeve(), 'sleeve_high', canvas()); low = []
    for o, n in ((a, 10500), (b, 2600)):
        q = o.copy(); q.data = o.data.copy(); bpy.context.scene.collection.objects.link(q); bpy.ops.object.select_all(action='DESELECT'); q.select_set(True); bpy.context.view_layer.objects.active = q; m = q.modifiers.new('d', 'DECIMATE'); m.ratio = n / sum(len(p.vertices) - 2 for p in q.data.polygons); m.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier='d'); low.append(q)
    out = []
    for pair, name in (((a, b), 'hand_high'), (low, 'Msg_Hand')): bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in pair]; bpy.context.view_layer.objects.active = pair[0]; bpy.ops.object.join(); pair[0].name = name; out.append(pair[0])
    out[1].hide_render = True; return out


def press(o):
    """shape key: the thumb lifted off the keys. Played quickly it is a tap"""
    o.shape_key_add(name='Basis'); k = o.shape_key_add(name='Lift'); J = V(THUMB[1][:3]) * .001; T = V(THUMB[3][:3]) * .001; d = (T - J).normalized(); axis = d.cross(V((0, -1, 0))).normalized(); L = (T - J).length; B = [V(p[:3]) * .001 for p in THUMB]
    for i, v in enumerate(o.data.vertices):
        p = v.co; t = (p - J).dot(d) / L; near = min((p - (a + (b - a) * min(1, max(0, (p - a).dot(b - a) / (b - a).length_squared)))).length for a, b in zip(B[1:], B[2:])); w = min(1, max(0, (t + .12) / .55)); w = w * w * (3 - 2 * w); w *= min(1, max(0, (.0165 - near) / .003))
        if w > 0: k.data[i].co = J + Matrix.Rotation(math.radians(13) * w, 3, axis) @ (p - J)
