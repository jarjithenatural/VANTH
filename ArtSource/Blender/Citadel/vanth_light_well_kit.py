# VANTH Citadel, the Lantern Well kit: generated in Blender (headless), exported to Unity as FBX.
#
#   blender -b --factory-startup --python ArtSource/Blender/Citadel/vanth_light_well_kit.py
#
# Saves ArtSource/Blender/Citadel/VANTH_LightWellKit.blend (the editable source) and writes one FBX per piece to
# Assets/Art/Models/Citadel/LightWell/. Metres, Blender Z up, box-projected UVs in metres, no colliders, no animation.
# The importer maps Blender (x, y, z) to Unity (x, z, y): Unity +Z (a piece's forward) is Blender +Y, X is unchanged.
# The well's damaged panels, hanging yokes, cradles and brackets carry the same polished plate size (1.9 x 2.6 m) as
# the relay's panels, and their pivots sit where they turn:
#   - plates (cracked, partial) and the hanging yoke: on the plate's centre;
#   - brackets, cradles, the carriage, the door: at the floor;
#   - the hanging bridge, lift deck and lumen steps: on their walking surface (steps: on the well's axis);
#   - a drawbridge leaf: on its hinge, at its walking surface; it runs along Unity +Z from there;
#   - a rod: unit length along Unity Y, centred (Unity scales it to its span).
import bpy, bmesh, os, math, json
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
OUT = os.path.join(PROJECT, "Assets", "Art", "Models", "Citadel", "LightWell")
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0

BEAM = 3.0
PW, PH, PT = 1.9, 2.6, 0.08   # the polished plate
# (Measured on import: Blender +X stays Unity +X, Blender +Y becomes Unity +Z.) Asymmetric pieces use U(x) so their
# Unity-side numbers read as written.
def U(x): return x


# ---------------------------------------------------------------- primitives
def box(bm, cx, cy, cz, sx, sy, sz):
    hx, hy, hz = sx / 2, sy / 2, sz / 2
    v = [bm.verts.new((cx + x * hx, cy + y * hy, cz + z * hz)) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    def V(x, y, z): return v[4 * x + 2 * y + z]
    for f in ((V(0,0,0), V(0,1,0), V(1,1,0), V(1,0,0)), (V(0,0,1), V(1,0,1), V(1,1,1), V(0,1,1)),
              (V(0,0,0), V(1,0,0), V(1,0,1), V(0,0,1)), (V(1,1,0), V(0,1,0), V(0,1,1), V(1,1,1)),
              (V(0,1,0), V(0,0,0), V(0,0,1), V(0,1,1)), (V(1,0,0), V(1,1,0), V(1,1,1), V(1,0,1))):
        bm.faces.new(f)


def bar(bm, p0, p1, t):
    p0, p1 = Vector(p0), Vector(p1)
    d = (p1 - p0).normalized()
    ref = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))
    u = d.cross(ref).normalized() * t / 2
    w = d.cross(u).normalized() * t / 2
    c = [p + su * u + sw * w for p in (p0, p1) for su, sw in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    v = [bm.verts.new(x) for x in c]
    bm.faces.new((v[3], v[2], v[1], v[0])); bm.faces.new((v[4], v[5], v[6], v[7]))
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((v[i], v[j], v[4 + j], v[4 + i]))


def ngon_z(bm, n, r, z0, z1, cx=0.0, cy=0.0, rot=None, r_top=None):
    rot = (math.pi / n) if rot is None else rot
    rt = r if r_top is None else r_top
    a = [bm.verts.new((cx + r * math.cos(rot + 2 * math.pi * i / n), cy + r * math.sin(rot + 2 * math.pi * i / n), z0)) for i in range(n)]
    b = [bm.verts.new((cx + rt * math.cos(rot + 2 * math.pi * i / n), cy + rt * math.sin(rot + 2 * math.pi * i / n), z1)) for i in range(n)]
    bm.faces.new(list(reversed(a))); bm.faces.new(b)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((a[i], a[j], b[j], b[i]))


def ring_y(bm, r_out, r_in, y0, y1, seg, cx=0.0, cz=0.0):
    def P(r, ang, y): return (cx + math.cos(ang) * r, y, cz + math.sin(ang) * r)
    for i in range(seg):
        t0, t1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
        q = [bm.verts.new(P(r, t, y)) for (r, t, y) in (
            (r_out, t0, y0), (r_out, t1, y0), (r_out, t1, y1), (r_out, t0, y1),
            (r_in, t0, y0), (r_in, t1, y0), (r_in, t1, y1), (r_in, t0, y1))]
        bm.faces.new((q[0], q[1], q[2], q[3]))
        bm.faces.new((q[7], q[6], q[5], q[4]))
        bm.faces.new((q[4], q[5], q[1], q[0]))
        bm.faces.new((q[3], q[2], q[6], q[7]))


def ring_z(bm, r_out, r_in, z0, z1, seg, cx=0.0, cy=0.0):
    """A thick horizontal ring (axis Z)."""
    def P(r, ang, z): return (cx + math.cos(ang) * r, cy + math.sin(ang) * r, z)
    for i in range(seg):
        t0, t1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
        q = [bm.verts.new(P(r, t, z)) for (r, t, z) in (
            (r_out, t0, z0), (r_out, t1, z0), (r_out, t1, z1), (r_out, t0, z1),
            (r_in, t0, z0), (r_in, t1, z0), (r_in, t1, z1), (r_in, t0, z1))]
        bm.faces.new((q[0], q[1], q[2], q[3]))
        bm.faces.new((q[7], q[6], q[5], q[4]))
        bm.faces.new((q[4], q[5], q[1], q[0]))
        bm.faces.new((q[3], q[2], q[6], q[7]))


def slab_xz(bm, poly, y0, y1, xf=None):
    """A flat prism: polygon in (x, z) extruded along Y from y0 to y1. xf transforms each vertex (Matrix)."""
    a = [Vector((x, y0, z)) for x, z in poly]
    b = [Vector((x, y1, z)) for x, z in poly]
    if xf is not None:
        a = [xf @ p for p in a]; b = [xf @ p for p in b]
    va = [bm.verts.new(p) for p in a]; vb = [bm.verts.new(p) for p in b]
    bm.faces.new(va); bm.faces.new(list(reversed(vb)))
    n = len(poly)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((va[j], va[i], vb[i], vb[j]))


def inset(poly, g):
    cx = sum(p[0] for p in poly) / len(poly); cz = sum(p[1] for p in poly) / len(poly)
    out = []
    for x, z in poly:
        dx, dz = x - cx, z - cz
        l = math.hypot(dx, dz) or 1.0
        out.append((x - dx / l * g, z - dz / l * g))
    return out, (cx, cz)


def finish(name, bm):
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0001)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for loop in f.loops:
            p = loop.vert.co
            if ax == 0: loop[uv].uv = (p.y * (1 if n.x > 0 else -1), p.z)
            elif ax == 1: loop[uv].uv = (p.x * (-1 if n.y > 0 else 1), p.z)
            else: loop[uv].uv = (p.x, p.y)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = False
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    return ob


# ---------------------------------------------------------------- damaged plates (centred on their pivot)
def cracked_plate():
    """The polished plate, cracked. Four shards of the main face, each a hair out of true (the reflection breaks
    up), and the facet beyond the crack (Unity local x 0.25 .. 0.95) turned 15 degrees about the vertical, toward
    Unity +X: that is the face the weaker share of the light leaves from (RelayMirror.crackYaw)."""
    bm = bmesh.new()
    xc = 0.25
    main = [
        [(-0.95, 0.9), (-0.95, 1.3), (xc, 1.3), (xc, 0.3)],
        [(-0.95, -0.2), (-0.95, 0.9), (xc, 0.3)],
        [(-0.95, -1.3), (-0.95, -0.2), (xc, 0.3), (-0.4, -1.3)],
        [(-0.4, -1.3), (xc, 0.3), (xc, -1.3)],
    ]
    tips = [(0.6, -0.4), (-0.5, 0.7), (0.4, 0.5), (-0.7, -0.3)]
    for poly, (ta, tb) in zip(main, tips):
        p, (cx, cz) = inset(poly, 0.008)
        p = [(U(x), z) for x, z in p]; cx = U(cx)
        rot = Matrix.Translation((cx, 0, cz)) @ Matrix.Rotation(math.radians(ta), 4, 'X') @ Matrix.Rotation(math.radians(tb), 4, 'Z') @ Matrix.Translation((-cx, 0, -cz))
        slab_xz(bm, p, -PT / 2, PT / 2, rot)
    facet = [[(xc, -1.3), (xc, 0.3), (0.95, -0.1), (0.95, -1.3)], [(xc, 0.3), (xc, 1.3), (0.95, 1.3), (0.95, -0.1)]]
    # Unity: the face normal +Z turned toward +X. Blender: +Y (Unity +Z) turned toward +X is -15 degrees about Z.

    hinge = Matrix.Translation((U(xc), 0.0, 0.0)) @ Matrix.Rotation(math.radians(-15.0), 4, 'Z') @ Matrix.Translation((-U(xc), 0.0, 0.0))
    for poly in facet:
        p, _ = inset(poly, 0.008)
        slab_xz(bm, [(U(x), z) for x, z in p], -PT / 2, PT / 2, hinge)
    return finish("VW_CrackedPlate", bm)


def partial_plate():
    """The polished plate with its right side (Unity +X past local x ~0) broken away along a jagged edge.
    RelayMirror: intactMin -0.95, intactMax 0.0."""
    bm = bmesh.new()
    poly = [(-0.95, -1.3), (0.06, -1.3), (0.11, -0.95), (-0.02, -0.55), (0.12, -0.15), (0.0, 0.3),
            (0.09, 0.75), (-0.03, 1.05), (0.05, 1.3), (-0.95, 1.3)]
    slab_xz(bm, [(U(x), z) for x, z in poly], -PT / 2, PT / 2)
    return finish("VW_PartialPlate", bm)


# ---------------------------------------------------------------- hanging panels
def hang_yoke(worn):
    """A fork that hangs from a bracket on a spindle and holds a plate on trunnions (the plate tilts about Unity X).
    Pivot on the plate's centre; the spindle rises 2.5 m to the bracket's bearing. The worn yoke (the unstable
    panel) has one arm cracked through and shimmed with a wedge, and a broken collar."""
    bm = bmesh.new()
    ngon_z(bm, 10, 0.12, 1.55, 2.55)                 # spindle
    ngon_z(bm, 10, 0.2, 1.62, 1.82)                  # collar
    if worn:
        box(bm, 0.24, 0.0, 1.9, 0.12, 0.14, 0.1)     # a chipped collar stone, out of line
    box(bm, 0.0, 0.0, 1.62, 2.86, 0.3, 0.22)         # crossbar
    for s in (-1, 1):
        if worn and s > 0:
            box(bm, s * 1.36, 0.0, 1.22, 0.18, 0.3, 0.6)     # the cracked arm: upper part...
            box(bm, s * 1.37, 0.012, 0.36, 0.18, 0.3, 0.98)  # ...and lower, a hair out of line
            box(bm, s * 1.24, 0.0, 0.88, 0.08, 0.34, 0.12)   # a wedge driven into the crack
        else:
            box(bm, s * 1.36, 0.0, 0.76, 0.18, 0.3, 1.76)    # arms
        box(bm, s * 1.24, 0.0, 0.0, 0.12, 0.34, 0.34)        # trunnion bosses
    return finish("VW_HangYokeWorn" if worn else "VW_HangYoke", bm)


def bracket(reach, name):
    """A stone post at the gallery's edge and an arm reaching out over the well, with the bearing the yoke hangs
    from at its end. Pivot at the floor on the post's centre; the arm runs along Unity +Z and the bearing is
    'reach' metres out, over the plate's centre (which hangs 3 m above this floor)."""
    bm = bmesh.new()
    box(bm, 0.0, 0.0, 0.15, 1.1, 1.1, 0.3)           # foot
    box(bm, 0.0, 0.0, 3.15, 0.8, 0.8, 5.7)           # post
    box(bm, 0.0, 0.0, 6.12, 1.0, 1.0, 0.24)          # cap
    L = reach + 0.55
    box(bm, 0.0, L / 2 - 0.2, 5.68, 0.7, L + 0.4, 0.64)    # arm
    ngon_z(bm, 12, 0.36, 5.08, 6.04, 0.0, reach)             # bearing housing
    ngon_z(bm, 12, 0.42, 6.04, 6.18, 0.0, reach)
    if reach > 2.5:
        bar(bm, (0.0, 0.3, 3.4), (0.0, reach * 0.62, 5.38), 0.42)     # strut
    return finish(name, bm)


def bracket_wheel():
    """The iron hand-wheel on a bracket's post (the panel is turned from the gallery). Pivot at the floor on the
    post's centre, like the bracket; the wheel faces the gallery (Unity -Z)."""
    bm = bmesh.new()
    ring_y(bm, 0.46, 0.38, -0.58, -0.5, 20, 0.0, 1.3)
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        bar(bm, (0.0, -0.54, 1.3), (math.cos(a) * 0.42, -0.54, 1.3 + math.sin(a) * 0.42), 0.05)
    ngon_z(bm, 8, 0.09, 1.21, 1.39, 0.0, -0.48)
    box(bm, 0.0, -0.45, 1.3, 0.14, 0.1, 0.14)
    return finish("VW_BracketWheel", bm)


def tilt_cradle():
    """A fixed stand that holds a plate tipped on trunnions at beam height (3 m): it sends level light up a shaft,
    or brings it down. Compact (2.2 m base) so steps can wind round it. Pivot at the floor."""
    bm = bmesh.new()
    box(bm, 0.0, 0.0, 0.25, 2.2, 2.2, 0.5)
    box(bm, 0.0, 0.0, 0.56, 1.9, 1.9, 0.12)
    for s in (-1, 1):
        box(bm, s * 1.3, 0.0, 1.96, 0.26, 0.5, 2.8)       # posts
        box(bm, s * 1.3, 0.0, 3.42, 0.34, 0.6, 0.16)      # caps
        box(bm, s * 1.15, 0.0, BEAM, 0.12, 0.34, 0.34)    # trunnion bosses
        bar(bm, (s * 1.3, -0.25, 0.62), (s * 1.3, -0.25, 1.4), 0.08)
    return finish("VW_TiltCradle", bm)


# ---------------------------------------------------------------- what the light holds up
def hang_slab():
    """The hanging bridge: a stone slab 8.4 m long (Unity X), 3 m wide, iron straps across it and an eye at each
    corner where the rods take it (Unity local (+-3.8, 0.1, +-1.3)). Pivot at the centre of its walking surface."""
    bm = bmesh.new()
    box(bm, 0.0, 0.0, -0.28, 8.4, 3.0, 0.56)
    for x in (-3.0, 0.0, 3.0):
        box(bm, x, 0.0, -0.02, 0.22, 3.08, 0.06)          # straps (4 cm proud: never coplanar)
        box(bm, x, 0.0, -0.3, 0.24, 3.1, 0.5)
    for sx in (-1, 1):
        for sy in (-1, 1):
            ring_y(bm, 0.16, 0.08, -0.05, 0.05, 10, sx * 3.8, 0.12)
            box(bm, sx * 3.8, sy * 1.3, 0.02, 0.36, 0.36, 0.08)
    # A strip of lumen stone set in the underside (dark until the bridge holds).
    return finish("VW_HangSlab", bm)


def lumen_step():
    """One of the steps of light that wind round the vertical beam: a 30-degree sector of a ring (r 1.7 .. 3.5),
    0.5 m deep, centred on Unity +Z from the well's axis. Pivot on the axis, at its walking surface."""
    bm = bmesh.new()
    n = 5
    r0, r1 = 1.7, 3.5
    a0, a1 = math.radians(-15.0), math.radians(15.0)
    pts = []
    for i in range(n + 1):
        a = a0 + (a1 - a0) * i / n
        pts.append((math.sin(a) * r1, math.cos(a) * r1))
    for i in range(n, -1, -1):
        a = a0 + (a1 - a0) * i / n
        pts.append((math.sin(a) * r0, math.cos(a) * r0))
    top = [bm.verts.new((x, y, 0.0)) for x, y in pts]
    bot = [bm.verts.new((x, y, -0.5)) for x, y in pts]
    m = len(pts)
    # Quads between the arcs (top and bottom), then the four sides.
    for i in range(n):
        o0, o1, i0, i1 = i, i + 1, m - 1 - i, m - 2 - i
        bm.faces.new((top[o0], top[o1], top[i1], top[i0]))
        bm.faces.new((bot[i0], bot[i1], bot[o1], bot[o0]))
    for i in range(m):
        j = (i + 1) % m
        bm.faces.new((top[j], top[i], bot[i], bot[j]))
    return finish("VW_LumenStep", bm)


def vein_ring():
    """A ring of lumen stone the vertical light passes through (it wakes the steps). Horizontal, r 0.62 .. 0.95."""
    bm = bmesh.new()
    ring_z(bm, 0.95, 0.62, -0.14, 0.14, 24)
    return finish("VW_VeinRing", bm)


def draw_leaf():
    """A leaf of the drawbridge: 14.9 m from its hinge (along Unity +Z), 6 m wide, 1 m deep, ribbed below, a drum
    at the hinge. Pivot on the hinge line at the walking surface."""
    bm = bmesh.new()
    L = 14.9
    box(bm, 0.0, L / 2, -0.35, 6.0, L, 0.7)
    for x in (-2.2, 0.0, 2.2):
        box(bm, x, L / 2 + 0.2, -0.85, 0.5, L - 1.2, 0.4)    # ribs
    for i in range(5):
        box(bm, 0.0, 1.5 + i * 3.0, -0.02, 6.06, 0.16, 0.06)   # iron bands across (4 cm proud)
    bar(bm, (-3.2, 0.0, -0.5), (3.2, 0.0, -0.5), 0.9)          # hinge drum
    return finish("VW_DrawLeaf", bm)


def lift_deck():
    """The lift's deck: 5.6 m square, 0.6 m deep with a rim and four chain eyes. Pivot on its walking surface."""
    bm = bmesh.new()
    box(bm, 0.0, 0.0, -0.3, 5.6, 5.6, 0.6)
    for s in (-1, 1):
        box(bm, s * 2.72, 0.0, 0.05, 0.16, 5.6, 0.1)
        box(bm, 0.0, s * 2.72, 0.05, 5.28, 0.16, 0.1)
        for t in (-1, 1):
            ring_y(bm, 0.18, 0.09, -0.05, 0.05, 10, s * 2.4, 0.3) if t > 0 else None  # chain eyes, one each side
    box(bm, 0.0, 0.0, -0.75, 4.4, 4.4, 0.3)
    return finish("VW_LiftDeck", bm)


def carriage():
    """The partial panel's carriage: a low sled on runners with two posts and a lintel, open behind (light that
    meets the missing part of the plate goes on through). The plate hangs at beam height between the posts.
    Pivot at the floor."""
    bm = bmesh.new()
    box(bm, 0.0, 0.0, 0.2, 3.3, 2.0, 0.4)
    for s in (-1, 1):
        box(bm, 0.0, s * 0.6, 0.0, 3.0, 0.24, 0.12)              # runners along the slide (Unity x), over the rails
        box(bm, s * 1.32, 0.0, 2.5, 0.3, 0.5, 4.2)             # posts
        box(bm, s * 1.12, 0.0, BEAM, 0.12, 0.3, 0.3)           # trunnion bosses
    box(bm, 0.0, 0.0, 4.76, 3.0, 0.56, 0.32)                   # lintel
    box(bm, 0.0, 0.0, BEAM + 1.36, 2.04, 0.12, 0.08)           # frame top (the plate's)
    box(bm, 0.0, 0.0, BEAM - 1.36, 2.04, 0.12, 0.08)           # frame bottom
    return finish("VW_Carriage", bm)


def door_slab():
    """The door at the top of the well: 4.6 m wide, 5.6 m tall, 0.8 m deep, three sunk panels each side. Pivot at
    the bottom centre."""
    bm = bmesh.new()
    box(bm, 0.0, 0.0, 2.8, 4.6, 0.8, 5.6)
    for s in (-1, 1):
        for i in range(3):
            box(bm, 0.0, s * 0.42, 0.9 + i * 1.8, 3.6, 0.06, 1.4)    # raised panels (6 cm proud)
    return finish("VW_DoorSlab", bm)


def ring_collar():
    """A square stone collar that seats a lens ring in a wall: 3 m square, 1 m deep, round throat r 1.18.
    Centred at beam height like the ring (axis along Unity Z)."""
    bm = bmesh.new()
    seg = 24
    for i in range(seg):
        t0, t1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
        def sq(t):
            c, s = math.cos(t), math.sin(t)
            k = 1.5 / max(abs(c), abs(s))
            return (c * k, s * k)
        for (y0, y1) in ((-0.5, 0.5),):
            o0, o1 = sq(t0), sq(t1)
            q = [bm.verts.new(p) for p in (
                (o0[0], y0, BEAM + o0[1]), (o1[0], y0, BEAM + o1[1]), (o1[0], y1, BEAM + o1[1]), (o0[0], y1, BEAM + o0[1]),
                (math.cos(t0) * 1.18, y0, BEAM + math.sin(t0) * 1.18), (math.cos(t1) * 1.18, y0, BEAM + math.sin(t1) * 1.18),
                (math.cos(t1) * 1.18, y1, BEAM + math.sin(t1) * 1.18), (math.cos(t0) * 1.18, y1, BEAM + math.sin(t0) * 1.18))]
            bm.faces.new((q[0], q[1], q[2], q[3]))
            bm.faces.new((q[7], q[6], q[5], q[4]))
            bm.faces.new((q[4], q[5], q[1], q[0]))
            bm.faces.new((q[3], q[2], q[6], q[7]))
    return finish("VW_RingCollar", bm)


def veil():
    """The pale stone disc that hides a lens in its recess: 3.3 m across, 0.36 m thick, carved with two rings.
    Lumen stone: light wakes it and it rolls aside. Centred on its pivot, axis along Unity Z."""
    bm = bmesh.new()
    seg = 32
    a = [bm.verts.new((math.cos(2 * math.pi * i / seg) * 1.65, -0.18, math.sin(2 * math.pi * i / seg) * 1.65)) for i in range(seg)]
    b = [bm.verts.new((math.cos(2 * math.pi * i / seg) * 1.65, 0.18, math.sin(2 * math.pi * i / seg) * 1.65)) for i in range(seg)]
    bm.faces.new(a); bm.faces.new(list(reversed(b)))
    for i in range(seg):
        j = (i + 1) % seg
        bm.faces.new((a[j], a[i], b[i], b[j]))
    ring_y(bm, 1.3, 1.18, -0.24, -0.18, 32)
    ring_y(bm, 0.7, 0.58, -0.24, -0.18, 32)
    return finish("VW_Veil", bm)


def rod():
    """An iron hanging rod, unit length along Unity Y, centred (scaled to its span)."""
    bm = bmesh.new()
    ngon_z(bm, 8, 0.055, -0.5, 0.5)
    return finish("VW_Rod", bm)


pieces = [cracked_plate(), partial_plate(), hang_yoke(False), hang_yoke(True),
          bracket(2.1, "VW_BracketShort"), bracket(4.6, "VW_BracketLong"), bracket_wheel(), tilt_cradle(),
          hang_slab(), lumen_step(), vein_ring(), draw_leaf(), lift_deck(), carriage(), door_slab(),
          ring_collar(), veil(), rod()]

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "VANTH_LightWellKit.blend"))

report = {}
for ob in pieces:
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    path = os.path.join(OUT, ob.name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
        axis_forward='-Z', axis_up='Y', bake_space_transform=True,
        mesh_smooth_type='FACE', use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False)
    me = ob.data
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    report[ob.name] = {"faces": len(me.polygons), "tris": tris, "verts": len(me.vertices),
                       "dims_blender_xyz": [round(d, 3) for d in ob.dimensions]}
with open(os.path.join(HERE, "light_well_kit_report.json"), "w") as f:
    json.dump(report, f, indent=1)
print("VANTH_LIGHT_WELL_KIT " + " | ".join(f"{k}: {v['tris']} tris" for k, v in report.items()))
