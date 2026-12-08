# VANTH Citadel, the Light Relay kit: generated in Blender (headless), exported to Unity as FBX.
#
#   blender -b --factory-startup --python ArtSource/Blender/Citadel/vanth_light_relay_kit.py
#
# Saves ArtSource/Blender/Citadel/VANTH_LightRelayKit.blend (the editable source) and writes one FBX per piece to
# Assets/Art/Models/Citadel/LightRelay/. Metres, Blender Z up. Every piece's FRONT faces Blender -Y, which arrives
# in Unity as +Z (the importer's axis conversion), so a piece's Unity forward is its working direction:
#   - the lantern's lens and the beam point along +Z;
#   - a panel's polished face looks along +Z;
#   - light must travel along +Z through a lens ring: the wide stepped mouth (the intake) is on -Z,
#     the narrow nozzle on +Z.
# Pivots sit where the pieces move: turntables on their vertical axis, the shutter on its hinge, the seal rings and
# core on their centres, the seal slab and monolith at their base. Beam height is 3.0 m above the floor.
# UVs are box-projected in metres like every other VANTH mesh (the shared concrete materials tile the same).
# Colliders are made in Unity (simple boxes), never from these meshes. Animation is driven in Unity (code), so no
# actions are exported.
import bpy, bmesh, os, math, json
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
OUT = os.path.join(PROJECT, "Assets", "Art", "Models", "Citadel", "LightRelay")
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0

BEAM = 3.0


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
    """Vertical n-sided prism (or frustum when r_top is given), axis along Z."""
    rot = (math.pi / n) if rot is None else rot
    rt = r if r_top is None else r_top
    a = [bm.verts.new((cx + r * math.cos(rot + 2 * math.pi * i / n), cy + r * math.sin(rot + 2 * math.pi * i / n), z0)) for i in range(n)]
    b = [bm.verts.new((cx + rt * math.cos(rot + 2 * math.pi * i / n), cy + rt * math.sin(rot + 2 * math.pi * i / n), z1)) for i in range(n)]
    bm.faces.new(list(reversed(a))); bm.faces.new(b)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((a[i], a[j], b[j], b[i]))


def ring_y(bm, r_out, r_in, y0, y1, seg, cx=0.0, cz=0.0, r_out1=None, r_in1=None):
    """A thick ring (annulus) with its axis along Y, from y0 to y1, centred on (cx, cz). Optional radii at y1 make
    a flared (conical) ring."""
    ro1 = r_out if r_out1 is None else r_out1
    ri1 = r_in if r_in1 is None else r_in1
    def P(r, ang, y): return (cx + math.cos(ang) * r, y, cz + math.sin(ang) * r)
    for i in range(seg):
        t0, t1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
        q = [bm.verts.new(P(r, t, y)) for (r, t, y) in (
            (r_out, t0, y0), (r_out, t1, y0), (ro1, t1, y1), (ro1, t0, y1),
            (r_in, t0, y0), (r_in, t1, y0), (ri1, t1, y1), (ri1, t0, y1))]
        bm.faces.new((q[0], q[1], q[2], q[3]))
        bm.faces.new((q[7], q[6], q[5], q[4]))
        bm.faces.new((q[4], q[5], q[1], q[0]))
        bm.faces.new((q[3], q[2], q[6], q[7]))


def disc_y(bm, r, y0, y1, seg, cx=0.0, cz=0.0):
    a = [bm.verts.new((cx + math.cos(2 * math.pi * i / seg) * r, y0, cz + math.sin(2 * math.pi * i / seg) * r)) for i in range(seg)]
    b = [bm.verts.new((cx + math.cos(2 * math.pi * i / seg) * r, y1, cz + math.sin(2 * math.pi * i / seg) * r)) for i in range(seg)]
    bm.faces.new(a); bm.faces.new(list(reversed(b)))
    for i in range(seg):
        j = (i + 1) % seg
        bm.faces.new((a[j], a[i], b[i], b[j]))


def wedge_y(bm, cx, cz, ang, r0, r1, w, y0, y1):
    """A small radial wedge (pointing inward from r1 to r0) lying on a ring face, axis Y."""
    c, s = math.cos(ang), math.sin(ang)
    tx, tz = -s, c
    pts = [(cx + c * r1 + tx * w, cz + s * r1 + tz * w), (cx + c * r1 - tx * w, cz + s * r1 - tz * w), (cx + c * r0, cz + s * r0)]
    a = [bm.verts.new((x, y0, z)) for x, z in pts]
    b = [bm.verts.new((x, y1, z)) for x, z in pts]
    bm.faces.new(a); bm.faces.new(list(reversed(b)))
    for i in range(3):
        j = (i + 1) % 3
        bm.faces.new((a[j], a[i], b[i], b[j]))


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


# ---------------------------------------------------------------- the white light
def source_pedestal():
    """Stepped octagonal pedestal, fluted shaft, capital. Pivot at the floor."""
    bm = bmesh.new()
    ngon_z(bm, 8, 2.7, 0.0, 0.32)
    ngon_z(bm, 8, 2.25, 0.32, 0.6)
    ngon_z(bm, 8, 1.6, 0.6, 0.78, r_top=1.15)
    ngon_z(bm, 8, 1.0, 0.78, 2.12)
    for i in range(8):                       # flutes: thin ribs on the shaft's corners
        a = math.pi / 8 + 2 * math.pi * i / 8
        x, y = math.cos(a) * 1.02, math.sin(a) * 1.02
        bar(bm, (x, y, 0.8), (x, y, 2.1), 0.12)
    ngon_z(bm, 8, 1.12, 2.12, 2.24, r_top=1.42)
    ngon_z(bm, 8, 1.42, 2.24, 2.42)
    return finish("VL_SourcePedestal", bm)


def source_lantern():
    """The stone drum of the lantern, its crown, and the lens collar on the front (-Y). Pivot at the floor."""
    bm = bmesh.new()
    ngon_z(bm, 8, 1.05, 2.42, 3.58)
    ngon_z(bm, 8, 1.22, 3.58, 3.72)
    ngon_z(bm, 8, 1.1, 3.72, 4.5, r_top=0.28)
    ngon_z(bm, 8, 0.3, 4.5, 4.62)
    ngon_z(bm, 4, 0.22, 4.62, 5.0, rot=0.0, r_top=0.02)                  # a small point at the top
    ring_y(bm, 0.6, 0.34, -1.02, -1.22, 24, 0.0, BEAM)                    # lens collar
    ring_y(bm, 0.66, 0.5, -1.22, -1.3, 24, 0.0, BEAM)                     # its lip
    for s in (-1, 1):                                                     # cheek blocks beside the collar
        box(bm, s * 0.82, -0.98, BEAM, 0.26, 0.2, 0.9)
    return finish("VL_SourceLantern", bm)


def source_straps():
    """Iron: bands round the lantern drum and the hinge brackets over the lens. Pivot at the floor."""
    bm = bmesh.new()
    for z in (2.62, 3.4):
        for i in range(8):
            a0 = 2 * math.pi * i / 8 + math.pi / 8
            a1 = a0 + 2 * math.pi / 8
            r = 1.09
            bar(bm, (math.cos(a0) * r, math.sin(a0) * r, z), (math.cos(a1) * r, math.sin(a1) * r, z), 0.09)
    for s in (-1, 1):
        box(bm, s * 0.55, -1.22, 3.66, 0.14, 0.28, 0.14)
    return finish("VL_SourceStraps", bm)


def source_lens():
    """The glass of the lens (emissive in Unity): a disc in the collar."""
    bm = bmesh.new()
    disc_y(bm, 0.36, -1.08, -1.14, 24, 0.0, BEAM)
    return finish("VL_SourceLens", bm)


def source_shutter():
    """Iron shutter over the lens, hinged at its top edge. Pivot ON the hinge (0, -1.34, 3.66)."""
    bm = bmesh.new()
    box(bm, 0.0, 0.0, -0.66, 1.34, 0.1, 1.32)
    for x in (-0.5, 0.0, 0.5):                       # stiffening ribs
        box(bm, x, -0.07, -0.66, 0.1, 0.06, 1.24)
    for x, z in ((-0.56, -0.08), (0.56, -0.08), (-0.56, -1.24), (0.56, -1.24)):
        box(bm, x, -0.08, z, 0.1, 0.08, 0.1)          # rivets
    bar(bm, (-0.62, 0.0, 0.0), (0.62, 0.0, 0.0), 0.12)  # the hinge pin
    return finish("VL_SourceShutter", bm)


# ---------------------------------------------------------------- the panels
def mirror_plinth():
    """Round plinth with sixteen notches cut round its rim (22.5° apart). Pivot at the floor."""
    bm = bmesh.new()
    ngon_z(bm, 24, 1.62, 0.0, 0.16)
    ngon_z(bm, 24, 1.48, 0.16, 0.5)
    ngon_z(bm, 24, 1.48, 0.5, 0.56, r_top=1.4)
    for i in range(16):
        a = 2 * math.pi * i / 16
        c, s = math.cos(a), math.sin(a)
        bar(bm, (c * 1.24, s * 1.24, 0.585), (c * 1.42, s * 1.42, 0.585), 0.06)
    return finish("VL_MirrorPlinth", bm)


def mirror_turntable():
    """The turning part: disc, two posts, a lintel and the stone backing behind the polished plate.
    Pivot on the turning axis at the floor. The plate's face looks along -Y (Unity +Z)."""
    bm = bmesh.new()
    ngon_z(bm, 24, 1.22, 0.56, 0.82)
    box(bm, 0.0, -1.2, 0.69, 0.14, 0.12, 0.2)            # the pointer on the disc's front edge
    for s in (-1, 1):
        box(bm, s * 1.16, 0.12, 2.68, 0.32, 0.56, 3.72)  # posts
        box(bm, s * 1.16, 0.12, 0.98, 0.46, 0.7, 0.32)   # post feet
    box(bm, 0.0, 0.12, 4.68, 2.78, 0.6, 0.36)             # lintel
    box(bm, 0.0, 0.12, 4.98, 1.8, 0.44, 0.24)             # crest
    box(bm, 0.0, 0.32, BEAM, 2.0, 0.34, 2.64)             # stone backing (the back of the panel stops light)
    box(bm, 0.0, 0.1, BEAM + 1.36, 2.04, 0.16, 0.1)       # frame top
    box(bm, 0.0, 0.1, BEAM - 1.36, 2.04, 0.16, 0.1)       # frame bottom
    for s in (-1, 1):
        box(bm, s * 1.0, 0.1, BEAM, 0.1, 0.16, 2.8)       # frame sides
    return finish("VL_MirrorTurntable", bm)


def mirror_plate():
    """The polished plate itself, centred on the turning axis at beam height."""
    bm = bmesh.new()
    box(bm, 0.0, 0.0, BEAM, 1.9, 0.08, 2.6)
    return finish("VL_MirrorPlate", bm)


def fixed_mirror_base():
    """The old corner mirrors do not turn: a square, worn block with a broken collar. Pivot at the floor."""
    bm = bmesh.new()
    box(bm, 0.0, 0.0, 0.25, 3.0, 3.0, 0.5)
    box(bm, 0.0, 0.0, 0.53, 2.6, 2.6, 0.06)
    for i in range(10):                    # a collar of stones, two missing
        if i in (3, 7): continue
        a = 2 * math.pi * i / 10
        box(bm, math.cos(a) * 1.15, math.sin(a) * 1.15, 0.62, 0.34, 0.34, 0.12)
    return finish("VL_FixedMirrorBase", bm)


# ---------------------------------------------------------------- the lenses
def receiver_pillar():
    """Square pillar with a yoke holding the ring at beam height. Pivot at the floor."""
    bm = bmesh.new()
    box(bm, 0.0, 0.0, 0.16, 1.5, 1.5, 0.32)
    box(bm, 0.0, 0.0, 0.42, 1.2, 1.2, 0.2)
    box(bm, 0.0, 0.0, 1.21, 0.84, 0.84, 1.38)
    box(bm, 0.0, 0.0, 1.98, 1.1, 1.1, 0.16)
    for s in (-1, 1):
        bar(bm, (s * 0.42, 0.0, 2.02), (s * 1.08, 0.0, BEAM - 0.2), 0.22)   # the yoke's arms
        box(bm, s * 1.12, 0.0, BEAM, 0.26, 0.34, 0.5)                        # trunnions
    return finish("VL_ReceiverPillar", bm)


def receiver_ring():
    """The stone ring at beam height, axis along Y. The INTAKE is the wide stepped mouth on +Y (Unity -Z);
    the light leaves by the narrow nozzle on -Y (Unity +Z). Six wedges on the mouth point into the lens."""
    bm = bmesh.new()
    ring_y(bm, 1.02, 0.42, -0.24, 0.24, 32, 0.0, BEAM)                         # body
    ring_y(bm, 1.1, 0.7, 0.24, 0.4, 32, 0.0, BEAM)                             # mouth, first step
    ring_y(bm, 1.16, 0.92, 0.4, 0.52, 32, 0.0, BEAM)                           # mouth, second step
    ring_y(bm, 0.62, 0.42, -0.24, -0.5, 24, 0.0, BEAM, r_out1=0.52, r_in1=0.42)  # nozzle
    for i in range(6):
        wedge_y(bm, 0.0, BEAM, math.pi / 2 + 2 * math.pi * i / 6, 0.5, 0.68, 0.07, 0.24, 0.3)
    return finish("VL_ReceiverRing", bm)


def receiver_lens():
    bm = bmesh.new()
    disc_y(bm, 0.43, -0.03, 0.03, 32, 0.0, BEAM)
    return finish("VL_ReceiverLens", bm)


# ---------------------------------------------------------------- the monoliths
def monolith():
    """A carved monolith (2.6 x 1.4 x 6.4 m) for a floor track. Pivot at the floor."""
    bm = bmesh.new()
    box(bm, 0.0, 0.0, 0.15, 2.9, 1.7, 0.3)
    box(bm, 0.0, 0.0, 3.15, 2.6, 1.4, 5.7)
    ngon_z(bm, 4, 1.0, 6.0, 6.45, rot=math.pi / 4, r_top=0.6)   # a low pyramidal cap (stretched below)
    for z in (1.1, 4.9):                                          # bands
        box(bm, 0.0, 0.0, z, 2.66, 1.46, 0.18)
    for s in (-1, 1):                                             # a vertical channel on each broad face
        box(bm, -0.28, s * 0.72, 3.0, 0.08, 0.06, 3.4)
        box(bm, 0.28, s * 0.72, 3.0, 0.08, 0.06, 3.4)
        box(bm, 0.0, s * 0.72, 4.72, 0.64, 0.06, 0.08)
        box(bm, 0.0, s * 0.72, 1.28, 0.64, 0.06, 0.08)
    return finish("VL_Monolith", bm)


# ---------------------------------------------------------------- the seal
def seal_frame():
    """The portal in the north wall: stepped jambs and a lintel carrying three rings. Opening 12 x 22 m.
    Pivot at the floor, at the middle of the opening; the face looks along -Y (Unity +Z): it is placed turned
    to face the chamber."""
    bm = bmesh.new()
    for s in (-1, 1):
        box(bm, s * 8.5, 0.0, 11.0, 5.0, 4.0, 22.0)          # jambs
        box(bm, s * 6.4, -2.3, 11.0, 0.8, 0.6, 22.0)         # inner reveal, first step
        box(bm, s * 7.4, -2.5, 11.0, 1.2, 1.0, 22.0)         # second step
        box(bm, s * 8.5, -0.2, 0.4, 5.6, 4.6, 0.8)           # plinths
    box(bm, 0.0, 0.0, 24.5, 22.0, 4.0, 5.0)                  # lintel
    box(bm, 0.0, -2.3, 22.4, 13.6, 0.6, 0.8)                 # lintel reveal
    box(bm, 0.0, -2.45, 27.2, 23.0, 1.1, 0.5)                # cornice
    for x in (-5.0, 0.0, 5.0):                               # the three rings over the door
        ring_y(bm, 1.25, 0.95, -2.0, -2.16, 32, x, 24.6)
        disc_y(bm, 0.35, -2.0, -2.1, 16, x, 24.6)
    return finish("VL_SealFrame", bm)


def seal_slab():
    """The slab that closes the opening (12 x 22 x 2 m) and sinks into the floor. Pivot at its base centre.
    Its front (-Y, Unity +Z) carries a circular recess bed for the rings and fluting above and below."""
    bm = bmesh.new()
    box(bm, 0.0, 0.0, 11.0, 11.9, 2.0, 22.0)
    ring_y(bm, 5.7, 5.35, -1.0, -1.18, 48, 0.0, 11.0)        # a raised border round the rings
    for x in (-4.5, -3.0, -1.5, 0.0, 1.5, 3.0, 4.5):
        box(bm, x, -1.04, 2.5, 0.16, 0.08, 4.2)              # fluting under the rings
        box(bm, x, -1.04, 19.5, 0.16, 0.08, 4.2)             # and over them
    return finish("VL_SealSlab", bm)


def seal_ring_outer():
    """Outer ring (axis Y, centred on the origin), toothed round its rim, one deep key notch."""
    bm = bmesh.new()
    ring_y(bm, 5.1, 4.1, -0.3, 0.3, 64, 0.0, 0.0)
    for i in range(24):
        if i == 0: continue                                  # the key: one tooth missing
        a = 2 * math.pi * i / 24
        box(bm, math.cos(a) * 5.22, 0.0, math.sin(a) * 5.22, 0.36, 0.5, 0.36)
    for i in range(3):
        a = math.pi / 2 + 2 * math.pi * i / 3
        wedge_y(bm, 0.0, 0.0, a, 4.2, 4.9, 0.2, -0.36, -0.3)
    return finish("VL_SealRingOuter", bm)


def seal_ring_inner():
    """Inner ring (axis Y), with six spokes reaching toward the core."""
    bm = bmesh.new()
    ring_y(bm, 3.8, 2.8, -0.26, 0.26, 48, 0.0, 0.0)
    for i in range(6):
        a = 2 * math.pi * i / 6
        bar(bm, (math.cos(a) * 2.85, 0.0, math.sin(a) * 2.85), (math.cos(a) * 2.25, 0.0, math.sin(a) * 2.25), 0.3)
    for i in range(3):
        a = -math.pi / 2 + 2 * math.pi * i / 3
        wedge_y(bm, 0.0, 0.0, a, 2.9, 3.6, 0.18, -0.32, -0.26)
    return finish("VL_SealRingInner", bm)


def seal_core():
    """The core stone (axis Y) with a ring of seats for the three lights."""
    bm = bmesh.new()
    disc_y(bm, 2.2, -0.45, 0.45, 32, 0.0, 0.0)
    ring_y(bm, 1.2, 0.95, -0.45, -0.6, 32, 0.0, 0.0)
    for i in range(3):
        a = math.pi / 2 + 2 * math.pi * i / 3
        disc_y(bm, 0.28, -0.45, -0.58, 12, math.cos(a) * 1.65, math.sin(a) * 1.65)
    return finish("VL_SealCore", bm)


def seal_core_glow():
    bm = bmesh.new()
    disc_y(bm, 0.92, -0.46, -0.52, 32, 0.0, 0.0)
    return finish("VL_SealCoreGlow", bm)


pieces = [source_pedestal(), source_lantern(), source_straps(), source_lens(), source_shutter(),
          mirror_plinth(), mirror_turntable(), mirror_plate(), fixed_mirror_base(),
          receiver_pillar(), receiver_ring(), receiver_lens(), monolith(),
          seal_frame(), seal_slab(), seal_ring_outer(), seal_ring_inner(), seal_core(), seal_core_glow()]

# Every piece stays at the origin (its pivot), as exported. In the .blend they overlap; hide all but one to edit.
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "VANTH_LightRelayKit.blend"))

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
    bm = bmesh.new(); bm.from_mesh(me)
    nonmanifold = sum(1 for e in bm.edges if not e.is_manifold)
    bm.free()
    report[ob.name] = {"faces": len(me.polygons), "tris": tris, "verts": len(me.vertices), "non_manifold_edges": nonmanifold,
                       "dims_blender_xyz": [round(d, 3) for d in ob.dimensions]}
with open(os.path.join(HERE, "light_relay_kit_report.json"), "w") as f:
    json.dump(report, f, indent=1)
print("VANTH_LIGHT_RELAY_KIT " + " | ".join(f"{k}: {v['tris']} tris" for k, v in report.items()))
