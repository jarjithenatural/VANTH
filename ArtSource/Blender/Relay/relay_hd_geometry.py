# VANTH Relay kit, HD pass: geometry. Run inside Blender (live session or `blender -b --python`).
# Builds the Vessel body, Vessel core and Echo tablet in the collection "VR_Relay_HD" in the current file.
# Same envelopes as the gameplay placeholders (see Assets/Art/ASSETS.md); Blender Z up, metres.
# Each piece: shells unioned with an exact boolean, chamfered with a 3-segment bevel (hardened normals),
# triangulated (so baked normal maps match Unity exactly), then smart-UV unwrapped for its own texture set.
import bpy, bmesh, math
from mathutils import Vector

COLL = "VR_Relay_HD"


def coll():
    c = bpy.data.collections.get(COLL)
    if c is None:
        c = bpy.data.collections.new(COLL)
        bpy.context.scene.collection.children.link(c)
    return c


def scratch():
    c = bpy.data.collections.get("VR_tmp")
    if c is None:
        c = bpy.data.collections.new("VR_tmp")
        bpy.context.scene.collection.children.link(c)
    return c


def obj_from_bm(name, bm, target=None):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me)
    (target or scratch()).objects.link(ob)
    return ob


def box(name, c, s):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((c[0] + v.co.x * s[0], c[1] + v.co.y * s[1], c[2] + v.co.z * s[2]))
    return obj_from_bm(name, bm)


def frustum(name, z0, z1, w0, w1, cx=0.0, cy=0.0):
    bm = bmesh.new()
    a = [bm.verts.new((cx + x * w0 / 2, cy + y * w0 / 2, z0)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    b = [bm.verts.new((cx + x * w1 / 2, cy + y * w1 / 2, z1)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    bm.faces.new(list(reversed(a))); bm.faces.new(b)
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return obj_from_bm(name, bm)


def bar(name, p0, p1, t):
    bm = bmesh.new()
    p0, p1 = Vector(p0), Vector(p1)
    d = (p1 - p0).normalized()
    ref = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))
    u = d.cross(ref).normalized() * t / 2
    w = d.cross(u).normalized() * t / 2
    v = [bm.verts.new(p + su * u + sw * w) for p in (p0, p1) for su, sw in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    bm.faces.new((v[3], v[2], v[1], v[0])); bm.faces.new((v[4], v[5], v[6], v[7]))
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((v[i], v[j], v[4 + j], v[4 + i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return obj_from_bm(name, bm)


def cyl(name, c, r, h, seg=8, axis='Z'):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=h)
    for v in bm.verts:
        x, y, z = v.co
        if axis == 'X': x, y, z = z, y, x
        if axis == 'Y': x, y, z = x, z, y
        v.co = Vector((c[0] + x, c[1] + y, c[2] + z))
    return obj_from_bm(name, bm)


def apply_mods(ob):
    for o in bpy.context.view_layer.objects: o.select_set(False)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    for m in list(ob.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)


def union(name, parts):
    """Exact-boolean union of closed shells into one clean manifold object."""
    base = parts[0]
    base.name = name; base.data.name = name
    tmp = bpy.data.collections.new(name + "_ops")
    for p in parts[1:]:
        for c in p.users_collection: c.objects.unlink(p)
        tmp.objects.link(p)
    m = base.modifiers.new("U", 'BOOLEAN')
    m.operation = 'UNION'; m.solver = 'EXACT'; m.operand_type = 'COLLECTION'; m.collection = tmp
    m.use_self = False
    apply_mods(base)
    for p in list(tmp.objects): bpy.data.objects.remove(p, do_unlink=True)
    bpy.data.collections.remove(tmp)
    bm = bmesh.new(); bm.from_mesh(base.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(0.5), verts=bm.verts, edges=bm.edges)
    bm.to_mesh(base.data); bm.free()
    return base


def finish(ob, width, segments=3, angle=30):
    """Chamfer hard edges (hardened normals), weighted normals, triangulate, apply."""
    for p in ob.data.polygons: p.use_smooth = True
    b = ob.modifiers.new("Bevel", 'BEVEL')
    b.limit_method = 'ANGLE'; b.angle_limit = math.radians(angle)
    b.width = width; b.segments = segments; b.profile = 0.5
    b.harden_normals = True; b.miter_outer = 'MITER_ARC'; b.use_clamp_overlap = True
    w = ob.modifiers.new("WN", 'WEIGHTED_NORMAL'); w.keep_sharp = True; w.weight = 100
    t = ob.modifiers.new("Tri", 'TRIANGULATE'); t.quad_method = 'BEAUTY'; t.keep_custom_normals = True
    apply_mods(ob)
    return ob


def join(name, objs):
    for o in bpy.context.view_layer.objects: o.select_set(False)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name; ob.data.name = name
    return ob


def unwrap(ob, margin=0.004):
    for o in bpy.context.view_layer.objects: o.select_set(False)
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    if not ob.data.uv_layers: ob.data.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(40), island_margin=margin, area_weight=0.0,
                             correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.pack_islands(rotate=True, margin=margin)
    bpy.ops.object.mode_set(mode='OBJECT')


def set_mat(ob, mat):
    ob.data.materials.clear(); ob.data.materials.append(mat)


def to_collection(ob):
    for c in ob.users_collection: c.objects.unlink(ob)
    coll().objects.link(ob)


# ------------------------------------------------------------------------------------------------ pieces
def build_vessel_body(m_concrete, m_iron):
    s = []
    s.append(box("slab", (0, 0, 0.15), (3.2, 3.2, 0.30)))
    s.append(box("reveal", (0, 0, 0.315), (2.62, 2.62, 0.03)))           # shadow gap under the step
    s.append(box("step", (0, 0, 0.465), (2.7, 2.7, 0.27)))
    s.append(frustum("stem", 0.60, 1.62, 1.50, 1.16))
    for x in (-1, 1):
        for y in (-1, 1):
            s.append(box("pil", (x * 0.60, y * 0.60, 1.05), (0.26, 0.26, 0.90)))
            s.append(frustum("pilcap", 1.50, 1.58, 0.30, 0.20, x * 0.60, y * 0.60))
    s.append(box("collar", (0, 0, 1.70), (1.60, 1.60, 0.20)))
    s.append(box("drip", (0, 0, 1.83), (2.68, 2.68, 0.06)))              # drip moulding under the basin
    s.append(box("floor", (0, 0, 1.90), (2.60, 2.60, 0.14)))
    t = 0.22
    for y in (-1, 1):
        s.append(box("wallNS", (0, y * (1.30 - t / 2), 2.04), (2.60, t, 0.22)))
    for x in (-1, 1):
        s.append(box("wallEW", (x * (1.30 - t / 2), 0, 2.04), (t, 2.60 - 2 * t + 0.02, 0.22)))
    concrete = union("VR_Vessel_Concrete", s)
    finish(concrete, 0.022, 3, 30)
    set_mat(concrete, m_concrete)

    i = []
    i.append(box("band", (0, 0, 1.70), (1.66, 1.66, 0.07)))              # iron band around the collar
    for x in (-1, 1):
        for y in (-1, 1):
            i.append(bar("claw", (x * 1.19, y * 1.19, 2.12), (x * 0.36, y * 0.36, 2.95), 0.085))
            i.append(box("foot", (x * 1.19, y * 1.19, 2.185), (0.24, 0.24, 0.05)))
            for rx in (-1, 1):
                for ry in (-1, 1):
                    i.append(cyl("rivet", (x * 1.19 + rx * 0.08, y * 1.19 + ry * 0.08, 2.215), 0.018, 0.03, 8))
    for k, (a, b) in enumerate((((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1)))):
        i.append(bar("ring", (a[0] * 0.40, a[1] * 0.40, 2.95), (b[0] * 0.40, b[1] * 0.40, 2.95), 0.06))
    for x in (-1, 1):
        for y in (-1, 1):
            i.append(box("knuckle", (x * 0.38, y * 0.38, 2.95), (0.12, 0.12, 0.12)))
    iron = union("VR_Vessel_Iron", i)
    finish(iron, 0.008, 2, 30)
    set_mat(iron, m_iron)
    body = join("VR_Vessel_Body", [concrete, iron])
    unwrap(body, 0.003)
    to_collection(body)
    return body


def build_vessel_core(m_core):
    bm = bmesh.new()
    r, z1, z2, z3 = 0.225, 0.34, 1.12, 1.50
    def ring(z, rr, rot=0.0):
        return [bm.verts.new((rr * math.cos(rot + k * math.pi / 3), rr * math.sin(rot + k * math.pi / 3), z)) for k in range(6)]
    lo, mid, hi = ring(z1, r), ring(0.75, r * 0.96, 0.05), ring(z2, r)
    bot, top = bm.verts.new((0.01, 0, 0.0)), bm.verts.new((-0.01, 0.005, z3))
    for k in range(6):
        j = (k + 1) % 6
        bm.faces.new((lo[j], lo[k], bot))
        bm.faces.new((lo[k], lo[j], mid[j], mid[k]))
        bm.faces.new((mid[k], mid[j], hi[j], hi[k]))
        bm.faces.new((hi[k], hi[j], top))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = obj_from_bm("VR_Vessel_Core", bm)
    b = ob.modifiers.new("Bevel", 'BEVEL'); b.width = 0.006; b.segments = 1; b.limit_method = 'ANGLE'
    t = ob.modifiers.new("Tri", 'TRIANGULATE')
    apply_mods(ob)
    for p in ob.data.polygons: p.use_smooth = False                     # faceted crystal
    set_mat(ob, m_core)
    unwrap(ob, 0.01)
    to_collection(ob)
    return ob


def build_echo_tablet(m_frame, m_panel):
    s = []
    f = 0.06
    for x in (-1, 1):
        s.append(box("side", (x * (0.25 - f / 2), 0, 0), (f, 0.14, 0.90)))
    for z in (-1, 1):
        s.append(box("rail", (0, 0, z * (0.45 - f / 2)), (0.50 - 2 * f + 0.004, 0.14, f)))
    s.append(box("cap", (0, 0, 0.49), (0.62, 0.22, 0.08)))
    s.append(box("capstep", (0, 0, 0.465), (0.54, 0.18, 0.03)))
    s.append(frustum("foot", -0.58, -0.448, 0.04, 0.14))
    frame = union("VR_Echo_Frame", s)
    finish(frame, 0.006, 3, 30)
    set_mat(frame, m_frame)
    panel = box("VR_Echo_Panel", (0, 0, 0), (0.384, 0.10, 0.784))
    finish(panel, 0.003, 2, 30)
    set_mat(panel, m_panel)
    tab = join("VR_Echo_Tablet", [frame, panel])
    unwrap(tab, 0.006)
    to_collection(tab)
    return tab
