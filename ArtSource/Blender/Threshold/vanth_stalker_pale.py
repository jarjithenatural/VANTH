"""
VANTH - the stalker, pale (2026-12-20). Derived from vanth_stalker_scream.py, which stays untouched, as do its FBX
and textures. What changes from the Scream pass:
  - the head and face are almost white (a cold, bloodless, waxy white), the body a pale blue-grey that sinks into the
    fog, so in the blue-grey dark the head is what you see first;
  - the jaw is longer and hangs skewed to one side, as if unhinged; the mouth is a much larger, gaping, lopsided
    opening that runs down into the jaw (still no teeth, no gore: a darkness with no end);
  - the sockets are larger and deeper, unequal;
  - knuckled vertebrae down the back of the neck, a bony spur on one shoulder (asymmetry);
  - a JawDrop shape key: the jaw drops and slews (StalkerBody drives it when it screams, sprints or finds you).
Writes Assets/Art/Models/Threshold/VT_Stalker_Pale.fbx and Assets/Threshold/Textures/StalkerPale/*.

    blender -b --factory-startup --python ArtSource/Blender/Threshold/vanth_stalker_pale.py [-- --preview]

The notes of the Scream pass follow.

VANTH - the stalker's Scream redesign (pass 1 + 2 in one run; the original scripts stay untouched).

    blender -b --factory-startup --python ArtSource/Blender/Threshold/vanth_stalker_scream.py

The same creature: 3.5 m, rail-thin, arms past the knees, the same joints and joint names, so the Unity
StalkerBody animation and the builder's re-binding work unchanged. What changes is the head and a few
proportions, after Munch's The Scream (its principles, not its figure):
  - a long, narrow, almost skeletal head, upright on a longer neck: a swollen cranium over hollow temples and
    sunken cheeks, narrowing to a long jaw;
  - deep, vertically oval eye sockets (the left a little larger and lower), each with a small milky eye far back
    in it, hard to read as human or animal;
  - a mouth that is a long vertical slot, not a jaw full of teeth, cut deep back and down into the neck, so its
    darkness has no visible end;
  - narrower shoulders, longer fingers, a little asymmetry.
Facial animation is in shape keys (MouthOpen, MouthWarp, Sockets, Tension); StalkerBody plays them rarely.
Skin: 4096 colour and normal maps baked from the sculpt (with fine wrinkles), AO baked, roughness painted by
region (wet mouth and eyes, drier skin); mask packed for URP Lit (R metal, G AO, B 0, A smoothness).
Writes Assets/Art/Models/Threshold/VT_Stalker_Scream.fbx and Assets/Threshold/Textures/Stalker/*.
"""
import math
import os
import sys
sys.dont_write_bytecode = True   # no __pycache__ beside the sources

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "Outdoor"))
import vanth_stalker as base          # noqa: E402
import vanth_stalker_rig as rig       # noqa: E402
import vanth_outdoor_textures as tex  # noqa: E402  (load, save, blur)

PROJECT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
FBX = os.path.join(PROJECT, "Assets", "Art", "Models", "Threshold", "VT_Stalker_Pale.fbx")
TEX = os.path.join(PROJECT, "Assets", "Threshold", "Textures", "StalkerPale")
RES = 4096

# the face, in Blender space (Z up, the creature faces -Y)
MOUTH = [  # cutters: (centre, half axes x/y/z, rotation about Y in degrees)
    ((0.008, -0.335, 3.172), (0.029, 0.078, 0.076), -12.0),  # the opening: a tall lopsided maw, leaning
    ((0.014, -0.338, 3.098), (0.021, 0.05, 0.05), -18.0),    # running on down into the skewed jaw
    ((0.003, -0.29, 3.15), (0.02, 0.05, 0.085), -6.0),       # its throat, back and down into the jaw
    ((0.004, -0.285, 3.1), (0.015, 0.03, 0.06), -4.0),       # and further, out of sight (inside the jaw)
]
# (the left one sits no further out than this: beyond it the wall to the temple gets paper-thin and shows through)
SOCKETS = [((0.037, -0.338, 3.31), (0.0225, 0.066, 0.06), 18.0),     # creature's left (Blender +X): larger, lower, sagging
           ((-0.036, -0.34, 3.338), (0.017, 0.058, 0.04), -22.0)]       # the right: smaller, higher, slanted hard
EYES = [((0.038, -0.29, 3.304), 0.0062), ((-0.036, -0.292, 3.336), 0.0045)]


def body(coll):
    """vanth_stalker.body with the new neck and head, narrower shoulders and longer fingers."""
    s = base.Skel()
    pelvis = s.add((0, 0.00, 1.82), 0.13, 0.085)
    waist = s.chain(pelvis, [((0, 0.02, 1.95), 0.075, 0.06), ((0, 0.035, 2.08), 0.06, 0.052)])
    chest_mid = s.chain(waist, [((0, 0.03, 2.24), 0.13, 0.095), ((0, 0.01, 2.42), 0.17, 0.12),
                                ((0, -0.03, 2.58), 0.175, 0.125)])
    chest = s.chain(chest_mid, [((0, -0.08, 2.70), 0.13, 0.1)])
    # a longer, thinner neck, leaning forward
    neck = s.chain(chest, [((0, -0.12, 2.80), 0.058, 0.054), ((0, -0.17, 2.93), 0.042, 0.04),
                           ((0, -0.205, 3.05), 0.036, 0.035), ((0, -0.225, 3.12), 0.038, 0.037)])
    # the head: upright, a swollen cranium over the neck, the face in front of it
    base_of_skull = s.chain(neck, [((0, -0.245, 3.17), 0.06, 0.07)])
    s.chain(base_of_skull, [((0, -0.262, 3.24), 0.074, 0.088), ((0, -0.272, 3.31), 0.088, 0.095),
                            ((0, -0.272, 3.38), 0.094, 0.097), ((0, -0.266, 3.44), 0.086, 0.09),
                            ((0, -0.258, 3.49), 0.062, 0.066), ((0, -0.252, 3.515), 0.03, 0.034)])
    # the jaw: much longer, hanging skewed to the creature's left as if unhinged, a knot of a chin far down
    s.chain(base_of_skull, [((0.003, -0.287, 3.15), 0.058, 0.068), ((0.008, -0.302, 3.075), 0.047, 0.058),
                            ((0.013, -0.312, 3.005), 0.034, 0.042), ((0.016, -0.316, 2.965), 0.02, 0.024)])

    for side in (-1, 1):
        x = side
        k_len = 1.0 + (0.02 if side > 0 else 0.0)                 # the left arm a touch longer
        sh = s.add((x * 0.085, -0.085, 2.715), 0.052, 0.048, chest)
        tip = s.chain(sh, [((x * 0.18, -0.065, 2.655), 0.056, 0.052), ((x * 0.232, -0.055, 2.585), 0.06, 0.055), ((x * 0.25, -0.05, 2.50), 0.05, 0.047)])
        if side > 0:   # a spur of bone pushing up out of the left shoulder (only the one)
            s.chain(sh, [((x * 0.16, -0.065, 2.73), 0.024, 0.022), ((x * 0.172, -0.058, 2.762), 0.011, 0.01), ((x * 0.176, -0.055, 2.776), 0.004, 0.004)])
        elbow = s.chain(tip, [((x * 0.262, -0.045, 2.45), 0.044, 0.042), ((x * 0.28, -0.025, 2.15), 0.031, 0.03),
                              ((x * 0.30, -0.005, 1.86), 0.028, 0.028), ((x * 0.305, 0.0, 1.79), 0.052, 0.047)])
        wrist = s.chain(elbow, [((x * 0.31, -0.008, 1.66), 0.043, 0.038), ((x * 0.318, -0.02, 1.45), 0.032, 0.028),
                                ((x * 0.326, -0.032, 1.18), 0.023, 0.02), ((x * 0.335, -0.045, 0.88), 0.017, 0.015),
                                ((x * 0.336, -0.046, 0.85), 0.023, 0.02)])
        palm = s.chain(wrist, [((x * 0.337, -0.05, 0.80), 0.017, 0.03), ((x * 0.338, -0.055, 0.73), 0.015, 0.042)])
        for k in range(4):
            fy = -0.055 + (k - 1.5) * 0.022
            fx = x * (0.338 + abs(k - 1.5) * 0.002)
            pts, z = [], 0.725
            # longer fingers (+25%), the knuckles knotted
            for seg, (L, r) in enumerate(((0.15, 0.0105), (0.125, 0.009), (0.10, 0.0075))):
                L *= k_len * (1.0 + 0.03 * (k % 2))
                spread = (k - 1.5) * 0.006 * (seg + 1)
                z -= L * 0.5
                pts.append(((fx, fy + spread, z), r * 0.75))
                z -= L * 0.5
                pts.append(((fx + x * 0.004 * seg, fy + spread * 1.3, z), r * 1.25 if seg < 2 else r * 0.4))
            s.chain(palm, pts)
        s.chain(wrist, [((x * 0.33, -0.09, 0.82), 0.012), ((x * 0.33, -0.12, 0.74), 0.011), ((x * 0.33, -0.14, 0.66), 0.006)])

        hip = s.add((x * 0.13, 0.0, 1.78), 0.08, 0.075, pelvis)
        knee = s.chain(hip, [((x * 0.135, -0.005, 1.58), 0.068, 0.064), ((x * 0.14, -0.012, 1.30), 0.046, 0.044),
                             ((x * 0.141, -0.02, 1.05), 0.036, 0.035), ((x * 0.142, -0.035, 0.93), 0.062, 0.058)])
        ankle = s.chain(knee, [((x * 0.143, -0.02, 0.84), 0.04, 0.038), ((x * 0.144, 0.0, 0.70), 0.048, 0.048),
                               ((x * 0.145, 0.012, 0.45), 0.029, 0.027), ((x * 0.147, 0.03, 0.12), 0.02, 0.02),
                               ((x * 0.147, 0.03, 0.09), 0.027, 0.025)])
        s.chain(ankle, [((x * 0.147, 0.07, 0.045), 0.028, 0.024)])
        s.chain(ankle, [((x * 0.149, -0.06, 0.05), 0.032, 0.02), ((x * 0.151, -0.17, 0.024), 0.03, 0.015),
                        ((x * 0.152, -0.27, 0.013), 0.016, 0.01)])
    return s.build("Stalker_Skin", coll, root=pelvis)


def ellipsoid(name, coll, c, r, rot_y, segs=48):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=segs // 2, radius=1.0)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(c) @ Matrix.Rotation(math.radians(rot_y), 4, "Y") @ Matrix.Diagonal((*r, 1)), verts=bm.verts)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    return ob


def inside(p, c, r, rot_y, grow=1.0):
    q = Matrix.Rotation(-math.radians(rot_y), 3, "Y") @ (Vector(p) - Vector(c))
    return (q.x / (r[0] * grow)) ** 2 + (q.y / (r[1] * grow)) ** 2 + (q.z / (r[2] * grow)) ** 2


def carve(coll, ob):
    """Cut the mouth and the sockets out of the fused skin (real holes with an inside), round their rims."""
    cutters = [ellipsoid(f"Cut{i}", coll, *m) for i, m in enumerate(MOUTH + SOCKETS)]
    for cu in cutters:
        mod = ob.modifiers.new(cu.name, "BOOLEAN")
        mod.operation = "DIFFERENCE"
        mod.object = cu
        mod.solver = "MANIFOLD" if "MANIFOLD" in [e.identifier for e in mod.bl_rna.properties["solver"].enum_items] else "EXACT"
        with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
            bpy.ops.object.modifier_apply(modifier=cu.name)
        bpy.data.objects.remove(cu, do_unlink=True)
    # re-skin after the cuts (a voxel remesh at the sculpt's resolution), so the rims are clean, not stepped
    rm = ob.modifiers.new("Reskin", "REMESH")
    rm.mode = "VOXEL"
    rm.voxel_size = 0.0035
    rm.adaptivity = 0.0
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.modifier_apply(modifier="Reskin")
    for p in ob.data.polygons:
        p.use_smooth = True
    # the rims: rounded (a Laplacian smooth on the vertices near any cutter's surface, fading out), then relaxed
    vg = ob.vertex_groups.new(name="Face")
    for v in ob.data.vertices:
        q = min(inside(v.co, c, r, rot) for c, r, rot in MOUTH + SOCKETS)
        w = max(0.0, 1.0 - abs(q - 1.0) / 0.9)
        if w > 0.0:
            vg.add([v.index], w, "REPLACE")
    for name, kind in (("RimRound", "SMOOTH"), ("RimRelax", "CORRECTIVE_SMOOTH")):
        sm = ob.modifiers.new(name, kind)
        sm.vertex_group = "Face"
        if kind == "SMOOTH":
            sm.factor = 0.9
            sm.iterations = 14
        else:
            sm.factor = 0.6
            sm.iterations = 8
            sm.smooth_type = "LENGTH_WEIGHTED"
        with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
            bpy.ops.object.modifier_apply(modifier=name)
    g = ob.vertex_groups.get("Face")
    if g:
        ob.vertex_groups.remove(g)


def face_sculpt(ob):
    """Inflate/deflate by numbers (as vanth_stalker.sculpt_pass): hollow cheeks, hard cheekbones, sunken temples,
    a faint brow over the sockets, a knotted chin. Uneven on purpose."""
    from mathutils.kdtree import KDTree
    me = ob.data
    n = len(me.vertices)
    kd = KDTree(n)
    for i, v in enumerate(me.vertices):
        kd.insert(v.co, i)
    kd.balance()
    base_co = [v.co.copy() for v in me.vertices]
    nrm = [v.normal.copy() for v in me.vertices]
    move = [Vector() for _ in range(n)]
    ops = [((0.058, -0.318, 3.215), 0.045, -0.022), ((-0.056, -0.32, 3.22), 0.043, -0.017),    # cheeks, sucked in
           ((0.066, -0.33, 3.268), 0.028, 0.012), ((-0.064, -0.332, 3.282), 0.027, 0.009),     # cheekbones, hard
           ((0.086, -0.285, 3.36), 0.042, -0.012), ((-0.085, -0.287, 3.365), 0.04, -0.01),     # temples
           ((0.036, -0.362, 3.37), 0.03, 0.008), ((-0.034, -0.364, 3.385), 0.028, 0.005),      # brow, uneven
           ((0.01, -0.36, 3.43), 0.03, 0.005), ((-0.03, -0.35, 3.46), 0.026, -0.004),           # a lumpy, uneven forehead
           ((0.015, -0.335, 2.975), 0.026, 0.006),                                            # chin, far down and to one side
           ((0.0, -0.068, 2.80), 0.024, 0.008), ((0.0, -0.1, 2.865), 0.022, 0.007),              # vertebrae knuckling
           ((0.0, -0.128, 2.93), 0.02, 0.007), ((0.0, -0.15, 2.99), 0.019, 0.006),               # down the back of the neck
           ((0.0, -0.17, 3.05), 0.018, 0.005),
           ((0.0, -0.37, 3.255), 0.022, -0.004),                                              # where a nose isn't
           ((0.008, -0.33, 3.03), 0.035, -0.006)]                                             # under the mouth
    for c, r, amt in ops:
        c = Vector(c)
        n0 = nrm[kd.find(c)[1]]
        for co, i, d in kd.find_range(c, r * 1.6):
            facing = max(0.0, min(1.0, (nrm[i].dot(n0) - 0.25) / 0.5))
            if facing > 0.0:
                move[i] += nrm[i] * amt * facing * max(0.0, 1.0 - (d / (r * 1.6)) ** 2) ** 2
    for i, v in enumerate(me.vertices):
        v.co = base_co[i] + move[i]
    me.update()


def add_eyes(coll, ob):
    """A small milky eye far back in each socket: a separate little sphere joined into the skin."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    for c, r in EYES:
        bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=r,
                                  matrix=Matrix.Translation(c) @ Matrix.Diagonal((1.0, 0.85, 1.15, 1)))
    bm.to_mesh(ob.data)
    bm.free()
    for p in ob.data.polygons:
        p.use_smooth = True


def region(co, n):
    """0 skin, 1 inside the mouth or a socket (by depth), 2 an eye. `n` is the normal: the inside of a hole faces its
    middle, so the skin on the other side of a thin wall stays skin."""
    for c, r in EYES:
        if (Vector(co) - Vector(c)).length < r * 1.5:
            return 2.0
    best = 0.0
    for c, rr, rot in MOUTH + SOCKETS:
        q = inside(co, c, rr, rot, 1.06)
        if q <= 1.0 and (Vector(c) - Vector(co)).dot(n) > 0.0:
            # deeper inside = darker: how far back from the front of the face it sits
            depth = max(0.0, min(1.0, (co[1] - (c[1] - rr[1] * 0.6)) / (rr[1] * 1.2)))
            best = max(best, 0.55 + 0.45 * depth)
    return best


def shape_keys(ob):
    """JawDrop (the jaw unhinges and slews), MouthOpen (the slot stretches down, the jaw lengthens), MouthWarp (one side drags down), Sockets (they
    pull in and deepen), Tension (the cheeks suck in, the brow draws together)."""
    ob.shape_key_add(name="Basis", from_mix=False)
    keys = {k: ob.shape_key_add(name=k, from_mix=False) for k in ("MouthOpen", "MouthWarp", "Sockets", "Tension", "JawDrop")}
    for k in keys.values():
        k.value = 0.0   # new keys start at 1: the textures would be baked on the open, warped face
    mc = Vector(MOUTH[0][0])
    sock = [Vector(s[0]) for s in SOCKETS]
    for v in ob.data.vertices:
        p = v.co
        if p.z < 2.9 or p.y > -0.16:
            continue
        dm = (p - mc).length
        front = max(0.0, min(1.0, (-0.24 - p.y) / 0.06))
        # MouthOpen: the jaw drops whole (the chin as far as the slot's foot, so the slot really gets longer), the rim
        # above lifts a little, and the slot widens into an oval
        below = max(0.0, min(1.0, (mc.z + 0.03 - p.z) / 0.11))
        below = below * below * (3.0 - 2.0 * below) * front
        above = max(0.0, 1.0 - dm / 0.06) * (1.0 if p.z > mc.z else 0.0) * front
        side = max(0.0, 1.0 - dm / 0.09) * front
        keys["MouthOpen"].data[v.index].co = p + Vector((p.x * 0.55 * side, 0.0, -0.075 * below + 0.012 * above))
        # MouthWarp: the slot's creature-left side drags down, the right lifts; the jaw slews
        w = max(0.0, 1.0 - dm / 0.12) * front
        keys["MouthWarp"].data[v.index].co = p + Vector((0.006 * w, 0.0, -0.014 * w * (p.x / 0.03 if abs(p.x) < 0.03 else math.copysign(1, p.x))))
        # Sockets: pull toward each socket's centre and back into the head
        d = Vector()
        for sc in sock:
            ds = (p - sc).length
            k = max(0.0, 1.0 - ds / 0.06)
            d += (sc - p) * 0.22 * k + Vector((0, 0.01 * k, 0))
        keys["Sockets"].data[v.index].co = p + d
        # Tension: cheeks in, brow down and together
        t = Vector()
        for cx in (0.057, -0.055):
            k = max(0.0, 1.0 - (p - Vector((cx, -0.32, 3.22))).length / 0.06)
            t += Vector((-math.copysign(0.008, cx), 0.006, 0)) * k
        kb = max(0.0, 1.0 - (p - Vector((0, -0.36, 3.375))).length / 0.07) * front
        t += Vector((-p.x * 0.12 * kb, 0.0, -0.006 * kb))
        keys["Tension"].data[v.index].co = p + t
        # JawDrop: the whole jaw below the mouth swings down and slews to the creature's left, as if it came off its
        # hinge (pivot behind the mouth, near the neck); the skin over the hinge stretches
        jb = max(0.0, min(1.0, (mc.z + 0.05 - p.z) / 0.09))
        jb = jb * jb * (3.0 - 2.0 * jb) * max(0.0, min(1.0, (-0.22 - p.y) / 0.05))
        piv = Vector((0.0, -0.24, mc.z + 0.04))
        rel = p - piv
        ang = math.radians(10.0) * jb
        rot = Vector((rel.x, rel.y * math.cos(ang) - rel.z * math.sin(ang), rel.y * math.sin(ang) + rel.z * math.cos(ang)))
        keys["JawDrop"].data[v.index].co = piv + rot + Vector((0.022 * jb, -0.015 * jb, -0.045 * jb))


def unwrap(ob):
    """Smart projection, then the head's islands scaled up (the face gets most of the texture), packed."""
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.003, scale_to_bounds=False)
    bpy.ops.uv.average_islands_scale()
    bpy.ops.object.mode_set(mode="OBJECT")
    me = ob.data
    uv = me.uv_layers.active.data
    # scale every UV of head faces about its island's centre (approximation: per face centre is enough as islands
    # are scaled uniformly by pack afterwards; here scale around the face's own UV centroid's island via loops)
    bm = bmesh.new()
    bm.from_mesh(me)
    lay = bm.loops.layers.uv.active
    bm.faces.ensure_lookup_table()
    head = set(f.index for f in bm.faces if f.calc_center_median().z > 3.0 and f.calc_center_median().y < -0.15)
    # islands by flood fill over shared UV-connected edges
    seen = set()
    for f in bm.faces:
        if f.index not in head or f.index in seen:
            continue
        stack, island = [f], []
        seen.add(f.index)
        while stack:
            g = stack.pop()
            island.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h.index in seen or h.index not in head:
                        continue
                    # same island if the shared edge's UVs match on both faces
                    a = [l for l in g.loops if l.edge == e]
                    b = [l for l in h.loops if l.edge == e]
                    if a and b and (a[0][lay].uv - b[0].link_loop_next[lay].uv).length < 1e-5:
                        seen.add(h.index)
                        stack.append(h)
        cen = sum((l[lay].uv for g in island for l in g.loops), Vector((0, 0))) / sum(len(g.loops) for g in island)
        for g in island:
            for l in g.loops:
                l[lay].uv = cen + (l[lay].uv - cen) * 2.6
    bm.to_mesh(me)
    bm.free()
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, scale=True, margin=0.002)
    bpy.ops.object.mode_set(mode="OBJECT")


def high_material(ob):
    """The sculpt's shading for the normal bake: fine wrinkles and pores as bump (so they reach the game mesh)."""
    m = bpy.data.materials.new("Stalker_High")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    co = nt.nodes.new("ShaderNodeTexCoord")
    # wrinkles: stretched noise across the long axis; pores: fine voronoi
    mapw = nt.nodes.new("ShaderNodeMapping")
    mapw.inputs["Scale"].default_value = (260, 260, 60)
    nt.links.new(co.outputs["Object"], mapw.inputs["Vector"])
    wr = nt.nodes.new("ShaderNodeTexNoise")
    wr.inputs["Scale"].default_value = 1.0
    wr.inputs["Detail"].default_value = 6
    wr.inputs["Distortion"].default_value = 0.6
    nt.links.new(mapw.outputs["Vector"], wr.inputs["Vector"])
    po = nt.nodes.new("ShaderNodeTexVoronoi")
    po.inputs["Scale"].default_value = 1400
    po.feature = "F1"
    nt.links.new(co.outputs["Object"], po.inputs["Vector"])
    mix = nt.nodes.new("ShaderNodeMath")
    mix.operation = "MULTIPLY_ADD"
    mix.inputs[1].default_value = 0.35
    nt.links.new(po.outputs["Distance"], mix.inputs[0])
    nt.links.new(wr.outputs["Fac"], mix.inputs[2])
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.22
    bump.inputs["Distance"].default_value = 0.0015
    nt.links.new(mix.outputs[0], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    ob.data.materials.clear()
    ob.data.materials.append(m)


def paint_material(ob, img):
    """The game mesh's bake material: an emission shader that paints colour (or roughness) by region and noise,
    with the target image node active."""
    m = bpy.data.materials.new("Stalker_Paint")
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    em = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(em.outputs[0], out.inputs["Surface"])
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = img
    nt.nodes.active = t
    ob.data.materials.clear()
    ob.data.materials.append(m)
    return m, em


def bake(kind, img, ob, high=None, **kw):
    sc = bpy.context.scene
    bpy.ops.object.select_all(action="DESELECT")
    if high:
        high.select_set(True)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    for mt in ob.data.materials:
        for n in mt.node_tree.nodes:
            if n.type == "TEX_IMAGE":
                n.image = img
                mt.node_tree.nodes.active = n
    sc.render.bake.use_selected_to_active = high is not None
    sc.render.bake.cage_extrusion = 0.005   # less than the thinnest wall, or a hole's inside bakes the skin behind it
    sc.render.bake.max_ray_distance = 0.03
    sc.render.bake.margin = 12
    bpy.ops.object.bake(type=kind, **kw)


def pixels(img):
    a = np.empty(img.size[0] * img.size[1] * 4, dtype=np.float32)
    img.pixels.foreach_get(a)
    return a.reshape(img.size[1], img.size[0], 4)


def textures(game, high):
    """Normal (from the sculpt + wrinkles), AO, colour and roughness, all 4096; mask packed."""
    os.makedirs(TEX, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    try:
        prefs = bpy.context.preferences.addons["cycles"].preferences
        for dev in ("OPTIX", "CUDA"):
            try:
                prefs.compute_device_type = dev
                prefs.get_devices()
                if any(d.type == dev for d in prefs.devices):
                    for d in prefs.devices:
                        d.use = d.type == dev
                    sc.cycles.device = "GPU"
                    break
            except Exception:
                pass
    except Exception:
        pass
    sc.cycles.samples = 1
    high_material(high)

    def new(name, data=True):
        im = bpy.data.images.new(name, RES, RES, alpha=False, float_buffer=False, is_data=data)
        return im

    # region attribute on the game mesh (painted into colour and roughness)
    attr = game.data.color_attributes.new("Region", "FLOAT_COLOR", "POINT")
    for v in game.data.vertices:
        r = region(v.co, v.normal)
        attr.data[v.index].color = (min(r, 1.0) if r < 2 else 0.0, 1.0 if r >= 2 else 0.0, 0.0, 1.0)

    nimg = new("Stalker_Normal")
    m, em = paint_material(game, nimg)
    bake("NORMAL", nimg, game, high, normal_space="TANGENT")
    nimg.filepath_raw = os.path.join(TEX, "Thr4K_StalkerPale_Normal.png")
    nimg.file_format = "PNG"
    nimg.save()

    sc.cycles.samples = 48
    aimg = new("Stalker_AO")
    bake("AO", aimg, game, high)
    ao = pixels(aimg)[..., 0]

    # colour: a dark, cold grey-brown skin, mottled faintly, paler over the bone, near black inside the mouth and the
    # sockets (deeper = darker, a trace of dried red far in), the eyes milky
    sc.cycles.samples = 1
    nt = m.node_tree
    ca = nt.nodes.new("ShaderNodeAttribute")
    ca.attribute_name = "Region"
    co = nt.nodes.new("ShaderNodeTexCoord")
    nz = nt.nodes.new("ShaderNodeTexNoise")
    nz.inputs["Scale"].default_value = 9.0
    nz.inputs["Detail"].default_value = 8
    nt.links.new(co.outputs["Object"], nz.inputs["Vector"])
    fine = nt.nodes.new("ShaderNodeTexNoise")
    fine.inputs["Scale"].default_value = 120.0
    fine.inputs["Detail"].default_value = 4
    nt.links.new(co.outputs["Object"], fine.inputs["Vector"])
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(ca.outputs["Color"], sep.inputs["Color"])
    # skin = base * (0.8 + 0.4 * noise) * (0.92 + 0.16 * fine)
    # PALE: the head a cold, bloodless, waxy white (faint blue-violet in its hollows), the body a pale blue-grey that
    # sinks into the fog, the two meeting down the neck; a faint tracery of darker veins on the white
    ramp = nt.nodes.new("ShaderNodeValToRGB")          # body
    ramp.color_ramp.elements[0].color = (0.26, 0.275, 0.3, 1)
    ramp.color_ramp.elements[1].color = (0.36, 0.375, 0.4, 1)
    nt.links.new(nz.outputs["Fac"], ramp.inputs["Fac"])
    hramp = nt.nodes.new("ShaderNodeValToRGB")         # head
    hramp.color_ramp.elements[0].color = (0.7, 0.705, 0.74, 1)
    hramp.color_ramp.elements[1].color = (0.86, 0.855, 0.84, 1)
    nt.links.new(nz.outputs["Fac"], hramp.inputs["Fac"])
    xyz = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(co.outputs["Object"], xyz.inputs["Vector"])
    hz = nt.nodes.new("ShaderNodeMapRange")            # 0 at the base of the neck .. 1 at the jaw
    hz.inputs["From Min"].default_value = 2.82
    hz.inputs["From Max"].default_value = 3.0
    hz.interpolation_type = "SMOOTHSTEP"
    nt.links.new(xyz.outputs["Z"], hz.inputs["Value"])
    hb = nt.nodes.new("ShaderNodeMixRGB")
    nt.links.new(hz.outputs["Result"], hb.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], hb.inputs["Color1"])
    nt.links.new(hramp.outputs["Color"], hb.inputs["Color2"])
    veins = nt.nodes.new("ShaderNodeTexVoronoi")       # thin dark lines (distance to the cell edge)
    veins.feature = "DISTANCE_TO_EDGE"
    veins.inputs["Scale"].default_value = 38.0
    nt.links.new(co.outputs["Object"], veins.inputs["Vector"])
    vr = nt.nodes.new("ShaderNodeMapRange")
    vr.inputs["From Min"].default_value = 0.0
    vr.inputs["From Max"].default_value = 0.035
    vr.inputs["To Min"].default_value = 0.22
    vr.inputs["To Max"].default_value = 0.0
    nt.links.new(veins.outputs["Distance"], vr.inputs["Value"])
    vm = nt.nodes.new("ShaderNodeMixRGB")
    vm.inputs["Color2"].default_value = (0.3, 0.3, 0.4, 1)
    nt.links.new(vr.outputs["Result"], vm.inputs["Fac"])
    nt.links.new(hb.outputs["Color"], vm.inputs["Color1"])
    fm = nt.nodes.new("ShaderNodeMixRGB")
    fm.blend_type = "MULTIPLY"
    fm.inputs["Fac"].default_value = 0.22
    nt.links.new(vm.outputs["Color"], fm.inputs["Color1"])
    nt.links.new(fine.outputs["Color"], fm.inputs["Color2"])
    deep = nt.nodes.new("ShaderNodeMixRGB")          # inside: towards near black with a trace of red
    deep.inputs["Color2"].default_value = (0.006, 0.0025, 0.002, 1)
    nt.links.new(sep.outputs["Red"], deep.inputs["Fac"])
    nt.links.new(fm.outputs["Color"], deep.inputs["Color1"])
    eye = nt.nodes.new("ShaderNodeMixRGB")
    eye.inputs["Color2"].default_value = (0.42, 0.42, 0.38, 1)   # milky, deep in the black sockets
    nt.links.new(sep.outputs["Green"], eye.inputs["Fac"])
    nt.links.new(deep.outputs["Color"], eye.inputs["Color1"])
    nt.links.new(eye.outputs["Color"], em.inputs["Color"])
    cimg = new("Stalker_Color", data=False)
    bake("EMIT", cimg, game)
    col = pixels(cimg)

    # roughness: skin 0.5 +- 0.08, wet inside (0.2), eyes glassy (0.06)
    for l in list(nt.links):
        if l.to_node == em:
            nt.links.remove(l)
    rr = nt.nodes.new("ShaderNodeMapRange")
    rr.inputs["To Min"].default_value = 0.36   # waxy
    rr.inputs["To Max"].default_value = 0.5
    nt.links.new(nz.outputs["Fac"], rr.inputs["Value"])
    wet = nt.nodes.new("ShaderNodeMix")
    wet.data_type = "FLOAT"
    wet.inputs["B"].default_value = 0.2
    nt.links.new(sep.outputs["Red"], wet.inputs["Factor"])
    nt.links.new(rr.outputs["Result"], wet.inputs["A"])
    gl = nt.nodes.new("ShaderNodeMix")
    gl.data_type = "FLOAT"
    gl.inputs["B"].default_value = 0.06
    nt.links.new(sep.outputs["Green"], gl.inputs["Factor"])
    nt.links.new(wet.outputs["Result"], gl.inputs["A"])
    nt.links.new(gl.outputs["Result"], em.inputs["Color"])
    rimg = new("Stalker_Rough")
    bake("EMIT", rimg, game)
    rough = pixels(rimg)[..., 0]

    # colour gets the deep AO multiplied in (so light reaching into the mouth still finds darkness)
    col[..., :3] *= (0.55 + 0.45 * ao[..., None])   # PALE: lighter on the skin (the mouth and sockets are painted near black anyway)
    tex.save(os.path.join(TEX, "Thr4K_StalkerPale_Color.png"), col, RES, RES)
    mask = np.stack([np.zeros_like(ao), ao, np.zeros_like(ao), 1.0 - rough], axis=-1)
    tex.save(os.path.join(TEX, "Thr4K_StalkerPale_Mask.png"), mask, RES, RES)
    return {"ao_mean": float(ao.mean())}


def joints():
    j = rig_joints_orig()
    out = []
    for name, h, t, parent in j:
        if name == "Neck":
            h, t = (0, -0.10, 2.75), (0, -0.225, 3.12)
        elif name == "Head":
            h, t = (0, -0.225, 3.12), (0, -0.258, 3.50)
        elif name.startswith("Shoulder"):
            s = 1 if h[0] > 0 else -1
            h, t = (s * 0.105, -0.08, 2.69), (s * 0.24, -0.055, 2.60)
        elif name.startswith("UpperArm"):
            s = 1 if h[0] > 0 else -1
            h = (s * 0.24, -0.055, 2.60)
        out.append((name, h, t, parent))
    return out


rig_joints_orig = rig.joints


def preview(coll, sculpt, game):
    """Fast look renders (EEVEE) of the sculpt: face, three-quarter, full figure, and the game mesh mouth open."""
    out = os.path.join(os.environ.get("VANTH_PREVIEW", PROJECT), "")
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in [e.identifier for e in sc.render.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE_NEXT"
    base.stage(coll)
    mat = base.skin_material()
    nt = mat.node_tree
    b = nt.nodes["Principled BSDF"]
    for o in (sculpt, game):
        at = o.data.color_attributes.new("Region", "FLOAT_COLOR", "POINT")
        for v in o.data.vertices:
            r = region(v.co, v.normal)
            at.data[v.index].color = ((0.006, 0.003, 0.002, 1) if 0 < r < 2 else (0.42, 0.42, 0.38, 1) if r >= 2 else ((0.66, 0.66, 0.67, 1) if v.co.z > 2.92 else (0.26, 0.27, 0.29, 1)))
    an = nt.nodes.new("ShaderNodeAttribute")
    an.attribute_name = "Region"
    nt.links.new(an.outputs["Color"], b.inputs["Base Color"])
    top = bpy.data.lights.new("Slit", "AREA")
    top.energy, top.size, top.color = 500, 0.4, (0.75, 0.85, 0.95)
    lo = bpy.data.objects.new("Slit", top)
    lo.location = (0.3, -0.8, 5.2)
    coll.objects.link(lo)
    for o in (sculpt, game):
        o.data.materials.clear()
        o.data.materials.append(mat)
    game.location.x = 1.2
    cam = bpy.data.objects.get("Camera")
    if cam is None:
        cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
        coll.objects.link(cam)
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = 900, 1100
    shots = {"face": ((0.0, -1.25, 3.3), (0, -0.3, 3.28), 60), "face34": ((0.75, -0.95, 3.25), (0, -0.3, 3.28), 60),
             "side": ((1.1, -0.3, 3.25), (0, -0.3, 3.28), 60), "full": ((1.8, -6.0, 2.0), (0.3, 0, 1.8), 50),
             "open": ((1.2, -1.25, 3.3), (1.2, -0.3, 3.24), 60)}
    for n, (loc, at, lens) in shots.items():
        if n == "open":
            game.data.shape_keys.key_blocks["MouthOpen"].value = 1.0
            game.data.shape_keys.key_blocks["Tension"].value = 0.8
            game.data.shape_keys.key_blocks["Sockets"].value = 0.6
        cam.location = loc
        cam.rotation_euler = (Vector(at) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        cam.data.lens = lens
        sc.render.filepath = out + f"pale_{n}.png"
        bpy.ops.render.render(write_still=True)
    tri = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons)
    return {"sculpt_tris": tri(sculpt), "game_tris": tri(game)}


def main():
    coll = base.reset()
    skin = body(coll)
    parts = [skin] + base.bones(coll, skin)
    sculpt = base.fuse(coll, parts)
    base.sculpt_pass_body = None
    carve(coll, sculpt)
    face_sculpt(sculpt)
    add_eyes(coll, sculpt)
    game = base.game_copy(coll, sculpt, tris=42000)
    game.location.x = 0.0
    shape_keys(game)
    if "--preview" in sys.argv:
        return preview(coll, sculpt, game)
    rig.joints = joints
    arm = rig.build_armature(coll)
    unwrap(game)
    info = textures(game, sculpt)
    game.data.color_attributes.remove(game.data.color_attributes["Region"])
    game.data.materials.clear()
    game.data.materials.append(base.skin_material())
    loose = rig.skin(game, arm)
    if loose:   # anything heat weighting missed (the eyes, deep inside the mouth) follows the head
        hg = game.vertex_groups.get("Head") or game.vertex_groups.new(name="Head")
        lv = [v.index for v in game.data.vertices if not any(g.weight > 1e-4 for g in v.groups)]
        hg.add(lv, 1.0, "REPLACE")
    os.makedirs(os.path.dirname(FBX), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    game.select_set(True)
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=FBX, use_selection=True, object_types={"MESH", "ARMATURE"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", use_mesh_modifiers=False, add_leaf_bones=False,
        use_armature_deform_only=True, armature_nodetype="NULL", bake_anim=False)
    tri = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(PROJECT, "ArtSource", "Blender", "Threshold", "vanth_stalker_pale.blend"))
    return {"sculpt_tris": tri(sculpt), "game_tris": tri(game), "loose": loose, "keys": len(game.data.shape_keys.key_blocks),
            "height": max(v.co.z for v in sculpt.data.vertices), **info}


if __name__ == "__main__":
    print("VANTH_STALKER_PALE", main())
