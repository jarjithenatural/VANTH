# VANTH Relay kit, HD pass: procedural surface materials (Cycles) that are baked to PBR textures for Unity.
# Every material exposes its channels through named nodes so the baker can read them one at a time:
#   CH_base (colour), CH_rough (float), CH_metal (float), CH_emit (colour), and the Principled BSDF's
#   normal input carries the bump (baked as a tangent-space normal map, OpenGL / +Y like Unity).
# Coordinates are object space in metres, so detail is the same physical size on every face.
import bpy, math

GLYPHS = r"C:\Unity\Editors\VANTH\ArtSource\Blender\Relay\Source\VR_EchoGlyphs.png"


class G:
    """Tiny node-graph builder."""
    def __init__(self, mat):
        mat.use_nodes = True
        self.t = mat.node_tree
        self.t.nodes.clear()
        self.n, self.l = self.t.nodes, self.t.links
        self.x = 0
        tc = self.node("ShaderNodeTexCoord")
        self.obj = tc.outputs["Object"]
        self.nrm = tc.outputs["Normal"]

    def node(self, kind, **props):
        nd = self.n.new(kind)
        nd.location = (self.x, 0); self.x += 40
        for k, v in props.items(): setattr(nd, k, v)
        return nd

    def link(self, a, b): self.l.new(a, b)

    def val(self, sock_or_val, target):
        if isinstance(sock_or_val, (int, float)): target.default_value = sock_or_val
        elif isinstance(sock_or_val, tuple): target.default_value = sock_or_val
        else: self.link(sock_or_val, target)

    def mapping(self, scale=(1, 1, 1), vec=None):
        m = self.node("ShaderNodeMapping")
        self.link(vec or self.obj, m.inputs["Vector"])
        m.inputs["Scale"].default_value = scale
        return m.outputs["Vector"]

    def noise(self, scale, detail=6, rough=0.55, vec=None, dist=0.0, dims='3D'):
        nd = self.node("ShaderNodeTexNoise", noise_dimensions=dims)
        if vec is not None: self.link(vec, nd.inputs["Vector"])
        else: self.link(self.obj, nd.inputs["Vector"])
        nd.inputs["Scale"].default_value = scale
        nd.inputs["Detail"].default_value = detail
        nd.inputs["Roughness"].default_value = rough
        nd.inputs["Distortion"].default_value = dist
        return nd.outputs["Fac"]

    def voronoi(self, scale, feature='F1', vec=None, rand=1.0):
        nd = self.node("ShaderNodeTexVoronoi", feature=feature)
        self.link(vec or self.obj, nd.inputs["Vector"])
        nd.inputs["Scale"].default_value = scale
        nd.inputs["Randomness"].default_value = rand
        return nd.outputs["Distance"]

    def wave(self, scale, axis='Z', dist=2.0, detail=3.0, vec=None):
        nd = self.node("ShaderNodeTexWave", wave_type='BANDS', bands_direction=axis)
        self.link(vec or self.obj, nd.inputs["Vector"])
        nd.inputs["Scale"].default_value = scale
        nd.inputs["Distortion"].default_value = dist
        nd.inputs["Detail"].default_value = detail
        return nd.outputs["Fac"]

    def ramp(self, fac, stops):
        """stops: [(pos, (r,g,b)) or (pos, v)] -> colour output (use .r via math for floats)."""
        nd = self.node("ShaderNodeValToRGB")
        self.link(fac, nd.inputs["Fac"])
        el = nd.color_ramp.elements
        while len(el) > len(stops): el.remove(el[-1])
        while len(el) < len(stops): el.new(0.5)
        for e, (p, c) in zip(el, stops):
            e.position = p
            if isinstance(c, (int, float)): c = (c, c, c)
            e.color = (*c, 1)
        return nd.outputs["Color"]

    def math(self, op, a, b=0.0, clamp=False):
        nd = self.node("ShaderNodeMath", operation=op, use_clamp=clamp)
        self.val(a, nd.inputs[0]); self.val(b, nd.inputs[1])
        return nd.outputs[0]

    def smooth(self, x, e0, e1):
        nd = self.node("ShaderNodeMapRange", interpolation_type='SMOOTHSTEP')
        self.link(x, nd.inputs["Value"])
        nd.inputs["From Min"].default_value = e0; nd.inputs["From Max"].default_value = e1
        return nd.outputs["Result"]

    def mix(self, fac, a, b, blend='MIX'):
        nd = self.node("ShaderNodeMix", data_type='RGBA', blend_type=blend, clamp_result=True)
        self.val(fac, nd.inputs[0]); self.val(a, nd.inputs[6]); self.val(b, nd.inputs[7])
        return nd.outputs[2]

    def mixf(self, fac, a, b):
        nd = self.node("ShaderNodeMix", data_type='FLOAT')
        self.val(fac, nd.inputs[0]); self.val(a, nd.inputs[2]); self.val(b, nd.inputs[3])
        return nd.outputs[0]

    def ao(self, dist, samples=16, inside=False):
        nd = self.node("ShaderNodeAmbientOcclusion", samples=samples, inside=inside)
        nd.inputs["Distance"].default_value = dist
        return nd.outputs["AO"]

    def edge(self, radius, lo=0.02, hi=0.25):
        """0 on flat faces, 1 on convex edges (Bevel-node normal vs true normal)."""
        bv = self.node("ShaderNodeBevel", samples=8)
        bv.inputs["Radius"].default_value = radius
        geo = self.node("ShaderNodeNewGeometry")
        d = self.node("ShaderNodeVectorMath", operation='DOT_PRODUCT')
        self.link(bv.outputs["Normal"], d.inputs[0]); self.link(geo.outputs["Normal"], d.inputs[1])
        return self.smooth(self.math('SUBTRACT', 1.0, d.outputs["Value"]), lo, hi)

    def channel(self, name, sock, is_color):
        """Park a channel on a named reroute-like node so the baker can find it."""
        nd = self.node("ShaderNodeMix", data_type='RGBA' if is_color else 'FLOAT')
        nd.name = nd.label = name
        if is_color:
            nd.inputs[0].default_value = 0.0; self.val(sock, nd.inputs[6])
            return nd.outputs[2]
        nd.inputs[0].default_value = 0.0; self.val(sock, nd.inputs[2])
        return nd.outputs[0]

    def finish(self, base, rough, metal, height, bump_strength, bump_dist, emit=None, emit_strength=0.0, emit_tint=None):
        p = self.node("ShaderNodeBsdfPrincipled")
        out = self.node("ShaderNodeOutputMaterial")
        self.link(self.channel("CH_base", base, True), p.inputs["Base Color"])
        self.link(self.channel("CH_rough", rough, False), p.inputs["Roughness"])
        self.link(self.channel("CH_metal", metal, False), p.inputs["Metallic"])
        e = self.channel("CH_emit", emit if emit is not None else (0, 0, 0, 1), True)
        if emit_tint is not None:
            e = self.mix(1.0, e, emit_tint, 'MULTIPLY')
        self.link(e, p.inputs["Emission Color"])
        p.inputs["Emission Strength"].default_value = emit_strength
        bump = self.node("ShaderNodeBump")
        bump.inputs["Strength"].default_value = bump_strength
        bump.inputs["Distance"].default_value = bump_dist
        self.link(height, bump.inputs["Height"])
        self.link(bump.outputs["Normal"], p.inputs["Normal"])
        self.link(p.outputs["BSDF"], out.inputs["Surface"])
        return p


def material(name):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    return m, G(m)


# ------------------------------------------------------------------------------------------------ concrete
def concrete():
    """Board-formed, weathered brutalist concrete: tonal blotches, aggregate, rain streaks, formwork lines,
    pits, hairline cracks, grime in recesses and pale chipped edges."""
    m, g = material("MB_VR_Concrete")
    big = g.noise(0.9, 8, 0.6)
    mid = g.noise(6.0, 6, 0.55)
    fine = g.noise(80.0, 2, 0.5)
    tone = g.ramp(g.math('ADD', g.math('MULTIPLY', big, 0.7), g.math('MULTIPLY', mid, 0.3)),
                  [(0.30, (0.25, 0.25, 0.245)), (0.55, (0.34, 0.338, 0.33)), (0.78, (0.42, 0.415, 0.405))])
    # aggregate: small dark and light stones exposed in the surface
    agg = g.voronoi(70.0)
    stones = g.smooth(agg, 0.16, 0.08)                                 # 1 inside small cells
    stones = g.math('MULTIPLY', stones, g.smooth(g.noise(25.0, 2), 0.5, 0.62))
    col = g.mix(g.math('MULTIPLY', stones, 0.45), tone, (0.25, 0.25, 0.24, 1))
    col = g.mix(g.math('MULTIPLY', g.smooth(fine, 0.45, 0.75), 0.18), col, (0.62, 0.61, 0.59, 1))
    # formwork: 0.3 m boards (horizontal bands) and tie holes every 0.6 m
    boards = g.wave(1.0 / 0.30 * 1.0, 'Z', 1.5, 2.0, g.mapping((1, 1, 1)))
    board_tone = g.smooth(boards, 0.2, 0.8)
    col = g.mix(g.math('MULTIPLY', board_tone, 0.035), col, (0.2, 0.2, 0.195, 1))
    # rain streaks: noise stretched vertically, darker and slightly warm, stronger lower down
    streak = g.noise(1.0, 5, 0.6, g.mapping((14.0, 14.0, 0.7)))
    streak = g.smooth(streak, 0.52, 0.72)
    col = g.mix(g.math('MULTIPLY', streak, 0.5), col, (0.22, 0.215, 0.2, 1))
    # grime in recesses (ambient occlusion), and moss-dark dirt patches
    occl = g.ao(0.35, 24)
    grime = g.math('MULTIPLY', g.smooth(occl, 0.95, 0.45), g.smooth(g.noise(4.0, 6), 0.35, 0.65))
    col = g.mix(g.math('MULTIPLY', grime, 0.85), col, (0.12, 0.12, 0.105, 1))
    # chipped pale edges
    edge = g.edge(0.03, 0.04, 0.3)
    chips = g.math('MULTIPLY', edge, g.smooth(g.noise(18.0, 4, 0.6), 0.45, 0.6))
    col = g.mix(g.math('MULTIPLY', chips, 0.7), col, (0.52, 0.51, 0.49, 1))
    rough = g.math('ADD', 0.84, g.math('MULTIPLY', g.math('SUBTRACT', mid, 0.5), 0.12))
    rough = g.mixf(g.math('MULTIPLY', streak, 0.6), rough, 0.72)          # streaks read slightly damp
    rough = g.mixf(grime, rough, 0.95)
    # height: pores, pits, cracks, board seams, chips
    pores = g.math('MULTIPLY', fine, 0.15)
    pits = g.math('MULTIPLY', g.smooth(g.voronoi(35.0), 0.07, 0.02), -0.6)
    crack_d = g.voronoi(3.5, 'DISTANCE_TO_EDGE', g.mapping((1, 1, 1), None))
    cracks = g.math('MULTIPLY', g.smooth(crack_d, 0.012, 0.0), g.smooth(g.noise(2.0, 4), 0.64, 0.74))
    cracks = g.math('MULTIPLY', cracks, -1.2)
    seams = g.math('MULTIPLY', g.smooth(boards, 0.03, 0.0), -0.12)
    chip_h = g.math('MULTIPLY', chips, -0.8)
    h = g.math('ADD', g.math('ADD', pores, pits), g.math('ADD', g.math('ADD', cracks, seams), chip_h))
    h = g.math('ADD', h, g.math('MULTIPLY', mid, 0.25))
    col = g.mix(g.math('MULTIPLY', g.smooth(crack_d, 0.008, 0.0), g.smooth(g.noise(2.0, 4), 0.64, 0.74)), col, (0.1, 0.1, 0.095, 1))
    zc = g.node("ShaderNodeSeparateXYZ"); g.link(g.obj, zc.inputs[0])
    ground = g.math('MULTIPLY', g.smooth(zc.outputs["Z"], 0.7, 0.0), g.smooth(g.noise(3.0, 5), 0.3, 0.7))
    col = g.mix(g.math('MULTIPLY', ground, 0.55), col, (0.13, 0.125, 0.11, 1))
    g.finish(col, rough, 0.0, h, 0.55, 0.012)
    return m


# ------------------------------------------------------------------------------------------------ iron
def iron():
    """Old wrought iron: blackened metal, rust blooms that gather in crevices and run down, polished edges."""
    m, g = material("MB_VR_Iron")
    n1 = g.noise(5.0, 8, 0.6)
    n2 = g.noise(22.0, 6, 0.6)
    occl = g.ao(0.15, 16)
    rust_mask = g.math('ADD', g.math('MULTIPLY', n1, 0.7), g.math('MULTIPLY', n2, 0.3))
    rust_mask = g.math('ADD', rust_mask, g.math('MULTIPLY', g.math('SUBTRACT', 1.0, occl), 0.5))
    rust = g.smooth(rust_mask, 0.52, 0.66)
    edge = g.edge(0.008, 0.05, 0.3)
    rust = g.math('MULTIPLY', rust, g.math('SUBTRACT', 1.0, g.math('MULTIPLY', edge, 0.8)), True)
    metal_col = g.ramp(n2, [(0.3, (0.07, 0.07, 0.075)), (0.7, (0.13, 0.128, 0.125))])
    metal_col = g.mix(g.math('MULTIPLY', edge, 0.8), metal_col, (0.42, 0.41, 0.4, 1))
    rust_col = g.ramp(g.noise(40.0, 4), [(0.3, (0.16, 0.06, 0.025)), (0.55, (0.32, 0.13, 0.045)), (0.8, (0.46, 0.22, 0.08))])
    col = g.mix(rust, metal_col, rust_col)
    metal = g.math('SUBTRACT', 1.0, rust)
    rough = g.mixf(rust, g.math('SUBTRACT', 0.5, g.math('MULTIPLY', edge, 0.22)), 0.88)
    flakes = g.math('MULTIPLY', g.smooth(g.voronoi(90.0), 0.0, 0.2), rust)
    hammer = g.math('MULTIPLY', g.voronoi(30.0), 0.25)
    h = g.math('ADD', g.math('MULTIPLY', flakes, 0.6), hammer)
    g.finish(col, rough, metal, h, 0.45, 0.004)
    return m


# ------------------------------------------------------------------------------------------------ ember crystal
def ember():
    """The vessel's crystal. Baked as an emission map that Unity multiplies by the vessel's live colour:
    bright fracture veins and a hot heart inside a darker, clouded body."""
    m, g = material("MB_VR_Ember")
    veins = g.voronoi(9.0, 'DISTANCE_TO_EDGE', g.mapping((1, 1, 0.45)))
    veins = g.smooth(veins, 0.05, 0.0)
    cloud = g.noise(7.0, 6, 0.6)
    z = g.node("ShaderNodeSeparateXYZ"); g.link(g.obj, z.inputs[0])
    heart = g.math('SUBTRACT', 1.0, g.math('ABSOLUTE', g.math('SUBTRACT', z.outputs["Z"], 0.62)), True)
    v = g.math('ADD', g.math('MULTIPLY', cloud, 0.45), g.math('MULTIPLY', veins, 0.55))
    v = g.math('ADD', v, g.math('MULTIPLY', g.smooth(heart, 0.4, 1.0), 0.3))
    emit = g.ramp(v, [(0.25, (0.42, 0.3, 0.2)), (0.6, (0.82, 0.7, 0.55)), (0.95, (1.0, 0.97, 0.9))])
    g.finish((0.05, 0.03, 0.02, 1), 0.15, 0.0, g.math('MULTIPLY', veins, 0.3), 0.2, 0.002,
             emit=emit, emit_strength=8.0, emit_tint=(1.0, 0.42, 0.12, 1))
    return m


# ------------------------------------------------------------------------------------------------ echo
def echo_frame():
    """Dark, worn basalt: fine mineral speckle, polished where hands have touched it, paler worn arrises."""
    m, g = material("MB_VR_EchoFrame")
    n = g.noise(12.0, 8, 0.6)
    speck = g.smooth(g.voronoi(260.0), 0.12, 0.05)
    col = g.ramp(n, [(0.3, (0.05, 0.052, 0.058)), (0.7, (0.1, 0.104, 0.112))])
    col = g.mix(g.math('MULTIPLY', speck, 0.6), col, (0.3, 0.31, 0.33, 1))
    edge = g.edge(0.006, 0.05, 0.3)
    col = g.mix(g.math('MULTIPLY', edge, 0.5), col, (0.26, 0.26, 0.27, 1))
    occl = g.ao(0.08, 16)
    col = g.mix(g.smooth(occl, 0.9, 0.4), col, (0.025, 0.025, 0.028, 1))
    rough = g.mixf(g.smooth(g.noise(3.0, 4), 0.4, 0.7), 0.32, 0.62)
    h = g.math('ADD', g.math('MULTIPLY', n, 0.3), g.math('MULTIPLY', speck, 0.2))
    g.finish(col, rough, 0.0, h, 0.3, 0.002)
    return m


def echo_panel():
    """The inscribed face: the same dark stone with the glyphs cut into it, glowing cold from inside the cuts."""
    m, g = material("MB_VR_EchoPanel")
    img = bpy.data.images.load(GLYPHS, check_existing=True)
    img.colorspace_settings.name = 'Non-Color'
    pw, ph = 0.384, 0.784
    sep = g.node("ShaderNodeSeparateXYZ"); g.link(g.obj, sep.inputs[0])
    sn = g.node("ShaderNodeSeparateXYZ"); g.link(g.nrm, sn.inputs[0])
    sgn = g.math('SIGN', sn.outputs["Y"])
    u = g.math('SUBTRACT', 0.5, g.math('MULTIPLY', g.math('DIVIDE', sep.outputs["X"], pw), sgn))
    v = g.math('ADD', 0.5, g.math('DIVIDE', sep.outputs["Z"], ph))
    uv = g.node("ShaderNodeCombineXYZ"); g.link(u, uv.inputs[0]); g.link(v, uv.inputs[1])
    tex = g.node("ShaderNodeTexImage", image=img, interpolation='Cubic', extension='CLIP')
    g.link(uv.outputs[0], tex.inputs["Vector"])
    face = g.smooth(g.math('ABSOLUTE', sn.outputs["Y"]), 0.8, 0.95)          # glyphs only on the broad faces
    lum = g.math('MULTIPLY', tex.outputs["Color"], face)
    cut = g.smooth(lum, 0.45, 0.75)                                         # the carved strokes
    halo = g.smooth(lum, 0.17, 0.5)                                         # soft glow spilling round them
    n = g.noise(12.0, 8, 0.6)
    col = g.ramp(n, [(0.3, (0.035, 0.037, 0.042)), (0.7, (0.07, 0.072, 0.08))])
    col = g.mix(cut, col, (0.55, 0.68, 0.85, 1))
    e = g.math('ADD', g.math('MULTIPLY', cut, 1.0), g.math('MULTIPLY', halo, 0.22))
    e = g.math('ADD', e, 0.035)
    emit = g.mix(e, (0, 0, 0, 1), (0.62, 0.78, 1.0, 1))
    rough = g.mixf(cut, 0.3, 0.8)
    h = g.math('SUBTRACT', g.math('MULTIPLY', n, 0.2), g.math('MULTIPLY', cut, 1.0))
    g.finish(col, rough, 0.0, h, 0.6, 0.004, emit=emit, emit_strength=3.0)
    return m


def build_all():
    return {"MB_VR_Concrete": concrete(), "MB_VR_Iron": iron(), "MB_VR_Ember": ember(),
            "MB_VR_EchoFrame": echo_frame(), "MB_VR_EchoPanel": echo_panel()}
