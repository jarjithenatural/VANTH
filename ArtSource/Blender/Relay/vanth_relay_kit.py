# VANTH Relay kit: the Vessel (light beacon) and the Echo (inscribed tablet).
# Generated in Blender (headless) and exported to Unity as FBX, with URP materials and a generated texture.
#
#   blender -b --factory-startup --python ArtSource/Blender/Relay/vanth_relay_kit.py
#
# Writes:
#   ArtSource/Blender/Relay/VANTH_RelayKit.blend      editable source
#   Assets/Art/Models/Relay/VR_*.fbx                   one FBX per piece (+ .meta with material remaps)
#   Assets/Art/Materials/Relay/M_VR_*.mat              URP materials (+ .meta)
#   Assets/Art/Textures/Relay/VR_EchoGlyphs.png        inscription texture (+ .meta)
#   ArtSource/Blender/Relay/relay_kit_report.json      measured dimensions / counts for ASSETS.md
#
# Conventions (same as the Megastructure and Citadel kits):
#   metres, 1 Blender unit = 1 Unity unit; Blender Z up -> Unity Y up; Blender Y depth -> Unity Z.
#   UVs are box-projected in metres so the shared concrete textures tile at the same scale everywhere;
#   only the Echo's glowing panel has 0-1 UVs (it carries the inscription texture).
#   Every piece is built from closed, chamfered shells; faces buried inside a neighbouring shell are removed.
#   Colliders are NOT in these meshes: Unity uses simple box colliders.
# GUIDs are derived from the asset path, so re-running the script never breaks references in Unity.
import bpy, bmesh, os, math, json, re, uuid, random
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
REL_MODELS = "Assets/Art/Models/Relay"
REL_MATS = "Assets/Art/Materials/Relay"
REL_TEX = "Assets/Art/Textures/Relay"
TEMPLATES = os.path.join(PROJECT, "Assets", "VANTH_Map", "Materials")


def P(rel): return os.path.join(PROJECT, *rel.split("/"))
def guid(rel): return uuid.uuid5(uuid.NAMESPACE_URL, "vanth-art/" + rel).hex


def write_if_missing(path, text):
    if not os.path.exists(path):
        with open(path, "w", newline="\n") as f: f.write(text)


def folder_meta(rel):
    os.makedirs(P(rel), exist_ok=True)
    write_if_missing(P(rel) + ".meta", f"fileFormatVersion: 2\nguid: {guid(rel)}\nfolderAsset: yes\nDefaultImporter:\n"
                     "  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")


for rel in ("Assets/Art/Materials", REL_MATS, REL_MODELS, REL_TEX):
    folder_meta(rel)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0

# ------------------------------------------------------------------------------------------------ texture
TEX_NAME = "VR_EchoGlyphs"
TEX_W, TEX_H = 256, 512


def glyph_texture():
    """Inscription mask for the Echo panel: a faint field, a border rule and five lines of an unknown script.
    Grey-scale (stored RGB): the material multiplies it by its HDR colour, so 1.0 = full glow."""
    rng = random.Random(1307)
    img = np.full((TEX_H, TEX_W), 0.16, np.float32)
    def rect(x0, y0, x1, y1, v=1.0):
        img[max(0, y0):min(TEX_H, y1), max(0, x0):min(TEX_W, x1)] = v
    def line(x0, y0, x1, y1, w=3):
        n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
        for i in range(n):
            t = i / max(1, n - 1)
            x, y = int(round(x0 + (x1 - x0) * t)), int(round(y0 + (y1 - y0) * t))
            rect(x - w // 2, y - w // 2, x - w // 2 + w, y - w // 2 + w)
    m = 14                                                   # border rule, inset 14 px
    for x0, y0, x1, y1 in ((m, m, TEX_W - m, m + 3), (m, TEX_H - m - 3, TEX_W - m, TEX_H - m),
                           (m, m, m + 3, TEX_H - m), (TEX_W - m - 3, m, TEX_W - m, TEX_H - m)):
        rect(x0, y0, x1, y1, 0.75)
    # Five lines of glyphs, top to bottom; each glyph is drawn from strokes on a 3 x 4 lattice.
    gw, gh, gap = 26, 40, 10
    rows = 5
    top = 70
    for r in range(rows):
        y = top + r * 78
        count = rng.randint(5, 7)
        width = count * gw + (count - 1) * gap
        x = (TEX_W - width) // 2
        for _ in range(count):
            lat = [(x + i * gw // 2, y + j * gh // 3) for j in range(4) for i in range(3)]
            spine = rng.choice((0, 1, 2))
            line(*lat[spine], *lat[9 + spine])               # every glyph has one vertical spine
            for _s in range(rng.randint(2, 3)):
                a, b = rng.sample(range(12), 2)
                line(*lat[a], *lat[b])
            x += gw + gap
    # Soft glow: blend with a blurred copy (separable box blur).
    k = 5
    blur = img.copy()
    for axis in (0, 1):
        acc = np.zeros_like(blur)
        for d in range(-k, k + 1): acc += np.roll(blur, d, axis=axis)
        blur = acc / (2 * k + 1)
    img = np.clip(np.maximum(img, blur * 1.25), 0, 1)
    img = img[::-1]                                          # Blender images are stored bottom-up
    rgba = np.dstack([img, img, img, np.ones_like(img)]).astype(np.float32)
    im = bpy.data.images.new(TEX_NAME, TEX_W, TEX_H, alpha=False)
    im.pixels.foreach_set(rgba.ravel())
    im.filepath_raw = P(f"{REL_TEX}/{TEX_NAME}.png")
    im.file_format = 'PNG'
    im.save()
    return im


glyph_img = glyph_texture()
mote_meta = open(os.path.join(PROJECT, "Assets", "Art", "Textures", "Clouds", "VANTH_Mote.png.meta")).read()
tex_rel = f"{REL_TEX}/{TEX_NAME}.png"
tex_meta = re.sub(r"guid: \w+", f"guid: {guid(tex_rel)}", mote_meta, count=1)
tex_meta = tex_meta.replace("sRGBTexture: 0", "sRGBTexture: 1").replace("maxTextureSize: 2048", "maxTextureSize: 512")
write_if_missing(P(tex_rel) + ".meta", tex_meta)

# ------------------------------------------------------------------------------------------------ materials
# Each Unity material is derived from the game's own material of the same family, so it inherits the
# project's URP Lit / Unlit setup, detail maps and tiling; only name, colour and maps are changed.
MATS = {
    # name                 template              base colour (linear, HDR allowed)   extra
    "M_VR_Concrete":   ("V_Concrete_Warm.mat", (0.74, 0.76, 0.79), {}),
    "M_VR_Iron":       ("V_Steel.mat",         (0.30, 0.32, 0.35), {"_Smoothness": 0.34}),
    "M_VR_Ember":      ("V_Ember.mat",         (4.0, 1.9, 0.6),    {}),
    "M_VR_EchoStone":  ("V_Concrete_Dark.mat", (0.30, 0.32, 0.35), {"_Smoothness": 0.14}),
    "M_VR_EchoLight":  ("V_Echo.mat",          (1.1, 1.3, 1.6),    {"_BaseMap": guid(tex_rel)}),
}


def write_material(name, template, col, extra):
    t = open(os.path.join(TEMPLATES, template)).read()
    t = t.replace(f"m_Name: {template[:-4]}\n", f"m_Name: {name}\n", 1)   # the Material's name, not the AssetVersion block's
    assert f"m_Name: {name}\n" in t, name
    c = "{r: %g, g: %g, b: %g, a: 1}" % col
    t = re.sub(r"(- _BaseColor: )\{[^}]*\}", r"\g<1>" + c, t)
    t = re.sub(r"(- _Color: )\{[^}]*\}", r"\g<1>" + c, t)
    for k, v in extra.items():
        if k == "_BaseMap":
            for slot in ("_BaseMap", "_MainTex"):
                t = re.sub(r"(- %s:\n        m_Texture: )\{[^}]*\}(\n        m_Scale: )\{[^}]*\}" % slot,
                           r"\g<1>{fileID: 2800000, guid: %s, type: 3}\g<2>{x: 1, y: 1}" % v, t)
        else:
            t = re.sub(r"(- %s: )[-\d.e]+" % k, r"\g<1>%g" % v, t)
    rel = f"{REL_MATS}/{name}.mat"
    with open(P(rel), "w", newline="\n") as f: f.write(t)
    write_if_missing(P(rel) + ".meta", f"fileFormatVersion: 2\nguid: {guid(rel)}\nNativeFormatImporter:\n"
                     "  externalObjects: {}\n  mainObjectFileID: 2100000\n  userData: \n  assetBundleName: \n"
                     "  assetBundleVariant: \n")
    return guid(rel)


MAT_GUIDS = {n: write_material(n, *v) for n, v in MATS.items()}

# Blender-side materials (preview only; Unity uses the .mat files above via the FBX import remap).
def bl_mat(name, col, emit=0.0, metal=0.0, rough=0.85, image=None):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    lin = tuple(min(1.0, c) for c in col)
    b.inputs["Base Color"].default_value = (*lin, 1)
    b.inputs["Metallic"].default_value = metal
    b.inputs["Roughness"].default_value = rough
    if emit > 0:
        b.inputs["Emission Color"].default_value = (*lin, 1)
        b.inputs["Emission Strength"].default_value = emit
    if image is not None:
        tn = m.node_tree.nodes.new("ShaderNodeTexImage"); tn.image = image
        m.node_tree.links.new(tn.outputs["Color"], b.inputs["Emission Color"])
        m.node_tree.links.new(tn.outputs["Color"], b.inputs["Base Color"])
    return m


BL = {
    "M_VR_Concrete": bl_mat("M_VR_Concrete", (0.74, 0.76, 0.79)),
    "M_VR_Iron": bl_mat("M_VR_Iron", (0.30, 0.32, 0.35), metal=0.6, rough=0.66),
    "M_VR_Ember": bl_mat("M_VR_Ember", (1.0, 0.48, 0.15), emit=4.0),
    "M_VR_EchoStone": bl_mat("M_VR_EchoStone", (0.30, 0.32, 0.35)),
    "M_VR_EchoLight": bl_mat("M_VR_EchoLight", (0.7, 0.82, 1.0), emit=2.0, image=glyph_img),
}

# ------------------------------------------------------------------------------------------------ geometry
class Shell:
    """One closed piece of a mesh: its bmesh geometry, material slot and bounding box (for burying faces)."""
    def __init__(self, bm, mat, lo, hi):
        self.bm, self.mat, self.lo, self.hi = bm, mat, Vector(lo), Vector(hi)


def box(c, s, mat, chamfer=0.0):
    """Axis-aligned box, centre c, size s (Blender axes, Z up), optional 45-degree chamfer on every edge."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((c[0] + v.co.x * s[0], c[1] + v.co.y * s[1], c[2] + v.co.z * s[2]))
    if chamfer > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=chamfer, offset_type='OFFSET', segments=1,
                        profile=0.5, affect='EDGES', clamp_overlap=True)
    h = Vector(s) / 2
    return Shell(bm, mat, Vector(c) - h, Vector(c) + h)


def bar(p0, p1, t, mat):
    """Square bar of thickness t between two points (any direction)."""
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
    return Shell(bm, mat, (-1e9,) * 3, (-1e9,) * 3)            # bars never bury other faces


def frustum(z0, z1, w0, w1, mat, chamfer=0.0):
    """Square frustum (tapered block) from width w0 at z0 to w1 at z1, centred on the Z axis."""
    bm = bmesh.new()
    a = [bm.verts.new((x * w0 / 2, y * w0 / 2, z0)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    b = [bm.verts.new((x * w1 / 2, y * w1 / 2, z1)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    bm.faces.new(list(reversed(a))); bm.faces.new(b)
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if chamfer > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=chamfer, offset_type='OFFSET', segments=1,
                        profile=0.5, affect='EDGES', clamp_overlap=True)
    w = max(w0, w1) / 2
    return Shell(bm, mat, (-min(w0, w1) / 2, -min(w0, w1) / 2, z0), (min(w0, w1) / 2, min(w0, w1) / 2, z1))


def assemble(name, shells, slots, panel_uv=None):
    """Merge shells into one mesh: drop faces buried in a neighbour, weld, box-project UVs in metres,
    assign material slots, and return the object. panel_uv(face) may return 0-1 UVs for special faces."""
    out = bmesh.new()
    uv = out.loops.layers.uv.new("UVMap")
    eps = 0.002
    for i, sh in enumerate(shells):
        sh.bm.normal_update()
        others = [o for j, o in enumerate(shells) if j != i and o.lo.x > -1e8]
        buried = set()
        for f in sh.bm.faces:
            probe = f.calc_center_median() + f.normal * eps
            for o in others:
                inside = all(o.lo[k] - 1e-5 <= probe[k] <= o.hi[k] + 1e-5 for k in range(3))
                verts_in = all(all(o.lo[k] - 1e-4 <= v.co[k] <= o.hi[k] + 1e-4 for k in range(3)) for v in f.verts)
                if inside and verts_in:
                    buried.add(f); break
        vmap = {}
        for f in sh.bm.faces:
            if f in buried: continue
            vs = []
            for v in f.verts:
                if v not in vmap: vmap[v] = out.verts.new(v.co)
                vs.append(vmap[v])
            nf = out.faces.new(vs)
            nf.material_index = slots.index(sh.mat)
        sh.bm.free()
    bmesh.ops.remove_doubles(out, verts=out.verts, dist=0.0001)
    bmesh.ops.dissolve_degenerate(out, edges=out.edges, dist=0.0001)
    out.normal_update()
    for f in out.faces:
        special = panel_uv(f) if panel_uv else None
        n = f.normal
        ax = max(range(3), key=lambda k: abs(n[k]))
        for loop in f.loops:
            p = loop.vert.co
            if special is not None:
                loop[uv].uv = special(p)
            elif ax == 0: loop[uv].uv = (p.y * (1 if n.x > 0 else -1), p.z)
            elif ax == 1: loop[uv].uv = (p.x * (-1 if n.y > 0 else 1), p.z)
            else: loop[uv].uv = (p.x, p.y)
    me = bpy.data.meshes.new(name)
    out.to_mesh(me); out.free()
    for p in me.polygons: p.use_smooth = False
    for s in slots: me.materials.append(BL[s])
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    return ob


# ---------------------------------------------------------------- the Vessel (pivot: ground centre)
# Same envelope as the in-game placeholder so it drops straight in: 3.2 x 3.2 m footprint, basin rim at
# 2.15 m, the ember core floating from 2.15 m to 3.65 m. The light column starts at 4.2 m (unchanged).
def vessel_body():
    C, I = "M_VR_Concrete", "M_VR_Iron"
    s = []
    s.append(box((0, 0, 0.15), (3.2, 3.2, 0.30), C, 0.04))              # ground slab
    s.append(box((0, 0, 0.45), (2.7, 2.7, 0.30), C, 0.035))             # step
    s.append(frustum(0.60, 1.80, 1.50, 1.10, C, 0.03))                  # tapered stem
    for x in (-1, 1):                                                   # four corner pilasters, set against the taper
        for y in (-1, 1):
            s.append(box((x * 0.60, y * 0.60, 1.05), (0.26, 0.26, 0.90), C, 0.025))
    s.append(box((0, 0, 1.69), (1.60, 1.60, 0.22), C, 0.03))            # collar under the basin
    s.append(box((0, 0, 1.875), (2.60, 2.60, 0.15), C, 0.03))           # basin floor
    t = 0.22                                                             # basin walls (N/S full, E/W between)
    for y in (-1, 1):
        s.append(box((0, y * (1.30 - t / 2), 2.05), (2.60, t, 0.20), C, 0.02))
    for x in (-1, 1):
        s.append(box((x * (1.30 - t / 2), 0, 2.05), (t, 2.60 - 2 * t, 0.20), C, 0.02))
    for x in (-1, 1):                                                    # iron cradle: four claws leaning in to the core
        for y in (-1, 1):
            s.append(bar((x * 1.19, y * 1.19, 2.08), (x * 0.36, y * 0.36, 2.95), 0.08, I))
            s.append(box((x * 1.19, y * 1.19, 2.18), (0.20, 0.20, 0.06), I, 0.01))   # foot plate on the rim
    return assemble("VR_Vessel_Body", s, [C, I])


def vessel_core():
    """The ember: an elongated hexagonal crystal, 0.45 m across, 1.5 m tall. Pivot at its lower tip.
    Its renderer is driven by Vessel.cs (unlit HDR _BaseColor via a MaterialPropertyBlock)."""
    bm = bmesh.new()
    r, z0, z1, z2, z3 = 0.225, 0.0, 0.34, 1.12, 1.50
    def ring(z, rot=0.0): return [bm.verts.new((r * math.cos(rot + k * math.pi / 3), r * math.sin(rot + k * math.pi / 3), z)) for k in range(6)]
    lo, hi = ring(z1), ring(z2)
    bot, top = bm.verts.new((0, 0, z0)), bm.verts.new((0, 0, z3))
    for k in range(6):
        j = (k + 1) % 6
        bm.faces.new((lo[j], lo[k], bot))
        bm.faces.new((lo[k], lo[j], hi[j], hi[k]))
        bm.faces.new((hi[k], hi[j], top))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return assemble("VR_Vessel_Core", [Shell(bm, "M_VR_Ember", (-1e9,) * 3, (-1e9,) * 3)], ["M_VR_Ember"])


# ---------------------------------------------------------------- the Echo (pivot: tablet centre)
# Same envelope as the placeholder (0.5 x 0.9 x 0.14 m tablet, cap on top). A dark stone frame holds a glowing
# inscribed panel, readable from both sides because Echo.cs spins it about Y.
def echo_tablet():
    S, L = "M_VR_EchoStone", "M_VR_EchoLight"
    s = []
    pw, ph = 0.38, 0.78                                                  # glowing panel (recessed 0.02 m each side)
    s.append(box((0, 0, 0), (pw, 0.10, ph), L, 0.0))
    f = 0.06
    for x in (-1, 1):
        s.append(box((x * (0.25 - f / 2), 0, 0), (f, 0.14, 0.90), S, 0.012))
    for z in (-1, 1):
        s.append(box((0, 0, z * (0.45 - f / 2)), (0.50 - 2 * f, 0.14, f), S, 0.012))
    s.append(box((0, 0, 0.49), (0.62, 0.22, 0.08), S, 0.015))           # cap
    s.append(frustum(-0.58, -0.45, 0.04, 0.14, S, 0.0))                 # short tapered foot (as deep as the frame)
    def panel_uv(face):
        if face.material_index != 1 or abs(face.normal.y) < 0.9: return None
        sgn = -1 if face.normal.y < 0 else 1                              # mirror the back so both sides read the same way
        return lambda p: (0.5 + sgn * -p.x / pw, 0.5 + p.z / ph)
    return assemble("VR_Echo_Tablet", s, [S, L], panel_uv)


pieces = [vessel_body(), vessel_core(), echo_tablet()]

# Preview layout in the .blend only (exported pieces are written at the origin).
pieces[1].location = (0, 0, 2.15)
pieces[2].location = (3.0, 0, 1.6)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "VANTH_RelayKit.blend"))

# ------------------------------------------------------------------------------------------------ export
FBX_META = open(os.path.join(PROJECT, "Assets", "Art", "Models", "Citadel", "VC_Pillar.fbx.meta")).read()
report = {}
for ob in pieces:
    loc = ob.location.copy(); ob.location = (0, 0, 0)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    rel = f"{REL_MODELS}/{ob.name}.fbx"
    slots = [m.name for m in ob.data.materials]
    remap = "".join(
        f"  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: {n}\n"
        f"    second: {{fileID: 2100000, guid: {MAT_GUIDS[n]}, type: 2}}\n" for n in slots)
    meta = re.sub(r"guid: \w+", f"guid: {guid(rel)}", FBX_META, count=1)
    meta = meta.replace("  externalObjects: {}\n", "  externalObjects:\n" + remap, 1)
    meta = meta.replace("materialImportMode: 0", "materialImportMode: 2", 1)
    write_if_missing(P(rel) + ".meta", meta)
    bpy.ops.export_scene.fbx(
        filepath=P(rel), use_selection=True, object_types={'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
        axis_forward='-Z', axis_up='Y', bake_space_transform=True,
        mesh_smooth_type='FACE', use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False,
        path_mode='STRIP', embed_textures=False)
    me = ob.data
    bm = bmesh.new(); bm.from_mesh(me)
    ngons = sum(1 for f in bm.faces if len(f.verts) > 4)
    nonman = sum(1 for e in bm.edges if not e.is_manifold)
    bm.free()
    lo = [min(v.co[k] for v in me.vertices) for k in range(3)]
    hi = [max(v.co[k] for v in me.vertices) for k in range(3)]
    report[ob.name] = {
        "fbx": rel, "faces": len(me.polygons), "tris": sum(len(p.vertices) - 2 for p in me.polygons),
        "verts": len(me.vertices), "ngons": ngons, "open_edges": nonman,
        # Unity axes: X = Blender X, Y = Blender Z, Z = Blender Y
        "unity_size_xyz": [round(hi[0] - lo[0], 3), round(hi[2] - lo[2], 3), round(hi[1] - lo[1], 3)],
        "unity_min_y": round(lo[2], 3), "unity_max_y": round(hi[2], 3),
        "materials": slots, "guid": guid(rel)}
    ob.location = loc

report["_materials"] = {n: {"guid": g, "template": MATS[n][0], "base_color": MATS[n][1]} for n, g in MAT_GUIDS.items()}
report["_textures"] = {TEX_NAME: {"png": tex_rel, "size": [TEX_W, TEX_H], "guid": guid(tex_rel)}}
with open(os.path.join(HERE, "relay_kit_report.json"), "w") as f: json.dump(report, f, indent=2)
print("VANTH_RELAY_KIT " + json.dumps({k: v for k, v in report.items() if not k.startswith("_")}))
