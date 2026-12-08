# VANTH Relay kit, HD pass: bake the procedural materials (relay_hd_materials.py) into Unity URP texture sets.
# Per object it writes, to Assets/Art/Textures/Relay/:
#   <Name>_BaseColor.png  sRGB albedo
#   <Name>_Normal.png     tangent-space normal, OpenGL (+Y), matches Unity
#   <Name>_Mask.png       R = metallic, G = ambient occlusion, B = 0, A = smoothness (URP Lit metallic workflow;
#                         the same texture serves _MetallicGlossMap and _OcclusionMap)
#   <Name>_Emission.png   (only when the object glows)
import bpy, os, time
import numpy as np

OUT = r"C:\Unity\Editors\VANTH\Assets\Art\Textures\Relay"


def _images(name, size):
    imgs = {}
    for ch, non_color in (("base", False), ("rough", True), ("metal", True), ("emit", False), ("normal", True), ("ao", True)):
        n = f"BAKE_{name}_{ch}"
        old = bpy.data.images.get(n)
        if old: bpy.data.images.remove(old)
        im = bpy.data.images.new(n, size, size, alpha=False, float_buffer=True)
        im.colorspace_settings.name = 'Non-Color' if non_color else 'sRGB'
        imgs[ch] = im
    return imgs


def _target(mats, im):
    for m in mats:
        nt = m.node_tree
        nd = nt.nodes.get("BAKE_TARGET") or nt.nodes.new("ShaderNodeTexImage")
        nd.name = "BAKE_TARGET"; nd.image = im
        nt.nodes.active = nd


def _route(mats, ch):
    """Send a channel straight to the material output through an Emission shader (or restore with None)."""
    for m in mats:
        nt = m.node_tree
        out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
        p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
        em = nt.nodes.get("BAKE_EMIT") or nt.nodes.new("ShaderNodeEmission")
        em.name = "BAKE_EMIT"
        for l in list(out.inputs["Surface"].links): nt.links.remove(l)
        if ch is None:
            nt.links.new(p.outputs["BSDF"], out.inputs["Surface"]); continue
        src = nt.nodes["CH_" + ch].outputs[2 if ch in ("base", "emit") else 0]
        for l in list(em.inputs["Color"].links): nt.links.remove(l)
        nt.links.new(src, em.inputs["Color"])
        em.inputs["Strength"].default_value = 1.0
        nt.links.new(em.outputs["Emission"], out.inputs["Surface"])


def _bake(kind, samples, margin=12):
    sc = bpy.context.scene
    sc.cycles.samples = samples
    sc.cycles.use_denoising = False
    sc.render.bake.margin = margin
    sc.render.bake.margin_type = 'EXTEND'
    sc.render.bake.target = 'IMAGE_TEXTURES'
    sc.render.bake.use_clear = True
    if kind == 'NORMAL':
        sc.render.bake.normal_space = 'TANGENT'
        sc.render.bake.normal_r, sc.render.bake.normal_g, sc.render.bake.normal_b = 'POS_X', 'POS_Y', 'POS_Z'
    bpy.ops.object.bake(type=kind)


def _px(im):
    a = np.empty(im.size[0] * im.size[1] * 4, np.float32)
    im.pixels.foreach_get(a)
    return a.reshape(im.size[1], im.size[0], 4)


def _save(name, rgba, srgb):
    h, w = rgba.shape[:2]
    path = os.path.join(OUT, name + ".png")
    im = bpy.data.images.get(name)
    if im: bpy.data.images.remove(im)
    im = bpy.data.images.new(name, w, h, alpha=True)
    im.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'
    im.pixels.foreach_set(np.clip(rgba, 0, 1).astype(np.float32).ravel())
    im.filepath_raw = path; im.file_format = 'PNG'
    sc = bpy.context.scene
    im.save()
    return path


def bake_object(ob, size, channels=("base", "rough", "metal", "normal", "ao"), samples=96):
    t0 = time.time()
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    mats = [m for m in ob.data.materials]
    hidden = {}
    for o in sc.objects:                          # bake each object on its own: no foreign occlusion
        hidden[o.name] = o.hide_render
        o.hide_render = (o != ob) and o.type == 'MESH'
    for o in bpy.context.view_layer.objects: o.select_set(False)
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    imgs = _images(ob.name, size)
    try:
        for ch in channels:
            _target(mats, imgs[ch])
            if ch in ("base", "rough", "metal", "emit"):
                _route(mats, ch); _bake('EMIT', samples if ch == "base" else max(16, samples // 3))
            elif ch == "normal":
                _route(mats, None); _bake('NORMAL', 16)
            elif ch == "ao":
                _route(mats, None)
                sc.world.light_settings.distance = 0.6
                _bake('AO', 128)
    finally:
        _route(mats, None)
        for m in mats:
            n = m.node_tree.nodes.get("BAKE_TARGET")
            if n: m.node_tree.nodes.remove(n)
            e = m.node_tree.nodes.get("BAKE_EMIT")
            if e: m.node_tree.nodes.remove(e)
        for n, h in hidden.items(): sc.objects[n].hide_render = h
    files = {}
    # Blender stores pixels bottom-up and PNG save handles it, so arrays go straight back out.
    if "base" in channels:
        b = _px(imgs["base"]); b[..., 3] = 1
        files["BaseColor"] = _save(ob.name + "_BaseColor", b, True)
    if "normal" in channels:
        n = _px(imgs["normal"]); n[..., 3] = 1
        files["Normal"] = _save(ob.name + "_Normal", n, False)
    if "rough" in channels:
        r = _px(imgs["rough"])[..., 0]
        m = _px(imgs["metal"])[..., 0] if "metal" in channels else np.zeros_like(r)
        ao = _px(imgs["ao"])[..., 0] if "ao" in channels else np.ones_like(r)
        ao = 0.25 + 0.75 * ao                     # keep some light in deep corners; Unity adds its own SSAO
        mask = np.stack([m, ao, np.zeros_like(r), 1.0 - r], axis=-1)
        files["Mask"] = _save(ob.name + "_Mask", mask, False)
    if "emit" in channels:
        e = _px(imgs["emit"]); e[..., 3] = 1
        files["Emission"] = _save(ob.name + "_Emission", e, True)
    for im in imgs.values(): bpy.data.images.remove(im)
    return {"object": ob.name, "size": size, "seconds": round(time.time() - t0, 1), "files": files}
