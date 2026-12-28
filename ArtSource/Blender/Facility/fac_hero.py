"""Research facility: bakes a set of models to one 4K set (colour, normal, packed mask) and exports it. The centrifuges' method (station_hero.py, which
stays as it is), with this building's own cleaner materials.
   blender -b --factory-startup --python fac_hero.py -- <root> <set> <pixels> [preview.jpg] [look]      look: only the picture, no maps
   ... -- <root> <set> <pixels> export      only the models again, with the maps that are there (same places in the picture)"""
import sys, os, math, time; sys.dont_write_bytecode = True; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.stdout.reconfigure(line_buffering=True)
from fkit import *; import bmesh, importlib, station_mats as T
WHAT, PX = ARG[1], int(ARG[2]); ONLY = len(ARG) > 3 and ARG[3] == 'export'; PRE = ARG[3] if len(ARG) > 3 and not ONLY else None; LOOK = len(ARG) > 4; t0 = time.time(); fresh(); sc = bpy.context.scene; CC = ROOT + '/Blender Graphics/cc0_facility/'
def pages():
    g = T.G('sheet'); n = g.n.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(f'{OUT}/Textures/Fac_Labels.png'); g.l(g.uv, n.inputs[0]); d = g.ramp(g.noise(g.pos, 18, 9, .7), .55, .85); c = g.mix(1., n.outputs[0], (.80, .79, .74, 1), 'MULTIPLY'); return g.end(g.mix(g.math('MULTIPLY', d, .22), c, (.12, .10, .07, 1)), g.math('ADD', .38, g.math('MULTIPLY', d, .3)))
def coat(name, col, rough=.40, wear=.35, hands=.5):
    """powder coated steel that is cleaned every week: thin chips on edges only, a grey film where hands go, drips that dried"""
    g = T.G(name); v = g.noise(g.pos, .9, 4); c = g.mix(g.ramp(v, .3, .7), [x * .92 for x in col] + [1], [min(1, x * 1.05) for x in col] + [1])
    e = g.math('MULTIPLY', g.ramp(g.edge(.006), .03, .16), g.ramp(g.noise(g.pos, 21, 6, .72), .60 - wear * .25, .66 - wear * .2)); film = g.ramp(g.noise(g.pos, 5, 8, .66), .52, .80)
    run = g.math('MULTIPLY', g.ramp(g.noise(g.scale(g.pos, (16, 16, .55)), 1., 7, .62), .60, .74), g.ramp(g.noise(g.pos, 1.3, 3), .45, .62))
    c = g.mix(g.math('MULTIPLY', film, hands * .30), c, [x * .52 for x in col] + [1]); c = g.mix(g.math('MULTIPLY', run, .30), c, (.12, .105, .08, 1))
    sc_ = g.math('MULTIPLY', g.ramp(g.noise(g.scale(g.pos, (2, 90, 90), (.4, .3, .6)), 1., 3), .73, .78), .30); c = g.mix(sc_, c, [min(1, x * 1.25 + .03) for x in col] + [1]); c = g.mix(e, c, (.20, .195, .19, 1))
    low = g.math('MULTIPLY', g.ramp(g.math('ADD', g.sep.outputs[2], g.math('MULTIPLY', v, -.22)), .10, -.10), .55); c = g.mix(low, c, (.055, .050, .042, 1))
    r = g.math('ADD', rough - .05, g.math('MULTIPLY', g.noise(g.pos, 6, 7), .12)); r = g.math('ADD', r, g.math('MULTIPLY', film, .14)); r = g.math('ADD', r, g.math('MULTIPLY', run, .12), 0, True)
    return g.end(c, r, g.math('MULTIPLY', e, .6), g.bump(g.math('SUBTRACT', g.math('MULTIPLY', g.noise(g.pos, 210, 2), .10), e), .0006, .7))
def epoxy():
    """black bench top: dense, satin, with rings of wet glass, thin scratches, pale dried drops, paler where people work"""
    g = T.G('epoxy'); a = g.noise(g.pos, 1.7, 7, .6); c = g.mix(g.noise(g.pos, 300, 2), (.016, .0165, .017, 1), (.026, .0265, .027, 1)); c = g.mix(g.math('MULTIPLY', g.ramp(a, .42, .72), .55), c, (.046, .046, .045, 1)); r = g.math('ADD', .30, g.math('MULTIPLY', a, .16)); marks = 0.
    for sc_, off, w in ((2.6, 0., .010), (3.9, 7.3, .006)):
        vo = g.n.new('ShaderNodeTexVoronoi'); vo.voronoi_dimensions = '2D'; vm = g.n.new('ShaderNodeVectorMath'); vm.operation = 'ADD'; vm.inputs[1].default_value = (off, off * .7, 0); g.l(g.pos, vm.inputs[0]); g.l(vm.outputs[0], vo.inputs['Vector']); vo.inputs['Scale'].default_value = sc_; d = g.math('DIVIDE', vo.outputs['Distance'], sc_); keep = g.ramp(g.ch(vo.outputs['Color'], 0), .70, .72); rad = g.math('ADD', .030, g.math('MULTIPLY', g.ch(vo.outputs['Color'], 1), .022))
        rg = g.math('MULTIPLY', g.ramp(g.math('ABSOLUTE', g.math('SUBTRACT', d, rad)), w * .30, w * .08), g.math('MULTIPLY', keep, g.ramp(g.noise(g.pos, 22, 4), .40, .62))); marks = g.math('MAXIMUM', marks, rg)
    drop = g.ramp(g.noise(g.pos, 46, 3, .4), .70, .74); s1 = g.ramp(g.noise(g.scale(g.pos, (3, 160, 1), (0, 0, .5)), 1., 3), .74, .79); s2 = g.ramp(g.noise(g.scale(g.pos, (150, 4, 1), (0, 0, .3)), 1., 3), .75, .80)
    c = g.mix(g.math('MULTIPLY', marks, .45), c, (.13, .125, .11, 1)); c = g.mix(g.math('MULTIPLY', drop, .22), c, (.12, .118, .11, 1)); c = g.mix(g.math('MULTIPLY', g.math('MAXIMUM', s1, s2), .28), c, (.10, .10, .10, 1))
    r = g.math('ADD', r, g.math('MULTIPLY', g.math('MAXIMUM', marks, drop), .25)); r = g.math('ADD', r, g.math('MULTIPLY', g.math('MAXIMUM', s1, s2), .16), 0, True); return g.end(c, r, 0., g.bump(g.math('SUBTRACT', g.math('MULTIPLY', g.noise(g.pos, 260, 2), .12), g.math('MAXIMUM', s1, s2)), .0003, .6))
def stainless(name, tone=.52, rough=.26, along='x'):
    """brushed stainless steel: the scan's own colour and roughness (ambientCG Metal009), fingerprints and wiped film on top"""
    g = T.G(name); k = {'x': (4, 420, 420), 'z': (420, 420, 4)}[along]; b = g.noise(g.scale(g.pos, k), 1., 3); film = g.ramp(g.noise(g.pos, 4.5, 8, .64), .48, .80); c = g.mix(b, [tone * .90] * 2 + [tone * .885, 1], [tone * 1.08] * 2 + [tone * 1.065, 1]); c = g.mix(g.math('MULTIPLY', film, .35), c, (tone * .62, tone * .60, tone * .55, 1))
    pr = g.math('MULTIPLY', g.ramp(g.noise(g.pos, 34, 4), .60, .72), .5); r = g.math('ADD', rough, g.math('MULTIPLY', b, .10)); r = g.math('ADD', r, g.math('MULTIPLY', film, .16)); r = g.math('ADD', r, g.math('MULTIPLY', pr, .10), 0, True); return g.end(c, r, 1., g.bump(b, .00025, .45))
def liner():
    """the inside of a fume cupboard: pale resin board, yellowed and spotted low down, streaks where something ran"""
    g = T.G('liner'); z = g.sep.outputs[2]; v = g.noise(g.pos, 2.1, 6); c = g.mix(v, (.50, .505, .47, 1), (.62, .62, .58, 1)); low = g.math('MULTIPLY', g.ramp(g.math('ADD', z, g.math('MULTIPLY', v, -.5)), 1.35, .70), g.ramp(g.noise(g.pos, 7, 8, .7), .44, .74)); c = g.mix(g.math('MULTIPLY', low, .55), c, (.34, .24, .10, 1))
    run = g.math('MULTIPLY', g.ramp(g.noise(g.scale(g.pos, (13, 13, .4)), 1., 7, .6), .60, .72), g.ramp(g.noise(g.pos, 1.1, 2), .42, .6)); c = g.mix(g.math('MULTIPLY', run, .35), c, (.26, .20, .11, 1)); sp = g.ramp(g.noise(g.pos, 60, 3), .72, .76); c = g.mix(g.math('MULTIPLY', sp, g.math('MULTIPLY', low, .8)), c, (.14, .08, .04, 1))
    return g.end(c, g.math('ADD', .34, g.math('MULTIPLY', low, .25)), 0.)
def plain(name, col, rough=.4, metal=0., var=.16):
    g = T.G(name); n = g.noise(g.pos, 9, 7, .62); c = g.mix(g.ramp(n, .3, .75), [*col, 1], [x * (1 - var * 1.6) for x in col] + [1]); d = g.ramp(g.noise(g.pos, 40, 5), .60, .78); return g.end(c, g.math('ADD', rough, g.math('ADD', g.math('MULTIPLY', n, .10), g.math('MULTIPLY', d, .12))), metal, g.bump(g.noise(g.pos, 320, 2), .0002, .3))
def amber():
    """brown glass with something in it: dark in the middle, honey at the edges, always glossy"""
    g = T.G('amber'); lw = g.n.new('ShaderNodeLayerWeight'); n = g.noise(g.pos, 6, 3); c = g.mix(g.ramp(g.sep.outputs[2], .16, .20), (.050, .016, .004, 1), (.115, .042, .010, 1)); return g.end(g.mix(g.math('MULTIPLY', n, .5), c, (.028, .009, .003, 1)), .075, 0.)
ALL = dict(shellw=lambda: coat('shellw', (.52, .53, .50), .38, .35, .55), cabg=lambda: coat('cabg', (.165, .192, .190), .40, .45, .5), teal=lambda: coat('teal', (.030, .075, .088), .42, .4, .4), slate=lambda: coat('slate', (.040, .044, .047), .45, .3, .4), dark=lambda: coat('dark', (.026, .027, .028), .5, .5, .3), grey=lambda: coat('grey', (.30, .31, .30), .42, .4, .5), door=lambda: coat('door', (.22, .27, .275), .38, .6, .7), cylg=lambda: coat('cylg', (.145, .15, .15), .42, .95, .5), cylb=lambda: coat('cylb', (.020, .020, .021), .40, .9, .4), cylw=lambda: coat('cylw', (.42, .42, .40), .42, .9, .5), safe=lambda: coat('safe', (.018, .125, .062), .36, .5, .4), yellow=lambda: coat('yellow', (.52, .32, .030), .40, .5, .4), bluelid=lambda: coat('bluelid', (.030, .095, .20), .44, .3, .4),
    epoxy=epoxy, liner=liner, steel=lambda: stainless('steel'), steelz=lambda: stainless('steelz', .50, .28, 'z'), alu=lambda: stainless('alu', .58, .34), chrome=lambda: plain('chrome', (.60, .60, .59), .12, 1., .06), cast=lambda: plain('cast', (.30, .30, .295), .42, 1.), brass=lambda: plain('brass', (.52, .36, .14), .26, 1.), galvf=lambda: T.galv('galvf', None, (.56, .575, .58), .32), amber=amber,
    plast=lambda: plain('plast', (.56, .555, .51), .34), hdpe=lambda: plain('hdpe', (.60, .60, .565), .42, 0., .08), lam=lambda: plain('lam', (.30, .31, .305), .38), black=lambda: plain('black', (.018, .018, .019), .40), rubber=lambda: plain('rubber', (.024, .024, .025), .62), seat=lambda: plain('seat', (.020, .021, .022), .48), void=lambda: T.flat('void', (.004, .004, .004), .9), pgreen=lambda: plain('pgreen', (.022, .19, .055), .32), pyellow=lambda: plain('pyellow', (.62, .38, .025), .32), pred=lambda: plain('pred', (.42, .022, .016), .32), pblue=lambda: plain('pblue', (.030, .115, .30), .32), pgrey=lambda: plain('pgrey', (.30, .30, .295), .34), wood=lambda: T.flat('wood', (.30, .19, .10), .5), chain=lambda: plain('chain', (.42, .42, .41), .34, 1.), sheet=pages)
import fac_sets as src
NAME = 'Fac_' + WHAT.capitalize(); mods = getattr(src, WHAT)(); margin = 3
for k in {k for m in mods for k in m.mats}: ALL[k]().name = 'Sta_' + k
objs = []; X = 0.
for m in mods:
    o = m.build(ao=False); at = o.data.attributes.new('keep', 'INT', 'FACE'); at.data.foreach_set('value', [int(k) for k in m.K]); at = o.data.attributes.new('dens', 'FLOAT', 'FACE'); at.data.foreach_set('value', m.D); o['key'] = m.name; c = [v.co.x for v in o.data.vertices]; o.location = (X - min(c), 0, 0); X += max(c) - min(c) + .8; objs.append(o); print(m.name, tris(o), end='  ')
print('\ntotal tris', sum(tris(o) for o in objs), 'area', round(sum(p.area for o in objs for p in o.data.polygons), 1), 'm2')
def picture(path, samples=24):
    """the parts in their places, lit by two tubes"""
    where = getattr(src, 'at_' + WHAT); C = []; [setattr(o, 'hide_render', True) for o in objs]
    for o in objs:
        for m in where(o['key']): q = o.copy(); q.hide_render = False; q.matrix_world = m; sc.collection.objects.link(q); C.append(q)
    cam = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co; cam.sensor_fit = 'VERTICAL'; w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.16, .165, .17, 1)
    pl = bpy.data.meshes.new('f'); pl.from_pydata([(-9, -9, 0), (12, -9, 0), (12, 9, 0), (-9, 9, 0)], [], [(0, 1, 2, 3)]); fo = bpy.data.objects.new('f', pl); sc.collection.objects.link(fo); fm = bpy.data.materials.new('fl'); fm.use_nodes = True; fm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.12, .12, .115, 1); pl.materials.append(fm); L = []
    for p in getattr(src, 'lamps_' + WHAT, None) or [(-1., -2.2, 3.2), (2.2, -2.4, 3.1)]: l = bpy.data.lights.new('l', 'AREA'); l.shape = 'RECTANGLE'; l.size, l.size_y = 1.5, .3; l.energy = 90; o = bpy.data.objects.new('l', l); o.location = p; sc.collection.objects.link(o); L.append(o)
    cy.samples = samples; cy.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 1100, 690; sc.view_settings.view_transform = 'AgX'; sc.render.image_settings.file_format = 'JPEG'
    for i, (p, t, f) in enumerate(getattr(src, 'views_' + WHAT)): cam.angle = math.radians(f); co.location = p; co.rotation_euler = (Vector(t) - Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = path.replace('.jpg', f'_{i}.jpg'); bpy.ops.render.render(write_still=True)
    for o in C + L + [co, fo]: bpy.data.objects.remove(o)
    [setattr(o, 'hide_render', False) for o in objs]; w.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', d.type == 'OPTIX') for d in pr.devices]; sc.render.engine = 'CYCLES'; cy = sc.cycles; cy.device = 'GPU'
if LOOK: picture(PRE); print('look', round(time.time() - t0, 1), 's'); sys.exit()
# ---- one atlas
for o in objs: o.data.uv_layers.new(name='atlas'); o.data.uv_layers.active = o.data.uv_layers['atlas']; o.data.uv_layers['atlas'].active_render = False; o.data.uv_layers['m'].active_render = True
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(50), island_margin=0, area_weight=0, correct_aspect=True, scale_to_bounds=False); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
for o in objs:
    u = o.data.uv_layers['atlas'].data; D = o.data.attributes['dens'].data; up = {}; G = {}
    def find(v):
        while up.get(v, v) != v: v = up[v]
        return v
    for p in o.data.polygons:
        if D[p.index].value != 1:
            for v in p.vertices[1:]: up[find(v)] = find(p.vertices[0])
    for p in o.data.polygons:
        if D[p.index].value != 1: G.setdefault(find(p.vertices[0]), []).append(p.index)
    for F in G.values():      # a whole piece grows around its own middle
        L = [l for f in F for l in o.data.polygons[f].loop_indices]; c = sum((u[l].uv for l in L), Vector((0, 0))) / len(L); k = D[F[0]].value; [setattr(u[l], 'uv', c + (u[l].uv - c) * k) for l in L]
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=margin / PX, rotate_method='AXIS_ALIGNED', shape_method='AABB'); bpy.ops.object.mode_set(mode='OBJECT'); ar = 0
for o in objs:
    u = np.empty(len(o.data.loops) * 2, np.float32); o.data.uv_layers['atlas'].data.foreach_get('uv', u); u = u.reshape(-1, 2)
    for p in o.data.polygons: q = u[p.loop_start:p.loop_start + p.loop_total]; x, y = q[:, 0], q[:, 1]; ar += abs(np.dot(x, np.roll(y, -1)) - np.dot(y, np.roll(x, -1))) / 2
print('filled', round(ar, 3), 'pixels per metre', round(PX * math.sqrt(ar / sum(p.area for o in objs for p in o.data.polygons))), round(time.time() - t0, 1), 's')
if not ONLY:
    # ---- bake: all parts as one mesh. One by one, every part costs a whole 4K picture per pass
    bpy.ops.object.select_all(action='DESELECT'); C = []
    for o in objs: q = o.copy(); q.data = o.data.copy(); sc.collection.objects.link(q); q.select_set(True); C.append(q); o.hide_render = True
    bpy.context.view_layer.objects.active = C[0]; bpy.ops.object.join(); one = bpy.context.view_layer.objects.active; one.data.uv_layers.active = one.data.uv_layers['atlas']; one.data.uv_layers['m'].active_render = True
    cy.use_denoising = False; w = bpy.data.worlds.new('w'); sc.world = w; sc.render.bake.margin = margin + 2; sc.render.bake.margin_type = 'EXTEND'; sc.render.bake.use_clear = True; im = bpy.data.images.new('b', PX, PX, float_buffer=True, alpha=False); im.colorspace_settings.name = 'Non-Color'; used = {s.material for o in objs for s in o.material_slots}
    for m in used: n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; n.name = 'bake'; m.node_tree.nodes.active = n
    def grab(): b = np.empty(PX * PX * 4, np.float32); im.pixels.foreach_get(b); return b.reshape(PX, PX, 4)[::-1, :, :3].copy()
    def emit(sock):
        back = []
        for m in used:
            t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); out = next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL'); e = t.nodes.new('ShaderNodeEmission'); i = b.inputs[sock]
            if i.is_linked: t.links.new(i.links[0].from_socket, e.inputs[0])
            else: v = i.default_value; e.inputs[0].default_value = tuple(v) if hasattr(v, '__len__') else (v, v, v, 1)
            t.links.new(e.outputs[0], out.inputs[0]); back.append((t, b, out, e))
        bpy.ops.object.bake(type='EMIT'); r = grab()
        for t, b, out, e in back: t.links.new(b.outputs[0], out.inputs[0]); t.nodes.remove(e)
        return r
    cy.samples = 8; col = emit('Base Color'); print('colour', round(time.time() - t0, 1), 's'); rough = emit('Roughness')[..., 0]; metal = emit('Metallic')[..., 0]; cy.samples = 8; sc.render.bake.normal_space = 'TANGENT'; bpy.ops.object.bake(type='NORMAL'); nrm = grab(); print('normal', round(time.time() - t0, 1), 's'); w.light_settings.distance = .35; cy.samples = 24; bpy.ops.object.bake(type='AO'); ao = grab()[..., 0]; print('baked', round(time.time() - t0, 1), 's')
    def srgb(x): x = np.clip(x, 0, 1); return np.where(x <= .0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - .055)
    def store(name, d, alpha=False):
        b = np.ones((PX, PX, 4), np.float32); b[..., :d.shape[2]] = np.clip(d, 0, 1); i = bpy.data.images.new(name, PX, PX, alpha=alpha); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED' if alpha else 'NONE'; i.pixels.foreach_set(b[::-1].ravel()); i.filepath_raw = f'{OUT}/Textures/{name}.png'; i.file_format = 'PNG'; i.save()
    store(NAME + '_Color', srgb(col)); store(NAME + '_Normal', nrm); store(NAME + '_Mask', np.dstack([metal, np.clip(ao * 1.06, 0, 1) ** 1.15, np.full_like(ao, .5), 1 - rough]), True)
    bpy.data.objects.remove(one); [setattr(o, 'hide_render', False) for o in objs]
if PRE: picture(PRE)
# ---- export: one material, one uv set, a far version made of the flagged polygons
bk = bpy.data.materials.new(NAME); out = []; STILL = getattr(src, 'STILL', ())
def noedge(o, thin=.0046):
    """a plate screwed onto a door: its edge is thinner than a pixel and glitters as a dotted line. The door behind it is whole, so the edge can go"""
    bm = bmesh.new(); bm.from_mesh(o.data); k = lambda v: (round(v.co.x, 4), round(v.co.y, 4), round(v.co.z, 4)); par = {}; G = {}; gone = []
    def f(a):
        par.setdefault(a, a)
        while par[a] != a: a = par[a]
        return a
    for p in bm.faces: [par.__setitem__(f(k(v)), f(k(p.verts[0]))) for v in p.verts[1:]]
    for p in bm.faces: G.setdefault(f(k(p.verts[0])), []).append(p)
    for F in G.values():
        top = max(F, key=lambda p: p.calc_area()); n = top.normal.copy(); h = [v.co.dot(n) for p in F for v in p.verts]
        if len(F) > 1 and max(h) - min(h) <= thin and top.calc_area() > .002: gone += [p for p in F if p.normal.dot(n) < .9]
    N = len(gone); bmesh.ops.delete(bm, geom=gone, context='FACES'); bm.to_mesh(o.data); bm.free(); print(o.name, N, 'edge faces less')
for o in objs:
    if o['key'] == 'Lab_Door': noedge(o)
    o.location = (0, 0, 0); K = [d.value for d in o.data.attributes['keep'].data]; far = None
    if not all(K):
        far = o.copy(); far.data = o.data.copy(); sc.collection.objects.link(far); bm = bmesh.new(); bm.from_mesh(far.data); ly = bm.faces.layers.int['keep']; bmesh.ops.delete(bm, geom=[f for f in bm.faces if not f[ly]], context='FACES'); bm.to_mesh(far.data); bm.free(); o.name = o['key'] + '_LOD0'; far.name = o['key'] + '_LOD1'
    else: o.name = o['key']
    for q in (o, far):
        if not q: continue
        d = q.data; d.name = q.name; N = [tuple(c.vector) for c in d.corner_normals]; d.uv_layers.remove(d.uv_layers['m']); d.materials.clear(); d.materials.append(bk); d.polygons.foreach_set('material_index', [0] * len(d.polygons)); c = d.color_attributes['Col']; c.data.foreach_set('color', [1., 1., .5, 0.] * len(d.loops)); d.normals_split_custom_set(N); [d.attributes.remove(d.attributes[z]) for z in ('keep', 'dens')]
        if o['key'] in STILL: print(lmown(q), end=' ')
        else: d.uv_layers.new(name='lm')
        out.append(q); print(q.name, tris(q), end='  ')
save(out, f'{OUT}/Models/{NAME}.fbx'); print('\ndone', round(time.time() - t0, 1), 's')
