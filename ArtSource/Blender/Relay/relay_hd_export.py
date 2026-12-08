# VANTH Relay kit, HD pass: export to Unity. Run inside Blender after relay_hd_bake.py.
# - one FBX per piece in Assets/Art/Models/Relay/ (single material slot each = one draw call),
#   exported at the origin, metres, Y up, custom (hardened) normals, Mikk tangents computed by Unity;
# - URP materials in Assets/Art/Materials/Relay/ wired to the baked texture sets;
# - .meta files for everything, GUIDs derived from the asset path (stable across re-exports), FBX metas
#   remapping the material slot to the .mat, texture metas with the right type / colour space.
import bpy, os, re, uuid

PROJECT = r"C:\Unity\Editors\VANTH"
REL_MODELS, REL_MATS, REL_TEX = "Assets/Art/Models/Relay", "Assets/Art/Materials/Relay", "Assets/Art/Textures/Relay"
TEMPL = os.path.join(PROJECT, "Assets", "VANTH_Map", "Materials")


def P(rel): return os.path.join(PROJECT, *rel.split("/"))
def guid(rel): return uuid.uuid5(uuid.NAMESPACE_URL, "vanth-art/" + rel).hex
def read(p): return open(p, encoding="utf-8").read()
def write(p, t):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, "w", newline="\n", encoding="utf-8") as f: f.write(t)


# ------------------------------------------------------------------------------------------------ texture metas
def texture_meta(rel, kind):
    """kind: 'color' (sRGB), 'linear' (mask), 'normal'."""
    src = "VANTH_Steel_Normal.png.meta" if kind == "normal" else "VANTH_Steel_Albedo.png.meta"
    t = read(os.path.join(PROJECT, "Assets", "Art", "Textures", "Metal", src))
    t = re.sub(r"guid: \w+", f"guid: {guid(rel)}", t, count=1)
    if kind == "linear": t = t.replace("sRGBTexture: 1", "sRGBTexture: 0")
    write(P(rel) + ".meta", t)
    return guid(rel)


# ------------------------------------------------------------------------------------------------ materials
def set_tex(t, slot, g, scale=1.0):
    return re.sub(r"(- %s:\n        m_Texture: )\{[^}]*\}(\n        m_Scale: )\{[^}]*\}" % slot,
                  r"\g<1>{fileID: 2800000, guid: %s, type: 3}\g<2>{x: %g, y: %g}" % (g, scale, scale), t)


def set_f(t, k, v): return re.sub(r"(- %s: )[-\d.e]+" % k, r"\g<1>%g" % v, t)
def set_c(t, k, c): return re.sub(r"(- %s: )\{[^}]*\}" % k, r"\g<1>{r: %g, g: %g, b: %g, a: 1}" % c, t)


def micro_detail(size=512, tile_m=0.5):
    """Seamless close-up grain for concrete and iron (URP detail maps): periodic 1/f noise, so it tiles exactly.
    Writes VR_MicroDetail_Albedo (neutral 0.5 grey, x2 multiply) and VR_MicroDetail_Normal (OpenGL)."""
    import numpy as np
    rng = np.random.default_rng(1307)
    f = np.fft.fftfreq(size)
    fr = np.sqrt(f[None, :] ** 2 + f[:, None] ** 2); fr[0, 0] = 1
    def field(power, lo_cut):
        spec = np.fft.fft2(rng.standard_normal((size, size))) / fr ** power
        spec[fr < lo_cut] = 0
        h = np.real(np.fft.ifft2(spec)); return (h - h.mean()) / (h.std() + 1e-9)
    pores = field(0.6, 0.02)
    grain = field(0.9, 0.03)                                          # only features under ~2 cm
    pits = np.clip(field(0.3, 0.05) - 2.2, 0, None)                   # sparse small air holes
    h = 0.55 * pores + 0.45 * grain - 1.5 * pits
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5
    k = 0.35
    n = np.dstack([-dx * k, -dy * k, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    nrm = np.dstack([n * 0.5 + 0.5, np.ones_like(h)])
    alb = 0.5 + 0.025 * grain - 0.1 * np.clip(pits, 0, 1)
    alb = np.dstack([alb, alb, alb, np.ones_like(h)])
    out = {}
    for name, arr, cs in (("VR_MicroDetail_Normal", nrm, 'Non-Color'), ("VR_MicroDetail_Albedo", alb, 'Non-Color')):
        im = bpy.data.images.get(name)
        if im: bpy.data.images.remove(im)
        im = bpy.data.images.new(name, size, size, alpha=True)
        im.colorspace_settings.name = cs
        im.pixels.foreach_set(np.clip(arr, 0, 1).astype(np.float32).ravel())
        im.filepath_raw = P(f"{REL_TEX}/{name}.png"); im.file_format = 'PNG'; im.save()
        bpy.data.images.remove(im)
        # URP expects the detail albedo as an sRGB texture centred on byte 128 (it doubles it in gamma space).
        out[name] = texture_meta(f"{REL_TEX}/{name}.png", "normal" if "Normal" in name else "color")
    return out, tile_m


def metres_per_uv(ob):
    """How many metres one UV unit spans on this mesh (uniform after packing), for detail-map tiling."""
    import math
    me = ob.data; uv = me.uv_layers.active.data
    a3 = auv = 0.0
    for p in me.polygons:
        a3 += p.area
        pts = [uv[i].uv for i in p.loop_indices]
        s = 0.0
        for i in range(1, len(pts) - 1):
            (x0, y0), (x1, y1), (x2, y2) = pts[0], pts[i], pts[i + 1]
            s += abs((x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)) / 2
        auv += s
    return math.sqrt(a3 / auv)


def material(name, template, base=None, normal=None, mask=None, emission=None, base_color=(1, 1, 1),
             emission_color=(0, 0, 0), detail=None):
    t = read(os.path.join(TEMPL, template))
    t = t.replace(f"m_Name: {template[:-4]}\n", f"m_Name: {name}\n", 1)
    for slot in ("_BaseMap", "_MainTex", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap", "_EmissionMap",
                 "_DetailAlbedoMap", "_DetailNormalMap", "_DetailMask"):
        t = re.sub(r"(- %s:\n        m_Texture: )\{[^}]*\}(\n        m_Scale: )\{[^}]*\}" % slot,
                   r"\g<1>{fileID: 0}\g<2>{x: 1, y: 1}", t)
    kw = []
    if base: t = set_tex(set_tex(t, "_BaseMap", base), "_MainTex", base)
    if normal:
        t = set_tex(t, "_BumpMap", normal); t = set_f(t, "_BumpScale", 1); kw.append("_NORMALMAP")
    if mask:
        t = set_tex(t, "_MetallicGlossMap", mask); t = set_tex(t, "_OcclusionMap", mask)
        t = set_f(t, "_Metallic", 1); t = set_f(t, "_Smoothness", 1); t = set_f(t, "_OcclusionStrength", 1)
        t = set_f(t, "_SmoothnessTextureChannel", 0)
        kw += ["_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP"]
    if emission:
        t = set_tex(t, "_EmissionMap", emission); kw.append("_EMISSION")
        t = t.replace("m_LightmapFlags: 4", "m_LightmapFlags: 2")
    if detail:                                     # (albedo guid, normal guid, tiling, normal strength)
        da, dn, tiling, strength = detail
        t = set_tex(t, "_DetailAlbedoMap", da, tiling); t = set_tex(t, "_DetailNormalMap", dn, tiling)
        t = set_f(t, "_DetailAlbedoMapScale", 1); t = set_f(t, "_DetailNormalMapScale", strength)
        kw.append("_DETAIL_MULX2")
    t = set_c(t, "_BaseColor", base_color); t = set_c(t, "_Color", base_color)
    t = set_c(t, "_EmissionColor", emission_color)
    t = re.sub(r"  m_ValidKeywords:.*?\n  m_InvalidKeywords:", "  m_ValidKeywords:" +
               ("".join(f"\n  - {k}" for k in sorted(kw)) if kw else " []") + "\n  m_InvalidKeywords:", t, flags=re.S)
    rel = f"{REL_MATS}/{name}.mat"
    write(P(rel), t)
    write(P(rel) + ".meta", f"fileFormatVersion: 2\nguid: {guid(rel)}\nNativeFormatImporter:\n  externalObjects: {{}}\n"
          "  mainObjectFileID: 2100000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    return guid(rel)


# ------------------------------------------------------------------------------------------------ FBX
def export_fbx(ob, unity_mat_name, mat_guid):
    rel = f"{REL_MODELS}/{ob.name}.fbx"
    # Export a copy at the origin with one material slot named after the Unity material.
    cp = ob.copy(); cp.data = ob.data.copy(); cp.location = (0, 0, 0)
    bpy.context.scene.collection.objects.link(cp)
    m = bpy.data.materials.get(unity_mat_name) or bpy.data.materials.new(unity_mat_name)
    cp.data.materials.clear(); cp.data.materials.append(m)
    for o in bpy.context.view_layer.objects: o.select_set(False)
    cp.select_set(True); bpy.context.view_layer.objects.active = cp
    name = ob.name
    ob.name = name + "_src"; cp.name = name; cp.data.name = name
    try:
        bpy.ops.export_scene.fbx(
            filepath=P(rel), use_selection=True, object_types={'MESH'},
            apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
            axis_forward='-Z', axis_up='Y', bake_space_transform=True,
            mesh_smooth_type='OFF', use_mesh_modifiers=True, use_tspace=False, add_leaf_bones=False,
            bake_anim=False, path_mode='STRIP', embed_textures=False)
    finally:
        me = cp.data
        bpy.data.objects.remove(cp, do_unlink=True); bpy.data.meshes.remove(me)
        ob.name = name
    t = read(os.path.join(PROJECT, "Assets", "Art", "Models", "Citadel", "VC_Pillar.fbx.meta"))
    t = re.sub(r"guid: \w+", f"guid: {guid(rel)}", t, count=1)
    t = t.replace("  externalObjects: {}\n",
                  "  externalObjects:\n  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n"
                  f"      name: {unity_mat_name}\n    second: {{fileID: 2100000, guid: {mat_guid}, type: 2}}\n", 1)
    t = t.replace("materialImportMode: 0", "materialImportMode: 2", 1)
    write(P(rel) + ".meta", t)
    me = ob.data
    lo = [min(v.co[k] for v in me.vertices) for k in range(3)]
    hi = [max(v.co[k] for v in me.vertices) for k in range(3)]
    return {"fbx": rel, "guid": guid(rel), "tris": len(me.polygons), "verts": len(me.vertices),
            "unity_size_xyz": [round(hi[0] - lo[0], 3), round(hi[2] - lo[2], 3), round(hi[1] - lo[1], 3)],
            "unity_y_range": [round(lo[2], 3), round(hi[2], 3)], "material": unity_mat_name}


def export_all():
    T = lambda n: f"{REL_TEX}/{n}.png"
    tex = {}
    for n, k in (("VR_Vessel_Body_BaseColor", "color"), ("VR_Vessel_Body_Normal", "normal"), ("VR_Vessel_Body_Mask", "linear"),
                 ("VR_Vessel_Core_Emission", "color"),
                 ("VR_Echo_Tablet_BaseColor", "color"), ("VR_Echo_Tablet_Normal", "normal"), ("VR_Echo_Tablet_Mask", "linear"),
                 ("VR_Echo_Tablet_Emission", "color")):
        tex[n] = texture_meta(T(n), k)
    micro, tile_m = micro_detail()
    da, dn = micro["VR_MicroDetail_Albedo"], micro["VR_MicroDetail_Normal"]
    tiling = {n: round(metres_per_uv(bpy.data.objects[n]) / tile_m, 3) for n in ("VR_Vessel_Body", "VR_Echo_Tablet")}
    mats = {
        "M_VR_Vessel": material("M_VR_Vessel", "V_Steel.mat", tex["VR_Vessel_Body_BaseColor"], tex["VR_Vessel_Body_Normal"],
                                tex["VR_Vessel_Body_Mask"], detail=(da, dn, tiling["VR_Vessel_Body"], 0.45)),
        "M_VR_VesselCore": material("M_VR_VesselCore", "V_Ember.mat", tex["VR_Vessel_Core_Emission"],
                                    base_color=(1.0, 0.45, 0.12)),   # editor colour only; Vessel.cs drives it in play
        "M_VR_Echo": material("M_VR_Echo", "V_Steel.mat", tex["VR_Echo_Tablet_BaseColor"], tex["VR_Echo_Tablet_Normal"],
                              tex["VR_Echo_Tablet_Mask"], tex["VR_Echo_Tablet_Emission"], emission_color=(1.35, 1.35, 1.35),
                              detail=(da, dn, tiling["VR_Echo_Tablet"], 0.35)),
    }
    out = {}
    for ob_name, mat in (("VR_Vessel_Body", "M_VR_Vessel"), ("VR_Vessel_Core", "M_VR_VesselCore"), ("VR_Echo_Tablet", "M_VR_Echo")):
        out[ob_name] = export_fbx(bpy.data.objects[ob_name], mat, mats[mat])
    tex.update(micro)
    return {"models": out, "materials": mats, "textures": tex, "detail_tiling": tiling, "detail_tile_m": tile_m}
