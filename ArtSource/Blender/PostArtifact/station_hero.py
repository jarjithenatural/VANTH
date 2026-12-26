"""Memory Station: bakes a set of models to one 4K set (colour, normal, packed mask) and exports it.
   blender -b --factory-startup --python station_hero.py -- <root> <set> <pixels> [preview.jpg] [look]      look: only the picture, no maps
Same method as station_bake.py (which stays as it is for the switchgear and the doors)."""
import sys, os, math, time; sys.dont_write_bytecode = True; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.stdout.reconfigure(line_buffering=True)
import bpy, bmesh, numpy as np, importlib; from mathutils import Vector
from stkit import *; import stkit, station_mats as T
a = sys.argv[sys.argv.index('--') + 1:]; ROOT, WHAT, PX = a[0], a[1], int(a[2]); PRE = a[3] if len(a) > 3 else None; LOOK = len(a) > 4; OUT = ROOT + '/Assets/PostArtifact/Station'; t0 = time.time(); fresh(); sc = bpy.context.scene
def pages(name, pic, rough):
    g = T.G(name); n = g.n.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(f'{OUT}/Textures/{pic}.png'); g.l(g.uv, n.inputs[0]); d = g.ramp(g.noise(g.pos, 18, 9, .7), .52, .80); c = g.mix(1., n.outputs[0], (.80, .775, .70, 1), 'MULTIPLY'); c = g.mix(g.math('MULTIPLY', d, .35), c, (.10, .08, .055, 1)); return g.end(c, g.math('ADD', rough, g.math('MULTIPLY', d, .3)))
P, GV, FL = T.paint, T.galv, T.flat
def bright():
    """machined steel: bare, oiled, with rust where nobody wipes"""
    g = T.G('bright'); r = g.noise(g.pos, 7, 9, .7); k = g.ramp(r, .60, .74); c = g.mix(k, g.mix(g.noise(g.pos, 40, 4), (.40, .39, .375, 1), (.55, .54, .52, 1)), g.mix(g.noise(g.pos, 34, 5), (.13, .055, .028, 1), (.27, .13, .06, 1)))
    turn = g.noise(g.scale(g.pos, (420, 3, 3)), 1., 2); return g.end(c, g.math('ADD', .22, g.math('ADD', g.math('MULTIPLY', k, .45), g.math('MULTIPLY', turn, .12))), g.math('SUBTRACT', 1., g.math('MULTIPLY', k, .75)), g.bump(turn, .0003, .5))
def slate():
    g = T.G('slate'); return g.end(g.mix(g.noise(g.pos, 12, 8), (.030, .034, .038, 1), (.070, .075, .080, 1)), g.math('ADD', .42, g.math('MULTIPLY', g.noise(g.pos, 9, 5), .2)))
def cloth(name, c0, c1, rough, f):
    """paper, card, cloth: a fine grain, darker where hands and damp were"""
    g = T.G(name); d = g.ramp(g.noise(g.pos, 9, 8, .7), .50, .82); c = g.mix(g.noise(g.pos, f, 3), (*c0, 1), (*c1, 1)); return g.end(g.mix(g.math('MULTIPLY', d, .5), c, (c0[0] * .35, c0[1] * .33, c0[2] * .3, 1)), rough, 0., g.bump(g.noise(g.pos, f, 3), .0002, .4))
def leaves():
    """the edges of many sheets: fine lines, yellowed towards the outside"""
    g = T.G('pages'); a = g.noise(g.scale(g.pos, (1400, 4, 4)), 1., 2); b = g.noise(g.scale(g.pos, (4, 4, 1400)), 1., 2); c = g.mix(g.math('MULTIPLY', a, b), (.30, .25, .16, 1), (.66, .60, .47, 1)); return g.end(g.mix(g.math('MULTIPLY', g.ramp(g.noise(g.pos, 14, 6), .5, .8), .4), c, (.22, .15, .08, 1)), .85)
ALL = dict(mach=lambda: P('mach', (.085, .135, .125), .85, .42, .012, .015, .9), machd=lambda: P('machd', (.050, .066, .066), .85, .46, .014, .012, 1.), cab=lambda: P('cab', (.185, .225, .245), .75, .40, .009, -.005, .95), dark=lambda: P('dark', (.045, .047, .05), .7, .5), frame=lambda: P('frame', (.20, .215, .21), .7, .45, .012, .0, .6), red=lambda: P('red', (.36, .032, .020), .6, .38, .010, .012, .5), yellow=lambda: P('yellow', (.50, .30, .028), .7, .45, .014, .02, .8), white=lambda: P('white', (.60, .59, .54), .3, .5, .006, .004, .4),
    beige=lambda: P('beige', (.42, .37, .27), .5, .5, .006, -.02, .8, .5), grey=lambda: P('grey', (.27, .285, .28), .7, .45, .010, .0, .8), blue=lambda: P('blue', (.080, .130, .165), .8, .42, .012, .006, .9), orange=lambda: P('orange', (.46, .145, .022), .75, .42, .013, .015, .8), green=lambda: P('green', (.105, .165, .120), .8, .44, .012, .008, .9), lift=lambda: P('lift', (.155, .185, .165), .9, .46, .012, .028, 1.), liftin=lambda: P('liftin', (.30, .31, .275), .8, .48, .010, .02, .9),
    steel=lambda: GV('steel', None, (.45, .45, .44), .32), steelw=lambda: GV('steelw', None, (.33, .33, .32), .42), galv=lambda: GV('galv'), bright=bright, slate=slate, rusty=lambda: T.rusty('rusty'), brass=lambda: FL('brass', (.50, .33, .12), .32, 1.), copper=lambda: FL('copper', (.62, .27, .14), .30, 1.), porc=lambda: FL('porc', (.52, .49, .42), .16), black=lambda: FL('black', (.018, .018, .019), .42), rubber=lambda: FL('rubber', (.022, .022, .023), .62), void=lambda: FL('void', (.004, .004, .004), .9), oil=lambda: FL('oil', (.022, .017, .010), .06),
    wood=lambda: FL('wood', (.20, .125, .065), .55), key=lambda: FL('key', (.40, .36, .28), .45), **{'in': lambda: FL('in', (.16, .165, .165), .5)}, card=lambda: cloth('card', (.23, .155, .085), (.34, .245, .145), .86, 900), sleeve=lambda: cloth('sleeve', (.36, .27, .15), (.50, .40, .25), .80, 700), sheetw=lambda: cloth('sheetw', (.50, .47, .40), (.62, .59, .52), .8, 500), pages=lambda: leaves(), tape=lambda: FL('tape', (.40, .33, .20), .35), kblack=lambda: cloth('kblack', (.020, .020, .022), (.050, .050, .052), .6, 1500), kblue=lambda: cloth('kblue', (.025, .050, .095), (.050, .085, .150), .62, 1500), kgrey=lambda: cloth('kgrey', (.13, .13, .125), (.22, .22, .21), .66, 1500), kgreen=lambda: cloth('kgreen', (.028, .070, .045), (.055, .115, .078), .62, 1500), maroon=lambda: cloth('maroon', (.085, .018, .016), (.14, .032, .026), .62, 1500), foam=lambda: FL('foam', (.52, .40, .16), .95), cork=lambda: cloth('cork', (.17, .095, .045), (.36, .22, .11), .92, 260), sheet=lambda: pages('sheet', 'Sta_Labels', .34), paper=lambda: pages('paper', 'Sta_Paper', .40))
MOD, FUN, NAME = dict(twin=('station_power', 'twin', 'Sta_Twin'), panel=('station_panel', 'panel', 'Sta_Stand'), gen=('station_gen', 'gen', 'Sta_Gen'), lift=('station_lift', 'lift', 'Sta_Lift'), work=('station_work', 'work', 'Sta_Work'), tv=('station_tv', 'tv', 'Sta_TV'))[WHAT]; src = importlib.import_module(MOD); mods = getattr(src, FUN)(); margin = 3
for k in {k for m in mods for k in m.mats}: ALL[k]().name = 'Sta_' + k
objs = []; X = 0.
for m in mods:
    o = m.build(ao=False); at = o.data.attributes.new('keep', 'INT', 'FACE'); at.data.foreach_set('value', [int(k) for k in m.K]); at = o.data.attributes.new('dens', 'FLOAT', 'FACE'); at.data.foreach_set('value', m.D); o['key'] = m.name; c = [v.co.x for v in o.data.vertices]; o.location = (X - min(c), 0, 0); X += max(c) - min(c) + .8; objs.append(o); print(m.name, tris(o), end='  ')
print('\ntotal tris', sum(tris(o) for o in objs), 'area', round(sum(p.area for o in objs for p in o.data.polygons), 1), 'm2')
def picture(path, samples=20):
    """the parts in their places, lit by two tubes"""
    where = getattr(src, 'at_' + WHAT); C = []; [setattr(o, 'hide_render', True) for o in objs]
    for o in objs:
        for m in where(o['key']): q = o.copy(); q.hide_render = False; q.matrix_world = m; sc.collection.objects.link(q); C.append(q)
    cam = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co; cam.sensor_fit = 'VERTICAL'; w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.05, .052, .055, 1)
    pl = bpy.data.meshes.new('f'); pl.from_pydata([(-9, -9, 0), (12, -9, 0), (12, 9, 0), (-9, 9, 0)], [], [(0, 1, 2, 3)]); fo = bpy.data.objects.new('f', pl); sc.collection.objects.link(fo); fm = bpy.data.materials.new('fl'); fm.use_nodes = True; fm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.12, .12, .115, 1); pl.materials.append(fm); L = []
    views = getattr(src, 'views_' + WHAT, None) or [((-1.9, -3.4, 1.75), (.1, -.2, 1.1), 50)]; lamps = getattr(src, 'lamps_' + WHAT, None) or [(-1., -2.2, 3.2), (2.2, -2.4, 3.1)]
    for p in lamps: l = bpy.data.lights.new('l', 'AREA'); l.shape = 'RECTANGLE'; l.size, l.size_y = 1.5, .14; l.energy = 75; o = bpy.data.objects.new('l', l); o.location = p; sc.collection.objects.link(o); L.append(o)
    sc.render.engine = 'CYCLES'; cy = sc.cycles; cy.samples = samples; cy.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 1100, 690; sc.view_settings.view_transform = 'AgX'; sc.render.image_settings.file_format = 'JPEG'
    for i, (p, t, f) in enumerate(views): cam.angle = math.radians(f); co.location = p; co.rotation_euler = (Vector(t) - Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = path.replace('.jpg', f'_{i}.jpg'); bpy.ops.render.render(write_still=True)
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
for o in objs:
    o.location = (0, 0, 0); K = [d.value for d in o.data.attributes['keep'].data]; far = None
    if not all(K):
        far = o.copy(); far.data = o.data.copy(); sc.collection.objects.link(far); bm = bmesh.new(); bm.from_mesh(far.data); ly = bm.faces.layers.int['keep']; bmesh.ops.delete(bm, geom=[f for f in bm.faces if not f[ly]], context='FACES'); bm.to_mesh(far.data); bm.free(); o.name = o['key'] + '_LOD0'; far.name = o['key'] + '_LOD1'
    else: o.name = o['key']
    for q in (o, far):
        if not q: continue
        d = q.data; d.name = q.name; N = [tuple(c.vector) for c in d.corner_normals]; d.uv_layers.remove(d.uv_layers['m']); d.materials.clear(); d.materials.append(bk); d.polygons.foreach_set('material_index', [0] * len(d.polygons)); c = d.color_attributes['Col']; c.data.foreach_set('color', [1., 1., .5, 0.] * len(d.loops)); d.normals_split_custom_set(N); [d.attributes.remove(d.attributes[z]) for z in ('keep', 'dens')]
        if o['key'] in STILL: lmuv(q)
        else: d.uv_layers.new(name='lm')
        out.append(q); print(q.name, tris(q), end='  ')
save(out, f'{OUT}/Models/{NAME}.fbx'); print('\ndone', round(time.time() - t0, 1), 's')
