# VANTH megastructure kit: generated in Blender (headless), exported to Unity as FBX.
#
#   blender -b --factory-startup --python ArtSource/Blender/vanth_megastructures.py
#
# Saves ArtSource/Blender/VANTH_Megastructures.blend (the editable source) and writes one FBX per piece to
# Assets/Art/Models/Megastructures/. Units are metres. UVs are box-projected in metres, like every other VANTH
# mesh, so the shared concrete materials tile at the same scale on all of them.
# Pieces are purely visual (no colliders in Unity) and low-poly: they are seen through fog at enormous distance.
import bpy, bmesh, os, math
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(PROJECT, "Assets", "Art", "Models", "Megastructures")
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0


def box(bm, cx, cy, cz, sx, sy, sz):
    """Axis-aligned box: centre (cx, cy, cz), size (sx, sy, sz). Blender axes: Z up."""
    hx, hy, hz = sx / 2, sy / 2, sz / 2
    v = [bm.verts.new((cx + x * hx, cy + y * hy, cz + z * hz)) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    # v index: (x,y,z) -> 4*xi + 2*yi + zi
    def V(x, y, z): return v[4 * x + 2 * y + z]
    faces = [
        (V(0,0,0), V(0,1,0), V(1,1,0), V(1,0,0)),  # bottom
        (V(0,0,1), V(1,0,1), V(1,1,1), V(0,1,1)),  # top
        (V(0,0,0), V(1,0,0), V(1,0,1), V(0,0,1)),  # -y
        (V(1,1,0), V(0,1,0), V(0,1,1), V(1,1,1)),  # +y
        (V(0,1,0), V(0,0,0), V(0,0,1), V(0,1,1)),  # -x
        (V(1,0,0), V(1,1,0), V(1,1,1), V(1,0,1)),  # +x
    ]
    for f in faces: bm.faces.new(f)


def taper(bm, cx, cy, z0, z1, sx0, sy0, sx1, sy1):
    """Frustum between z0 (size sx0 × sy0) and z1 (size sx1 × sy1)."""
    lo = [bm.verts.new((cx + x * sx0 / 2, cy + y * sy0 / 2, z0)) for x, y in ((-1,-1),(1,-1),(1,1),(-1,1))]
    hi = [bm.verts.new((cx + x * sx1 / 2, cy + y * sy1 / 2, z1)) for x, y in ((-1,-1),(1,-1),(1,1),(-1,1))]
    bm.faces.new(list(reversed(lo))); bm.faces.new(hi)
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((lo[i], lo[j], hi[j], hi[i]))


def finish(name, bm):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    # Box-projected UVs in metres.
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


# ---------------------------------------------------------------- the kit
def monolith():
    """A slab 40 × 24 m, 360 m tall: pilaster fins, set-back bands, a stepped crown. Pivot at the base."""
    bm = bmesh.new()
    W, D, H = 40.0, 24.0, 360.0
    seg = 30.0
    z = 0.0
    k = 0
    while z < H - 1:
        inset = 0.0 if k % 4 else 1.2  # every fourth course steps in: a shadow band
        box(bm, 0, 0, z + seg / 2, W - inset, D - inset, seg)
        z += seg; k += 1
    for i in range(5):  # fins on the broad faces
        x = -W / 2 + 4 + i * (W - 8) / 4
        for s in (-1, 1):
            box(bm, x, s * (D / 2 + 0.6), H / 2, 1.8, 1.2, H)
    box(bm, 0, 0, H + 3, W + 6, D + 6, 6)       # crown
    box(bm, 0, 0, H + 9, W - 6, D - 6, 6)
    box(bm, 0, 0, -4, W + 10, D + 10, 8)        # foot (hangs into the clouds)
    return finish("VM_Monolith", bm)


def pillar():
    """A square column 14 m wide and 1600 m tall (centred): placed so both ends vanish in cloud and overcast."""
    bm = bmesh.new()
    H = 1600.0
    box(bm, 0, 0, 0, 10, 10, H)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(bm, sx * 5.5, sy * 5.5, 0, 3, 3, H)  # corner shafts: deep vertical notches between them
    for i in range(-12, 13):  # collars every 64 m
        box(bm, 0, 0, i * 64.0, 16, 16, 2.5)
    return finish("VM_Pillar", bm)


def inverted_ziggurat():
    """Stepped mass hanging downward from a flat top, ending in a long needle. Pivot at the top centre."""
    bm = bmesh.new()
    w, z = 90.0, 0.0
    box(bm, 0, 0, -4, w, w, 8)
    z = -8.0
    for i in range(7):
        w -= 11.0
        h = 9.0 + i * 1.5
        box(bm, 0, 0, z - h / 2, w, w, h)
        z -= h
    taper(bm, 0, 0, z - 160, z, 1.0, 1.0, 9.0, 9.0)   # the needle
    return finish("VM_InvertedZiggurat", bm)


def cantilever():
    """A tower 30 × 30 × 220 m carrying an arm that reaches 150 m into nothing. Ribbed underside. Pivot at the base."""
    bm = bmesh.new()
    box(bm, 0, 0, 110, 30, 30, 220)
    box(bm, 0, 0, 2, 38, 38, 4)
    arm_len, arm_h, arm_d = 150.0, 18.0, 26.0
    ax = 15 + arm_len / 2
    box(bm, ax - 15, 0, 200, arm_len + 30, arm_d, arm_h)
    for i in range(18):  # ribs under the arm, getting shallower toward the tip
        x = 20 + i * 8.0
        depth = 6.0 * (1 - i / 22.0)
        box(bm, x, 0, 200 - arm_h / 2 - depth / 2, 1.6, arm_d - 2, depth)
    taper(bm, 15, 0, 120, 191, 0.1, arm_d - 4, 60, arm_d - 4)  # the haunch: a raking brace into the tower
    box(bm, 0, 0, 225, 34, 34, 10)  # cap
    return finish("VM_Cantilever", bm)


def bridge_fragment():
    """A bridge 220 m long that begins and ends in mid-air. Pivot at the centre of the deck."""
    bm = bmesh.new()
    L, Wd = 220.0, 16.0
    box(bm, 0, 0, 0, L, Wd, 3)
    for s in (-1, 1):
        box(bm, 0, s * (Wd / 2 - 2), -4.5, L - 10, 3, 6)          # longitudinal girders
        box(bm, 0, s * (Wd / 2 + 0.4), 1.8, L - 4, 0.8, 1.2)       # parapet
    for i in range(27):
        box(bm, -L / 2 + 6 + i * 8.0, 0, -3, 1.2, Wd - 1, 3)       # cross ribs
    # Broken ends: a few staggered blocks, as if the rest fell away.
    for s in (-1, 1):
        box(bm, s * (L / 2 + 4), -3, -0.5, 8, 9, 4)
        box(bm, s * (L / 2 + 9), 2, -1.5, 5, 6, 3)
    return finish("VM_BridgeFragment", bm)


def portal():
    """A freestanding gate 120 × 180 m with three nested recessed frames. Pivot at the base centre."""
    bm = bmesh.new()
    W, H, T = 120.0, 180.0, 20.0
    for k, (inset, depth) in enumerate(((0, T), (10, T - 4), (18, T - 8))):
        w, h = W - inset * 2, H - inset
        side = 14.0
        box(bm, -w / 2 + side / 2, 0, h / 2, side, depth, h)
        box(bm, w / 2 - side / 2, 0, h / 2, side, depth, h)
        box(bm, 0, 0, h - side / 2, w, depth, side)
    box(bm, 0, 0, -3, W + 16, T + 16, 6)
    return finish("VM_Portal", bm)


def stele_cluster():
    """Five thin slabs of different heights standing close together. Pivot at the base centre."""
    bm = bmesh.new()
    for i, (x, h, w) in enumerate(((-26, 140, 9), (-12, 210, 7), (0, 260, 10), (13, 175, 6), (25, 120, 8))):
        box(bm, x, (i % 2) * 6 - 3, h / 2, w, 22, h)
        box(bm, x, (i % 2) * 6 - 3, h + 1.5, w + 2, 24, 3)
    box(bm, 0, 0, -3, 70, 34, 6)
    return finish("VM_SteleCluster", bm)


pieces = [monolith(), pillar(), inverted_ziggurat(), cantilever(), bridge_fragment(), portal(), stele_cluster()]

# Save the editable source next to this script.
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "VANTH_Megastructures.blend"))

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
    report.append(f"{ob.name}: {len(ob.data.polygons)} faces, dims {tuple(round(d, 1) for d in ob.dimensions)}")
print("VANTH_KIT " + " | ".join(report))
