# VANTH Citadel kit (Stage I, The Threshold): generated in Blender (headless), exported to Unity as FBX.
#
#   blender -b --factory-startup --python ArtSource/Blender/Citadel/vanth_citadel_kit.py
#
# Saves ArtSource/Blender/Citadel/VANTH_CitadelKit.blend (the editable source) and writes one FBX per piece to
# Assets/Art/Models/Citadel/. Units are metres; UVs are box-projected in metres like every other VANTH mesh, so
# the shared concrete materials (and their panel detail maps) tile at the same scale everywhere.
# Colliders are added in Unity (simple boxes), never from these meshes.
import bpy, bmesh, os, math
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
OUT = os.path.join(PROJECT, "Assets", "Art", "Models", "Citadel")
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0


def box(bm, cx, cy, cz, sx, sy, sz):
    """Axis-aligned box: centre (cx, cy, cz), size (sx, sy, sz). Blender axes: Z up."""
    hx, hy, hz = sx / 2, sy / 2, sz / 2
    v = [bm.verts.new((cx + x * hx, cy + y * hy, cz + z * hz)) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    def V(x, y, z): return v[4 * x + 2 * y + z]
    for f in ((V(0,0,0), V(0,1,0), V(1,1,0), V(1,0,0)), (V(0,0,1), V(1,0,1), V(1,1,1), V(0,1,1)),
              (V(0,0,0), V(1,0,0), V(1,0,1), V(0,0,1)), (V(1,1,0), V(0,1,0), V(0,1,1), V(1,1,1)),
              (V(0,1,0), V(0,0,0), V(0,0,1), V(0,1,1)), (V(1,0,0), V(1,1,0), V(1,1,1), V(1,0,1))):
        bm.faces.new(f)


def bar(bm, p0, p1, t):
    """A square bar of thickness t from p0 to p1 (any direction)."""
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


def prism(bm, pts2d, y0, y1):
    """Extrude a convex 2D outline (x, z) between y0 and y1 (thickness along Blender Y)."""
    a = [bm.verts.new((x, y0, z)) for x, z in pts2d]
    b = [bm.verts.new((x, y1, z)) for x, z in pts2d]
    bm.faces.new(a); bm.faces.new(list(reversed(b)))
    n = len(pts2d)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((a[i], b[i], b[j], a[j]))


def ring(bm, r_out, r_in, a0, a1, seg, axis):
    """A thick ring (annulus) with its axis along 'X' or 'Y', extending from a0 to a1 on that axis."""
    def P(r, ang, s):
        c, si = math.cos(ang) * r, math.sin(ang) * r
        return (s, c, si) if axis == 'X' else (c, s, si)
    for i in range(seg):
        t0, t1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
        q = [bm.verts.new(P(r, t, s)) for (r, t, s) in (
            (r_out, t0, a0), (r_out, t1, a0), (r_out, t1, a1), (r_out, t0, a1),
            (r_in, t0, a0), (r_in, t1, a0), (r_in, t1, a1), (r_in, t0, a1))]
        bm.faces.new((q[0], q[1], q[2], q[3]))      # outer
        bm.faces.new((q[7], q[6], q[5], q[4]))      # inner
        bm.faces.new((q[4], q[5], q[1], q[0]))      # a0 side
        bm.faces.new((q[3], q[2], q[6], q[7]))      # a1 side


def finish(name, bm):
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0001)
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


# ---------------------------------------------------------------- architecture
def pillar():
    """Colossal fluted pillar, 9 m square, 160 m from the hall floor to the ceiling. Pivot at the base."""
    bm = bmesh.new()
    H = 160.0
    box(bm, 0, 0, 2, 12.5, 12.5, 4)           # plinth
    box(bm, 0, 0, 5, 10.6, 10.6, 2)
    box(bm, 0, 0, (6 + 152) / 2, 7.0, 7.0, 146)  # core
    for s in (-1, 1):                          # three fins on every face: deep vertical shadow lines
        for o in (-2.4, 0.0, 2.4):
            box(bm, o, s * 3.95, (6 + 152) / 2, 1.1, 0.9, 146)
            box(bm, s * 3.95, o, (6 + 152) / 2, 0.9, 1.1, 146)
    for k in range(1, 6):                      # thin set-back bands: the scale of a storey, repeated
        z = 6 + k * 24.0
        box(bm, 0, 0, z, 9.2, 9.2, 0.7)
    box(bm, 0, 0, 153, 10.6, 10.6, 2)         # capital
    box(bm, 0, 0, 157, 12.5, 12.5, 6)
    return finish("VC_Pillar", bm)


def rib():
    """Portal rib of the entrance throat: a stepped U-frame. Opening 16.8 x 49.5 m. Pivot at the bottom centre."""
    bm = bmesh.new()
    for s in (-1, 1):
        box(bm, s * 9.6, 0, 28, 2.4, 2.0, 56)       # legs
        box(bm, s * 8.15, 0, 24.75, 0.5, 1.2, 49.5)  # inner step
    box(bm, 0, 0, 53, 21.6, 2.0, 6)                 # beam
    box(bm, 0, 0, 49.75, 16.8, 1.2, 0.5)            # inner step under the beam
    return finish("VC_Rib", bm)


# ---------------------------------------------------------------- fragments (thickness along Y; they face the door)
def frag_tri():
    bm = bmesh.new()
    def tri(r): return [(r * math.cos(math.radians(a)), r * math.sin(math.radians(a))) for a in (90, 210, 330)]
    prism(bm, tri(0.33), -0.05, 0.05)
    prism(bm, tri(0.2), -0.075, 0.075)
    return finish("VC_FragTri", bm)


def frag_ring():
    bm = bmesh.new()
    ring(bm, 0.28, 0.12, -0.06, 0.06, 28, 'Y')
    ring(bm, 0.2, 0.16, -0.08, 0.08, 28, 'Y')
    return finish("VC_FragRing", bm)


def frag_square():
    bm = bmesh.new()
    box(bm, 0, 0, 0, 0.46, 0.1, 0.46)
    box(bm, 0, 0, 0, 0.26, 0.15, 0.26)
    return finish("VC_FragSquare", bm)


# ---------------------------------------------------------------- mechanism
def sheave():
    """The great wheel under the ceiling: rim, eight spokes, hub. Axis along X. Pivot at the hub."""
    bm = bmesh.new()
    ring(bm, 3.2, 2.7, -0.45, 0.45, 40, 'X')
    ring(bm, 2.75, 2.55, -0.6, 0.6, 40, 'X')
    for i in range(8):
        a = 2 * math.pi * i / 8
        bar(bm, (0, math.cos(a) * 0.6, math.sin(a) * 0.6), (0, math.cos(a) * 2.7, math.sin(a) * 2.7), 0.4)
    box(bm, 0, 0, 0, 1.6, 1.3, 1.3)
    return finish("VC_Sheave", bm)


def lever_base():
    bm = bmesh.new()
    box(bm, 0, 0, 0.5, 1.1, 0.9, 1.0)
    box(bm, 0, 0, 1.03, 0.7, 0.5, 0.06)
    return finish("VC_LeverBase", bm)


def lever_arm():
    """Pivot at the hinge (bottom). Rotates about X."""
    bm = bmesh.new()
    box(bm, 0, 0, 0, 0.36, 0.26, 0.26)
    box(bm, 0, 0, 0.6, 0.1, 0.1, 1.2)
    box(bm, 0, 0, 1.2, 0.5, 0.12, 0.12)
    return finish("VC_LeverArm", bm)


def cage():
    """An open iron cage, 4 x 4 x 4.2 m, hung from a yoke. Pivot at the base centre."""
    bm = bmesh.new()
    box(bm, 0, 0, 0.15, 4.0, 4.0, 0.3)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(bm, sx * 1.875, sy * 1.875, 2.25, 0.25, 0.25, 4.2)
    for s in (-1, 1):
        box(bm, 0, s * 1.875, 4.35, 4.0, 0.25, 0.25)
        box(bm, s * 1.875, 0, 4.35, 0.25, 4.0, 0.25)
        box(bm, 0, s * 1.875, 1.6, 4.0, 0.12, 0.12)
        box(bm, s * 1.875, 0, 1.6, 0.12, 4.0, 0.12)
    bar(bm, (-1.875, -1.875, 4.35), (0, 0, 5.6), 0.18)
    bar(bm, (1.875, 1.875, 4.35), (0, 0, 5.6), 0.18)
    bar(bm, (-1.875, 1.875, 4.35), (0, 0, 5.6), 0.18)
    bar(bm, (1.875, -1.875, 4.35), (0, 0, 5.6), 0.18)
    box(bm, 0, 0, 5.7, 0.5, 0.5, 0.4)
    return finish("VC_Cage", bm)


# ---------------------------------------------------------------- suspended formations
def form_cube():
    bm = bmesh.new()
    e, t = 12.0, 1.4
    for a in (-1, 1):
        for b in (-1, 1):
            bar(bm, (-e, a * e, b * e), (e, a * e, b * e), t)
            bar(bm, (a * e, -e, b * e), (a * e, e, b * e), t)
            bar(bm, (a * e, b * e, -e), (a * e, b * e, e), t)
    return finish("VC_FormCube", bm)


def form_tetra():
    bm = bmesh.new()
    s = 17.0
    pts = [Vector((s, s, s)), Vector((s, -s, -s)), Vector((-s, s, -s)), Vector((-s, -s, s))]
    for i in range(4):
        for j in range(i + 1, 4):
            bar(bm, pts[i], pts[j], 1.2)
    return finish("VC_FormTetra", bm)


def form_ring():
    bm = bmesh.new()
    for s in (-1, 1):
        box(bm, 0, 0, s * 17.5, 40, 3, 5)
        box(bm, s * 17.5, 0, 0, 5, 3, 30)
    box(bm, 0, 0, 0, 2.4, 2.4, 2.4)     # a small cube held at the centre of nothing
    return finish("VC_FormRing", bm)


pieces = [pillar(), rib(), frag_tri(), frag_ring(), frag_square(), sheave(), lever_base(), lever_arm(), cage(),
          form_cube(), form_tetra(), form_ring()]

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "VANTH_CitadelKit.blend"))

report = []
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
    report.append(f"{ob.name}: {len(ob.data.polygons)} faces, dims {tuple(round(d, 2) for d in ob.dimensions)}")
print("VANTH_CITADEL_KIT " + " | ".join(report))
