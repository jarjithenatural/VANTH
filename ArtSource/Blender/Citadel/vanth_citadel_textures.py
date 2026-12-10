# VANTH - Citadel interior texture sets, built from procedural Blender materials and baked with Cycles.
#
#   blender --background --factory-startup --python vanth_citadel_textures.py -- <out_dir> [size]
#
# Every field is a Blender shader-node graph (4D noise / Voronoi) sampled on a torus in 4D, so each map tiles
# seamlessly. Three scalar fields are baked per pass (into R, G, B of one emission bake); numpy then composes
# the final maps: Color (sRGB), Normal (OpenGL, +Y), Mask (R ambient occlusion, G smoothness, B height,
# A metallic), and the interior weathering map (R pour tone, G seepage, B grime, A blend).
#
# Sets:  Cit_Stone   honed dark stone: fine grain, pores, hairline cracks, foot-worn sheen
#        Cit_Iron    cold wrought iron: mill-scale mottling, two directions of fine scratches, pitting, dull oxide
#        Cit_Seep    interior weathering: mineral seepage running down walls, damp grime, tonal pours
#        Cit_Micro   close-range micro detail normal (pores and grain), tiled at about 0.7 m

import bpy, sys, math, os
import numpy as np

TAU = 2.0 * math.pi


# ---------------------------------------------------------------------------------------------- node helpers

class G:
    """A tiny builder around one material's node tree."""
    def __init__(self, mat):
        self.nt = mat.node_tree
        self.nt.nodes.clear()
        self.uv = self.n('ShaderNodeTexCoord').outputs['UV']
        sep = self.n('ShaderNodeSeparateXYZ'); self.link(self.uv, sep.inputs[0])
        self.u = self.math('MULTIPLY', sep.outputs[0], TAU)
        self.v = self.math('MULTIPLY', sep.outputs[1], TAU)
        self.cu, self.su = self.math('COSINE', self.u), self.math('SINE', self.u)
        self.cv, self.sv = self.math('COSINE', self.v), self.math('SINE', self.v)

    def n(self, kind, **props):
        node = self.nt.nodes.new(kind)
        for k, val in props.items(): setattr(node, k, val)
        return node

    def link(self, a, b): self.nt.links.new(a, b)

    def math(self, op, a, b=None, clamp=False):
        m = self.n('ShaderNodeMath', operation=op, use_clamp=clamp)
        for i, x in enumerate((a, b)):
            if x is None: continue
            if isinstance(x, (int, float)): m.inputs[i].default_value = x
            else: self.link(x, m.inputs[i])
        return m.outputs[0]

    def torus(self, ru, rv, seed=0.0, warp=None, warp_amt=0.0):
        """(vector, w) on a 4D torus: radius ru along u, rv along v. A seed shifts the torus in space."""
        comb = self.n('ShaderNodeCombineXYZ')
        x = self.math('ADD', self.math('MULTIPLY', self.cu, ru), seed * 17.31)
        y = self.math('ADD', self.math('MULTIPLY', self.su, ru), seed * 5.77)
        z = self.math('ADD', self.math('MULTIPLY', self.cv, rv), seed * 11.13)
        w = self.math('ADD', self.math('MULTIPLY', self.sv, rv), seed * 3.91)
        if warp is not None:  # domain warp by a scalar field (keeps tiling: the field itself tiles)
            x = self.math('ADD', x, self.math('MULTIPLY', warp, warp_amt))
            z = self.math('ADD', z, self.math('MULTIPLY', warp, warp_amt * 0.8))
        self.link(x, comb.inputs[0]); self.link(y, comb.inputs[1]); self.link(z, comb.inputs[2])
        return comb.outputs[0], w

    def noise(self, ru, rv, detail=4.0, rough=0.5, seed=0.0, warp=None, warp_amt=0.0, lac=2.0):
        vec, w = self.torus(ru, rv, seed, warp, warp_amt)
        t = self.n('ShaderNodeTexNoise', noise_dimensions='4D')
        t.inputs['Scale'].default_value = 1.0
        t.inputs['Detail'].default_value = detail
        t.inputs['Roughness'].default_value = rough
        t.inputs['Lacunarity'].default_value = lac
        self.link(vec, t.inputs['Vector']); self.link(w, t.inputs['W'])
        return t.outputs['Fac']

    def voronoi(self, ru, rv, feature='F1', seed=0.0, rand=1.0, warp=None, warp_amt=0.0, out='Distance'):
        vec, w = self.torus(ru, rv, seed, warp, warp_amt)
        t = self.n('ShaderNodeTexVoronoi', voronoi_dimensions='4D', feature=feature)
        t.inputs['Scale'].default_value = 1.0
        t.inputs['Randomness'].default_value = rand
        self.link(vec, t.inputs['Vector']); self.link(w, t.inputs['W'])
        return t.outputs[out]

    def emit_rgb(self, r, g, b):
        comb = self.n('ShaderNodeCombineColor')
        for i, x in enumerate((r, g, b)):
            if isinstance(x, (int, float)): comb.inputs[i].default_value = x
            else: self.link(x, comb.inputs[i])
        em = self.n('ShaderNodeEmission'); self.link(comb.outputs[0], em.inputs['Color'])
        out = self.n('ShaderNodeOutputMaterial'); self.link(em.outputs[0], out.inputs['Surface'])


# ---------------------------------------------------------------------------------------------- baking

def setup_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = 1
    sc.cycles.use_denoising = False
    sc.render.bake.margin = 0
    sc.view_settings.view_transform = 'Standard'
    bpy.ops.mesh.primitive_plane_add(size=2.0)
    return bpy.context.active_object


def bake_fields(obj, size, build):
    """Build a node graph with build(G) (which calls emit_rgb), bake it, return an (size,size,3) float array."""
    mat = bpy.data.materials.new("bake"); mat.use_nodes = True
    obj.data.materials.clear(); obj.data.materials.append(mat)
    g = G(mat); build(g)
    img = bpy.data.images.new("bake", size, size, float_buffer=True, alpha=False)
    img.colorspace_settings.name = 'Non-Color'
    tex = mat.node_tree.nodes.new('ShaderNodeTexImage'); tex.image = img
    mat.node_tree.nodes.active = tex
    bpy.ops.object.bake(type='EMIT')
    px = np.empty(size * size * 4, dtype=np.float32); img.pixels.foreach_get(px)
    bpy.data.images.remove(img); bpy.data.materials.remove(mat)
    return px.reshape(size, size, 4)[:, :, :3].copy()


# ---------------------------------------------------------------------------------------------- numpy helpers

def norm01(a):
    lo, hi = np.percentile(a, 0.5), np.percentile(a, 99.5)
    return np.clip((a - lo) / max(hi - lo, 1e-6), 0.0, 1.0)

def smooth(a, e0, e1):
    t = np.clip((a - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)

def blur(a, r):
    """Wrap-around box blur (three passes approximate a Gaussian); keeps tiling."""
    out = a.astype(np.float32)
    for _ in range(3):
        for ax in (0, 1):
            c = np.cumsum(np.concatenate([out.take(range(-r - 1, 0), axis=ax), out, out.take(range(0, r), axis=ax)], axis=ax), axis=ax)
            n = out.shape[ax]
            hi = c.take(range(2 * r + 1, 2 * r + 1 + n), axis=ax); lo = c.take(range(0, n), axis=ax)
            out = (hi - lo) / (2 * r + 1)
    return out

def normal_from_height(h, strength):
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * 0.5
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * 0.5   # rows run bottom-up (Blender pixel order) = +V
    n = np.stack([-dx * strength, -dy * strength, np.ones_like(h)], axis=-1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return n * 0.5 + 0.5

def cavity_ao(h, radii=(3, 12, 40), weights=(0.5, 0.35, 0.25), strength=2.2):
    ao = np.ones_like(h)
    for r, w in zip(radii, weights):
        ao -= np.clip(blur(h, r) - h, 0.0, None) * w * strength
    return np.clip(ao, 0.35, 1.0)

def save(arr, path, srgb, fmt='PNG', quality=95):
    hgt, wid = arr.shape[:2]
    ch = arr.shape[2] if arr.ndim == 3 else 1
    rgba = np.ones((hgt, wid, 4), dtype=np.float32)
    if ch == 1: rgba[:, :, 0:3] = arr[:, :, None] if arr.ndim == 2 else arr
    else: rgba[:, :, :ch] = arr
    img = bpy.data.images.new(os.path.basename(path), wid, hgt, alpha=(ch == 4), float_buffer=False)
    img.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'
    img.pixels.foreach_set(np.clip(rgba, 0, 1).ravel())
    img.filepath_raw = path; img.file_format = fmt
    sc = bpy.context.scene
    sc.render.image_settings.file_format = fmt
    sc.render.image_settings.color_mode = 'RGBA' if ch == 4 else 'RGB'
    sc.render.image_settings.color_depth = '8'
    if fmt == 'JPEG': sc.render.image_settings.quality = quality
    img.save_render(path, scene=sc)
    bpy.data.images.remove(img)
    print("  wrote", path, f"{wid}x{hgt}")

def to_srgb(lin):
    return np.where(lin <= 0.0031308, lin * 12.92, 1.055 * np.power(np.clip(lin, 0, None), 1 / 2.4) - 0.055)


# ---------------------------------------------------------------------------------------------- the sets

def stone(obj, size, out):
    print("Cit_Stone")
    def a(g):
        tone = g.noise(2.2, 2.2, detail=8, rough=0.55, seed=1)
        grain = g.noise(70, 70, detail=3, rough=0.6, seed=2)
        pores = g.voronoi(60, 60, "F1", seed=3)
        g.emit_rgb(tone, grain, pores)
    def b(g):
        warp = g.noise(4, 4, detail=4, rough=0.5, seed=4)
        cracks = g.voronoi(3.2, 3.2, 'DISTANCE_TO_EDGE', seed=5, warp=warp, warp_amt=0.9)
        mottle = g.voronoi(14, 14, 'F1', seed=6, rand=0.9)
        wear = g.noise(1.6, 1.6, detail=6, rough=0.6, seed=7)
        g.emit_rgb(cracks, mottle, wear)
    A = bake_fields(obj, size, a); B = bake_fields(obj, size, b)
    tone, grain, pores = norm01(A[..., 0]), norm01(A[..., 1]), A[..., 2]
    cracks_d, mottle, wear = B[..., 0], norm01(B[..., 1]), norm01(B[..., 2])
    pore = (1.0 - smooth(pores, 0.05, 0.13)) * smooth(grain, 0.35, 0.7)   # small dark pits, unevenly spread
    crack = (1.0 - smooth(cracks_d, 0.0, 0.007)) * smooth(wear, 0.62, 0.8) * 0.8   # sparse hairlines, only in parts
    height = 0.55 + (tone - 0.5) * 0.18 + (grain - 0.5) * 0.16 + (mottle - 0.5) * 0.08 - pore * 0.30 - crack * 0.18
    # Colour: cool dark stone with restrained tonal drift, faint warm/cool mottling, pits and cracks darker.
    base = np.array([0.105, 0.108, 0.115])
    lum = 1.0 + (tone - 0.5) * 0.34 + (grain - 0.5) * 0.16 - pore * 0.38 - crack * 0.28
    hue = (mottle - 0.5)[..., None] * np.array([0.012, 0.004, -0.010])
    col = np.clip(base[None, None, :] * lum[..., None] + hue, 0.0, 1.0)
    rough = 0.62 + (grain - 0.5) * 0.10 + pore * 0.25 + crack * 0.2 - smooth(wear, 0.55, 0.9) * 0.22   # foot-worn sheen
    ao = cavity_ao(height)
    col *= (0.75 + 0.25 * ao)[..., None]
    save(to_srgb(col), f"{out}/Cit_Stone_Color.jpg", True, 'JPEG')
    save(normal_from_height(height, 7.0 * size / 4096.0), f"{out}/Cit_Stone_Normal.jpg", False, 'JPEG', 97)
    save(np.stack([ao, 1.0 - np.clip(rough, 0.05, 0.95), np.clip(height, 0, 1), np.zeros_like(ao)], -1), f"{out}/Cit_Stone_Mask.png", False)


def iron(obj, size, out):
    print("Cit_Iron")
    def a(g):
        tone = g.noise(3, 3, detail=7, rough=0.6, seed=11)
        scr_u = g.noise(260, 3.5, detail=2, rough=0.4, seed=12)      # long fine scratches along U
        pits = g.voronoi(50, 50, "F1", seed=13)
        g.emit_rgb(tone, scr_u, pits)
    def b(g):
        oxide = g.noise(2.4, 2.4, detail=8, rough=0.62, seed=14)
        fine = g.noise(90, 90, detail=3, rough=0.55, seed=15)
        scr_v = g.noise(5, 190, detail=2, rough=0.4, seed=16)         # a second, sparser direction
        g.emit_rgb(oxide, fine, scr_v)
    A = bake_fields(obj, size, a); B = bake_fields(obj, size, b)
    tone, scr_u, pits = norm01(A[..., 0]), A[..., 1], A[..., 2]
    oxide, fine, scr_v = norm01(B[..., 0]), norm01(B[..., 1]), B[..., 2]
    scratch = np.maximum(smooth(norm01(scr_u), 0.90, 0.97) * smooth(tone, 0.3, 0.8),
                         smooth(norm01(scr_v), 0.95, 0.99) * 0.4)
    pit = (1.0 - smooth(pits, 0.04, 0.12)) * smooth(fine, 0.4, 0.75)
    ox = smooth(oxide + (fine - 0.5) * 0.5, 0.15, 0.95) * 0.9        # mill scale / dull oxide (not rust-orange), worn through in places
    height = 0.6 + (fine - 0.5) * 0.06 - pit * 0.25 - scratch * 0.08 + ox * 0.05
    metal = np.clip(1.0 - ox * 0.75, 0.0, 1.0)
    base_m = np.array([0.24, 0.25, 0.27])        # metal albedo (linear) - dark, cold steel
    base_o = np.array([0.075, 0.074, 0.074])     # mill scale (dielectric), cold grey-black
    lum = 1.0 + (tone - 0.5) * 0.22 + (fine - 0.5) * 0.08 - pit * 0.4
    col = (base_m[None, None] * (1 - ox)[..., None] + base_o[None, None] * ox[..., None]) * lum[..., None]
    col = col + scratch[..., None] * np.array([0.12, 0.12, 0.125]) * (1 - ox)[..., None]
    rough = 0.42 + (fine - 0.5) * 0.10 + (tone - 0.5) * 0.08 - scratch * 0.18 + ox * 0.38 + pit * 0.2
    ao = cavity_ao(height, strength=1.6)
    save(to_srgb(np.clip(col, 0, 1)), f"{out}/Cit_Iron_Color.jpg", True, 'JPEG')
    save(normal_from_height(height, 5.0 * size / 4096.0), f"{out}/Cit_Iron_Normal.jpg", False, 'JPEG', 97)
    save(np.stack([ao, 1.0 - np.clip(rough, 0.08, 0.95), np.clip(height, 0, 1), metal], -1), f"{out}/Cit_Iron_Mask.png", False)


def seep(obj, size, out):
    print("Cit_Seep")
    def a(g):
        pour = g.noise(2.0, 2.0, detail=6, rough=0.55, seed=21)
        streak = g.noise(28, 1.2, detail=5, rough=0.55, seed=22)     # vertical seepage (V is up on walls)
        grime = g.noise(5, 5, detail=7, rough=0.6, seed=23)
        g.emit_rgb(pour, streak, grime)
    def b(g):
        blend = g.noise(1.5, 1.5, detail=5, rough=0.5, seed=24)
        mask = g.noise(9, 0.8, detail=3, rough=0.5, seed=25)         # where seepage runs at all
        g.emit_rgb(blend, mask, 0.0)
    A = bake_fields(obj, size, a); B = bake_fields(obj, size, b)
    pour, streak, grime = norm01(A[..., 0]), norm01(A[..., 1]), norm01(A[..., 2])
    blend, runs = norm01(B[..., 0]), norm01(B[..., 1])
    seepage = smooth(streak, 0.55, 0.95) * smooth(runs, 0.45, 0.8)
    save(np.stack([pour, seepage, smooth(grime, 0.45, 0.9), blend], -1), f"{out}/Cit_Seep.png", False)


def micro(obj, size, out):
    print("Cit_Micro")
    def a(g):
        g.emit_rgb(g.noise(40, 40, detail=4, rough=0.6, seed=31), g.voronoi(90, 90, 'F1', seed=32), g.noise(9, 9, detail=5, rough=0.5, seed=33))
    A = bake_fields(obj, size, a)
    h = norm01(A[..., 0]) * 0.5 - (1.0 - smooth(A[..., 1], 0.03, 0.12)) * 0.6 + norm01(A[..., 2]) * 0.25
    save(normal_from_height(h, 3.5 * size / 2048.0), f"{out}/Cit_Micro_Normal.png", False)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    out = os.path.abspath(args[0] if args else "Assets/Art/Textures/Citadel")
    size = int(args[1]) if len(args) > 1 else 4096
    only = args[2].split(",") if len(args) > 2 else ["stone", "iron", "seep", "micro"]
    os.makedirs(out, exist_ok=True)
    obj = setup_scene()
    if "stone" in only: stone(obj, size, out)
    if "iron" in only: iron(obj, size, out)
    if "seep" in only: seep(obj, size, out)
    if "micro" in only: micro(obj, min(size, 2048), out)


main()
