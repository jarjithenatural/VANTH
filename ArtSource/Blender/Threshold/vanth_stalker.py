"""
VANTH - the Threshold's stalker, sculpted as one continuous body.

Run inside Blender (live through the MCP add-on, or headless):
    blender -b --factory-startup --python ArtSource/Blender/Threshold/vanth_stalker.py

Pass 1 (this file): the body. A skeleton of points with radii (Blender's Skin modifier) gives one continuous
skin over hips, a pinched waist, a narrow ribcage, long arms with knotted elbows, long hands with jointed
fingers, long legs and feet, a thin neck and a long smooth faceless head. Ribs, collarbones, vertebrae and
shoulder blades are laid just under the surface, then everything is fused with a voxel remesh and smoothed, so
the bones show through tight skin. A game copy is decimated from the sculpt.

Blender is Z-up, the creature faces -Y. Proportions follow the Unity StalkerBody (hips 1.82 m, upper arm 0.96,
forearm 0.97, thigh 0.92, shin 0.86), so the rig in pass 2 can drive the same animation code.
"""
import math
import bmesh
import bpy
from mathutils import Vector

COLL = "VANTH_Stalker"


def reset():
    if COLL in bpy.data.collections:
        c = bpy.data.collections[COLL]
        for o in list(c.objects):
            bpy.data.objects.remove(o, do_unlink=True)
    else:
        c = bpy.data.collections.new(COLL)
        bpy.context.scene.collection.children.link(c)
    for n in ("Cube",):
        if n in bpy.data.objects and bpy.data.objects[n].type == "MESH" and len(bpy.data.objects[n].data.vertices) == 8:
            bpy.data.objects.remove(bpy.data.objects[n], do_unlink=True)
    return c


class Skel:
    """Points (with elliptical radii) joined by edges; becomes a Skin-modifier mesh."""

    def __init__(self):
        self.p, self.r, self.e = [], [], []

    def add(self, co, rx, ry=None, link=None):
        self.p.append(Vector(co))
        self.r.append((rx, ry if ry is not None else rx))
        i = len(self.p) - 1
        if link is not None:
            self.e.append((link, i))
        return i

    def chain(self, start, pts):
        """pts: [(co, rx[, ry]), ...] linked one after another from `start`."""
        last = start
        for t in pts:
            last = self.add(t[0], t[1], t[2] if len(t) > 2 else None, last)
        return last

    def build(self, name, coll, root=0):
        me = bpy.data.meshes.new(name)
        me.from_pydata([tuple(v) for v in self.p], self.e, [])
        ob = bpy.data.objects.new(name, me)
        coll.objects.link(ob)
        sk = ob.modifiers.new("Skin", "SKIN")
        sk.use_smooth_shade = True
        sk.branch_smoothing = 0.6
        layer = me.skin_vertices[0].data
        for i, (rx, ry) in enumerate(self.r):
            layer[i].radius = (rx, ry)
            layer[i].use_root = (i == root)
        sub = ob.modifiers.new("Sub", "SUBSURF")
        sub.levels = 2
        sub.render_levels = 2
        return ob


def lerp(a, b, t):
    return a + (b - a) * t


def body(coll):
    s = Skel()
    # --- torso: pelvis, a waist pinched to almost nothing, a narrow deep ribcage hunched forward
    pelvis = s.add((0, 0.00, 1.82), 0.13, 0.085)
    waist = s.chain(pelvis, [((0, 0.02, 1.95), 0.075, 0.06), ((0, 0.035, 2.08), 0.06, 0.052)])
    chest_mid = s.chain(waist, [((0, 0.03, 2.24), 0.13, 0.095), ((0, 0.01, 2.42), 0.175, 0.12),
                                ((0, -0.03, 2.58), 0.185, 0.125)])
    chest = s.chain(chest_mid, [((0, -0.08, 2.70), 0.14, 0.1)])
    neck = s.chain(chest, [((0, -0.12, 2.79), 0.062, 0.056), ((0, -0.17, 2.90), 0.046, 0.043),
                           ((0, -0.21, 3.00), 0.04, 0.038)])
    # the head: a long smooth skull pushed forward on the neck, swelling at the crown and narrowing to a
    # blunt end where a face would be. Nothing on it.
    # long and narrow, rising forward from the neck at about 40 degrees, no bulb
    s.chain(neck, [((0, -0.225, 3.06), 0.05, 0.055), ((0, -0.245, 3.12), 0.072, 0.08),
                   ((0, -0.27, 3.18), 0.086, 0.094), ((0, -0.30, 3.235), 0.09, 0.098),
                   ((0, -0.335, 3.28), 0.086, 0.093), ((0, -0.375, 3.315), 0.076, 0.082),
                   ((0, -0.415, 3.34), 0.06, 0.066), ((0, -0.455, 3.355), 0.042, 0.046),
                   ((0, -0.49, 3.36), 0.022, 0.025)])

    for side in (-1, 1):
        x = side
        # --- arm: a bony shoulder that drops into the arm (no coat-hanger corner), long upper arm,
        # a knotted elbow, a forearm swelling below the elbow and wasting to a thin wrist
        sh = s.add((x * 0.09, -0.085, 2.715), 0.055, 0.05, chest)   # the shoulder line slopes down from the neck
        tip = s.chain(sh, [((x * 0.19, -0.065, 2.655), 0.06, 0.056), ((x * 0.245, -0.055, 2.585), 0.064, 0.058), ((x * 0.262, -0.05, 2.50), 0.054, 0.05)])
        elbow = s.chain(tip, [((x * 0.27, -0.045, 2.45), 0.046, 0.044), ((x * 0.285, -0.025, 2.15), 0.034, 0.032),
                              ((x * 0.30, -0.005, 1.86), 0.03, 0.03), ((x * 0.305, 0.0, 1.79), 0.05, 0.046)])
        wrist = s.chain(elbow, [((x * 0.31, -0.008, 1.66), 0.045, 0.04), ((x * 0.318, -0.02, 1.45), 0.034, 0.03),
                                ((x * 0.326, -0.032, 1.18), 0.025, 0.022), ((x * 0.335, -0.045, 0.88), 0.018, 0.016),
                                ((x * 0.336, -0.046, 0.85), 0.024, 0.02)])
        # palm: flat, the fingers spread front to back (palms face the body)
        palm = s.chain(wrist, [((x * 0.337, -0.05, 0.80), 0.018, 0.03), ((x * 0.338, -0.055, 0.73), 0.016, 0.042)])
        for k in range(4):
            fy = -0.055 + (k - 1.5) * 0.022
            fx = x * (0.338 + abs(k - 1.5) * 0.002)
            pts, z = [], 0.725
            for seg, (L, r) in enumerate(((0.12, 0.011), (0.10, 0.0095), (0.08, 0.008))):
                spread = (k - 1.5) * 0.006 * (seg + 1)
                z -= L * 0.5
                pts.append(((fx, fy + spread, z), r * 0.8))
                z -= L * 0.5
                pts.append(((fx + x * 0.004 * seg, fy + spread * 1.3, z), r * 1.2 if seg < 2 else r * 0.45))
            s.chain(palm, pts)
        s.chain(wrist, [((x * 0.33, -0.09, 0.82), 0.012), ((x * 0.33, -0.115, 0.75), 0.011), ((x * 0.33, -0.13, 0.68), 0.007)])

        # --- leg: hip, long thin thigh, knotted knee, shin, a long narrow foot on its toes
        hip = s.add((x * 0.13, 0.0, 1.78), 0.08, 0.075, pelvis)
        # thigh wasting toward a big knotted knee; a calf high on the shin; a thin ankle
        knee = s.chain(hip, [((x * 0.135, -0.005, 1.58), 0.07, 0.066), ((x * 0.14, -0.012, 1.30), 0.048, 0.046),
                             ((x * 0.141, -0.02, 1.05), 0.038, 0.037), ((x * 0.142, -0.035, 0.93), 0.062, 0.058)])
        ankle = s.chain(knee, [((x * 0.143, -0.02, 0.84), 0.04, 0.038), ((x * 0.144, 0.0, 0.70), 0.05, 0.05),
                               ((x * 0.145, 0.012, 0.45), 0.03, 0.028), ((x * 0.147, 0.03, 0.12), 0.02, 0.02),
                               ((x * 0.147, 0.03, 0.09), 0.027, 0.025)])
        s.chain(ankle, [((x * 0.147, 0.07, 0.045), 0.028, 0.024)])
        s.chain(ankle, [((x * 0.149, -0.06, 0.05), 0.032, 0.02), ((x * 0.151, -0.17, 0.024), 0.03, 0.015),
                        ((x * 0.152, -0.27, 0.013), 0.016, 0.01)])
    return s.build("Stalker_Skin", coll, root=pelvis)


def tube(coll, name, pts, r0, r1=None):
    """A thin chain under the skin (a rib, a collarbone): skin modifier, tapering r0 -> r1."""
    s = Skel()
    last = None
    n = len(pts)
    for i, p in enumerate(pts):
        r = lerp(r0, r1 if r1 is not None else r0, i / max(1, n - 1))
        last = s.add(p, r, None, last)
    return s.build(name, coll)


def surface(tree, origin, direction, inset):
    """Where a ray from inside the body leaves its skin, pulled back by `inset`."""
    d = Vector(direction).normalized()
    hit = tree.ray_cast(Vector(origin), d, 1.0)
    if hit[0] is None:
        return None
    return hit[0] - d * inset


def bones(coll, skin):
    """Ribs, collarbones, shoulder blades and the spine, placed by casting rays to the real skin so each
    sits just under it and the voxel fuse leaves it standing out."""
    from mathutils.bvhtree import BVHTree
    dg = bpy.context.evaluated_depsgraph_get()
    tree = BVHTree.FromObject(skin, dg)
    parts = []

    def spine_y(z):   # the torso chain's centre line
        zs = [(1.95, 0.02), (2.08, 0.035), (2.24, 0.03), (2.42, 0.01), (2.58, -0.03), (2.70, -0.08)]
        for (za, ya), (zb, yb) in zip(zs, zs[1:]):
            if za <= z <= zb:
                return lerp(ya, yb, (z - za) / (zb - za))
        return zs[0][1] if z < zs[0][0] else zs[-1][1]

    # six ribs each side, sloping steeply down toward the front and thinning to nothing before the breastbone;
    # the gaps widen toward the bottom of the cage
    for k in range(6):
        z0 = 2.60 - k * 0.062 - k * k * 0.004
        for side in (-1, 1):
            pts = []
            for j in range(12):
                t = j / 11
                a = math.radians(lerp(82, -38, t))      # from the back round the side to the front
                z = z0 - t ** 1.15 * (0.15 + 0.01 * k)
                p = surface(tree, (0, spine_y(z), z), (side * math.cos(a), math.sin(a), 0), -0.001)
                if p is not None:
                    pts.append(tuple(p))
            if len(pts) > 3:
                parts.append(tube(coll, f"Rib{k}{'L' if side < 0 else 'R'}", pts, 0.0135, 0.0025))
    for side in (-1, 1):
        cl = [surface(tree, (side * 0.02 * i, spine_y(2.68) + 0.02, 2.68 + 0.01 * i), (side * 0.25, -1, 0.1), 0.005) for i in range(1, 6)]
        cl = [tuple(p) for p in cl if p is not None]
        if len(cl) > 2:
            parts.append(tube(coll, "Clavicle", cl, 0.012, 0.014))
        sc = [surface(tree, (side * (0.05 + 0.02 * i), spine_y(2.6), 2.64 - 0.035 * i), (0.15 * side, 1, 0), 0.006) for i in range(5)]
        sc = [tuple(p) for p in sc if p is not None]
        if len(sc) > 2:
            parts.append(tube(coll, "Scapula", sc, 0.015, 0.009))
    s = Skel()
    last = None
    for k in range(26):
        z = lerp(2.74, 1.86, k / 25)
        p = surface(tree, (0, spine_y(z), z), (0, 1, 0.12), 0.004)
        if p is None:
            continue
        last = s.add(tuple(p), 0.014 if k % 2 == 0 else 0.008, None, last)
    parts.append(s.build("Spine", coll))
    return parts


def fuse(coll, objs, voxel=0.0045):
    """Apply each part's modifiers, join, voxel-remesh into one skin, smooth it."""
    dg = bpy.context.evaluated_depsgraph_get()
    bm = bmesh.new()
    for o in objs:
        ev = o.evaluated_get(dg)
        m = ev.to_mesh()
        m.transform(o.matrix_world)
        bm.from_mesh(m)
        ev.to_mesh_clear()
    me = bpy.data.meshes.new("Stalker_Sculpt")
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new("Stalker_Sculpt", me)
    coll.objects.link(ob)
    for o in objs:
        o.hide_viewport = True
        o.hide_render = True
    rm = ob.modifiers.new("Remesh", "REMESH")
    rm.mode = "VOXEL"
    rm.voxel_size = voxel
    rm.adaptivity = 0.0
    sm = ob.modifiers.new("Smooth", "CORRECTIVE_SMOOTH")
    sm.factor = 0.5
    sm.iterations = 6
    sm.smooth_type = "LENGTH_WEIGHTED"
    sm.use_only_smooth = True
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.modifier_apply(modifier="Remesh")
        bpy.ops.object.modifier_apply(modifier="Smooth")
    for p in ob.data.polygons:
        p.use_smooth = True
    return ob


def sculpt_pass(ob):
    """Local pushes and pulls on the fused skin (a sculptor's inflate/deflate brush, by numbers): each op moves
    the vertices within `radius` of `centre` along their normals by `amount` (negative = in), with a smooth
    falloff. Gives the head a skull under the skin with no face on it, and hollows where a body would have them."""
    from mathutils.kdtree import KDTree
    me = ob.data
    me.calc_normals_split() if hasattr(me, "calc_normals_split") else None
    n = len(me.vertices)
    kd = KDTree(n)
    for i, v in enumerate(me.vertices):
        kd.insert(v.co, i)
    kd.balance()
    base = [v.co.copy() for v in me.vertices]
    nrm = [v.normal.copy() for v in me.vertices]
    move = [Vector() for _ in range(n)]

    head0, head1 = Vector((0, -0.225, 3.06)), Vector((0, -0.49, 3.36))
    ax = (head1 - head0).normalized()
    down = Vector((0, -ax.z, ax.y)) * -1          # perpendicular to the head's axis, toward its underside/front
    if down.z > 0:
        down = -down
    up = -down

    def on_head(t, around, r):
        """A point on the head's surface: t along the axis, `around` in degrees from the underside toward x+."""
        c = head0.lerp(head1, t)
        a = math.radians(around)
        side = Vector((1, 0, 0))
        return c + (down * math.cos(a) + side * math.sin(a)) * r

    ops = []
    # the skull: covered-over sockets where eyes would be, cheekbones under them, a jaw line, hollow temples,
    # and a low crest along the top
    for sx in (-1, 1):
        ops += [(on_head(0.62, sx * 38, 0.08), 0.055, -0.02),          # sockets, skinned over
                (on_head(0.46, sx * 62, 0.088), 0.04, 0.008),         # cheekbones
                (on_head(0.36, sx * 100, 0.09), 0.055, -0.01),        # temples
                (on_head(0.30, sx * 30, 0.08), 0.03, 0.005)]          # the angle of a jaw
    for t in (0.2, 0.32, 0.44, 0.56, 0.68):
        ops.append((on_head(t, 180, 0.09), 0.025, 0.004))            # crest
    ops.append((on_head(0.86, 0, 0.05), 0.03, -0.006))               # a shallow pit at the blunt end
    # the body: hollows above the collarbones and under the ribs, sunken belly, knee caps, elbow points
    for sx in (-1, 1):
        ops += [(Vector((sx * 0.08, -0.12, 2.74)), 0.04, -0.012),
                (Vector((sx * 0.09, -0.04, 2.16)), 0.05, -0.01),
                (Vector((sx * 0.142, -0.09, 0.95)), 0.05, 0.006),
                (Vector((sx * 0.305, 0.045, 1.80)), 0.025, 0.008)]
    ops.append((Vector((0, -0.07, 2.02)), 0.05, -0.012))

    for c, r, amt in ops:
        n0 = nrm[kd.find(c)[1]]
        for co, i, d in kd.find_range(c, r * 1.6):
            # weight by how closely this vertex faces the same way as the surface under the brush, so the
            # brush fades out smoothly round a thin part instead of reaching through to its far side
            facing = max(0.0, min(1.0, (nrm[i].dot(n0) - 0.25) / 0.5))
            if facing <= 0.0:
                continue
            f = facing * max(0.0, 1.0 - (d / (r * 1.6)) ** 2) ** 2
            move[i] += nrm[i] * amt * f
    for i, v in enumerate(me.vertices):
        v.co = base[i] + move[i]
    me.update()
    # blend the brush work into the skin
    sm = ob.modifiers.new("SculptSmooth", "CORRECTIVE_SMOOTH")
    sm.factor = 0.5
    sm.iterations = 4
    sm.smooth_type = "LENGTH_WEIGHTED"
    sm.use_only_smooth = True
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.modifier_apply(modifier="SculptSmooth")
    return len(ops)


def skin_material():
    m = bpy.data.materials.get("Stalker_Skin") or bpy.data.materials.new("Stalker_Skin")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (0.028, 0.026, 0.027, 1)
    bsdf.inputs["Roughness"].default_value = 0.55
    bsdf.inputs["Specular IOR Level"].default_value = 0.6
    if "Coat Weight" in bsdf.inputs:
        bsdf.inputs["Coat Weight"].default_value = 0.12
        bsdf.inputs["Coat Roughness"].default_value = 0.35
    return m


def game_copy(coll, sculpt, tris=26000):
    me = sculpt.data.copy()
    me.name = "Stalker_Game"
    ob = bpy.data.objects.new("Stalker_Game", me)
    coll.objects.link(ob)
    n = sum(len(p.vertices) - 2 for p in me.polygons)
    dec = ob.modifiers.new("Decimate", "DECIMATE")
    dec.ratio = min(1.0, tris / max(1, n))
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.modifier_apply(modifier="Decimate")
    ob.location.x = 0.9
    return ob


def stage(coll):
    """A floor, a cold key light from above and behind, a fill, a camera framing the whole figure."""
    sc = bpy.context.scene
    if "StalkerFloor" not in bpy.data.objects:
        bpy.ops.mesh.primitive_plane_add(size=12, location=(0, 0, 0))
        fl = bpy.context.active_object
        fl.name = "StalkerFloor"
        mat = bpy.data.materials.new("StalkerFloor")
        mat.use_nodes = True
        b = mat.node_tree.nodes.get("Principled BSDF")
        b.inputs["Base Color"].default_value = (0.32, 0.34, 0.34, 1)
        b.inputs["Roughness"].default_value = 0.18
        fl.data.materials.append(mat)
        for c in list(fl.users_collection):
            c.objects.unlink(fl)
        coll.objects.link(fl)
    for name, kind, loc, energy, col in (("StalkerKey", "AREA", (0.9, 1.6, 4.6), 900, (0.82, 0.92, 0.95)),
                                         ("StalkerRim", "AREA", (-1.4, 1.8, 2.6), 500, (0.7, 0.85, 0.9)),
                                         ("StalkerFill", "AREA", (0.5, -3.0, 1.8), 120, (0.9, 0.9, 0.88))):
        if name in bpy.data.objects:
            continue
        ld = bpy.data.lights.new(name, kind)
        ld.energy = energy
        ld.color = col
        ld.size = 1.6
        lo = bpy.data.objects.new(name, ld)
        lo.location = loc
        d = Vector((0, 0, 2.0)) - Vector(loc)
        lo.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
        coll.objects.link(lo)
    cam = bpy.data.objects.get("Camera")
    if cam:
        cam.location = (1.9, -5.6, 2.1)
        d = Vector((0.35, 0, 1.85)) - cam.location
        cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
        cam.data.lens = 50
        sc.camera = cam
    for o in ("Light",):
        if o in bpy.data.objects:
            bpy.data.objects[o].hide_render = True
            bpy.data.objects[o].hide_viewport = True
    sc.render.resolution_x, sc.render.resolution_y = 1080, 1350
    sc.world.color = (0.02, 0.024, 0.024) if sc.world else None


def main():
    coll = reset()
    skin = body(coll)
    parts = [skin] + bones(coll, skin)
    sculpt = fuse(coll, parts)
    sculpt_pass(sculpt)
    mat = skin_material()
    sculpt.data.materials.append(mat)
    game = game_copy(coll, sculpt)
    stage(coll)
    tri = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons)
    return {"sculpt_tris": tri(sculpt), "game_tris": tri(game), "height": max(v.co.z for v in sculpt.data.vertices)}


if __name__ == "__main__":
    print(main())
