"""Messaging device and the hand that carries it: look, bake, export.
   blender -b --factory-startup --python messenger_build.py -- <root> <device|hand|both> <pixels> [preview.jpg] [look]"""
import sys, os, math, time; sys.dont_write_bytecode = True; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.stdout.reconfigure(line_buffering=True)
import bpy, numpy as np; from mathutils import Vector as V, Matrix
from stkit_path import *
a = sys.argv[sys.argv.index('--') + 1:]; ROOT, WHAT, PX = a[0], a[1], int(a[2]); PRE = a[3] if len(a) > 3 else None; LOOK = len(a) > 4; OUT = ROOT + '/Assets/Messenger'; t0 = time.time(); fresh(); sc = bpy.context.scene
import messenger_device as D, messenger_mats as M, messenger_hand as H
def tick(s): print(s, round(time.time() - t0, 1), 's')
for d in ('Models', 'Textures'): os.makedirs(f'{OUT}/{d}', exist_ok=True)
pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', d.type == 'OPTIX') for d in pr.devices]; sc.render.engine = 'CYCLES'; cy = sc.cycles; cy.device = 'GPU'; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
dev, hand = [], None
if WHAT != 'hand' or LOOK:
    mods = D.device()
    for k in {k for m in mods for k in m.mats}: M.MATS[k]('Sta_' + k)
    for m in mods: o = m.build(ao=False); o['key'] = m.name; o.location = V(D.SPOT[m.name]) * .001; dev.append(o); print(m.name, tris(o), end='  ')
    tick('\ndevice')
if WHAT != 'device': high, hand = H.build(); print('hand', tris(high), '->', tris(hand)); tick('hand')


def picture(path, samples=40):
    s = D.SCREEN; me = bpy.data.meshes.new('scr'); x, z, ww, hh = [q * .001 for q in s]; y = D.GLASS * .001; me.from_pydata([(x - ww / 2, y, z - hh / 2), (x + ww / 2, y, z - hh / 2), (x + ww / 2, y, z + hh / 2), (x - ww / 2, y, z + hh / 2)], [], [(0, 1, 2, 3)]); so = bpy.data.objects.new('scr', me); sc.collection.objects.link(so)
    m = bpy.data.materials.new('scr'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.003, .006, .004, 1); b.inputs['Roughness'].default_value = .08; b.inputs['Emission Color'].default_value = (.02, .16, .04, 1); b.inputs['Emission Strength'].default_value = .12; me.materials.append(m); L = [so]
    for i, t in enumerate(['NICO', 'Noah? its Nico', '', '', '1 Nico?', '2 who is this', '3 hello?']):
        c = bpy.data.curves.new('t', 'FONT'); c.body = t; c.size = .0062; o = bpy.data.objects.new('t', c); o.location = (x - ww / 2 + .003, y - .0002, z + hh / 2 - .009 - i * .0078); o.rotation_euler = (math.pi / 2, 0, 0); e = bpy.data.materials.new('e'); e.use_nodes = True; q = e.node_tree.nodes['Principled BSDF']; q.inputs['Emission Color'].default_value = (.10, 1, .22, 1); q.inputs['Emission Strength'].default_value = 1.6; c.materials.append(e); sc.collection.objects.link(o); L.append(o)
    cam = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co; cam.sensor_fit = 'VERTICAL'; cam.clip_start = .005; w.node_tree.nodes['Background'].inputs[0].default_value = (.045, .05, .055, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1.
    for p, e, z in (((-.35, -.5, .75), 5., .30), ((.6, -.35, .55), 3., .22), ((.1, .8, .5), 4., .3)): l = bpy.data.lights.new('l', 'AREA'); l.size = z; l.energy = e; o = bpy.data.objects.new('l', l); o.location = p; o.rotation_euler = (-V(p)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o); L.append(o)
    cy.samples = samples; cy.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 900, 1000; sc.view_settings.view_transform = 'AgX'; sc.render.image_settings.file_format = 'JPEG'
    for i, (p, t, f) in enumerate(H.VIEWS if hand else [((0, -.36, .03), (0, 0, .004), 28), ((-.19, -.25, .13), (0, 0, .008), 27)]): cam.angle = math.radians(f); co.location = p; co.rotation_euler = (V(t) - V(p)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = path.replace('.jpg', f'_{i}.jpg'); bpy.ops.render.render(write_still=True)
    for o in L + [co]: bpy.data.objects.remove(o)
if LOOK:
    if hand: hand.hide_render = True; high.hide_render = False
    picture(PRE); tick('look'); sys.exit()


def srgb(x): x = np.clip(x, 0, 1); return np.where(x <= .0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - .055)
def bake(objs, name, px, source=None):
    """one atlas for objs; colour, normal, mask (metal, occlusion, -, smoothness). source: the fine model the maps are taken from"""
    margin = 4; bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.data.uv_layers.new(name='atlas'); o.data.uv_layers.active = o.data.uv_layers['atlas']; o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(66 if source else 50), island_margin=0, area_weight=0, correct_aspect=True, scale_to_bounds=False); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=margin / px, rotate_method='AXIS_ALIGNED', shape_method='CONCAVE' if source else 'AABB'); bpy.ops.object.mode_set(mode='OBJECT'); tick('unwrapped')
    im = bpy.data.images.new('b', px, px, float_buffer=True, alpha=False); im.colorspace_settings.name = 'Non-Color'; used = {s.material for o in objs + ([source] if source else []) for s in o.material_slots}
    for m in used: n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    for o in objs:
        for l in o.data.uv_layers: l.active_render = l.name == ('m' if 'm' in o.data.uv_layers else 'atlas')
    b = sc.render.bake; b.margin = margin + 3; b.margin_type = 'EXTEND'; b.use_clear = True; b.normal_space = 'TANGENT'; cy.use_denoising = False
    if source: b.use_selected_to_active = True; b.cage_extrusion = .0022; b.max_ray_distance = .005; source.select_set(True)
    else:
        C = []
        bpy.ops.object.select_all(action='DESELECT')
        for i, o in enumerate(objs): q = o.copy(); q.data = o.data.copy(); q.location = (i * .3, 0, 0); sc.collection.objects.link(q); q.select_set(True); C.append(q); o.hide_render = True
        bpy.context.view_layer.objects.active = C[0]; bpy.ops.object.join()
    def grab(): q = np.empty(px * px * 4, np.float32); im.pixels.foreach_get(q); return q.reshape(px, px, 4)[::-1, :, :3].copy()
    def emit(sock):
        back = []
        for m in used:
            t = m.node_tree; p = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); out = next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL'); e = t.nodes.new('ShaderNodeEmission'); i = p.inputs[sock]
            if i.is_linked: t.links.new(i.links[0].from_socket, e.inputs[0])
            else: v = i.default_value; e.inputs[0].default_value = tuple(v) if hasattr(v, '__len__') else (v, v, v, 1)
            t.links.new(e.outputs[0], out.inputs[0]); back.append((t, p, out, e))
        bpy.ops.object.bake(type='EMIT'); r = grab()
        for t, p, out, e in back: t.links.new(p.outputs[0], out.inputs[0]); t.nodes.remove(e)
        return r
    w.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1); cy.samples = 12; col = emit('Base Color'); rough = emit('Roughness')[..., 0]; metal = emit('Metallic')[..., 0]; cy.samples = 16; bpy.ops.object.bake(type='NORMAL'); nrm = grab(); tick('colour, normal'); w.light_settings.distance = .012; cy.samples = 32; bpy.ops.object.bake(type='AO'); ao = grab()[..., 0]; tick('occlusion')
    def store(n, d, alpha=False): q = np.ones((px, px, 4), np.float32); q[..., :d.shape[2]] = np.clip(d, 0, 1); i = bpy.data.images.new(n, px, px, alpha=alpha); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED' if alpha else 'NONE'; i.pixels.foreach_set(q[::-1].ravel()); i.filepath_raw = f'{OUT}/Textures/{n}.png'; i.file_format = 'PNG'; i.save()
    store(name + '_Color', srgb(col)); store(name + '_Normal', nrm); store(name + '_Mask', np.dstack([metal, np.clip(ao * 1.05, 0, 1), np.full_like(ao, .5), 1 - rough]), True)
    if source: b.use_selected_to_active = False
    else: bpy.data.objects.remove(bpy.context.view_layer.objects.active)
    k = bpy.data.materials.new(name)
    for o in objs:
        o.hide_render = False; d = o.data; d.name = o.name; N = [tuple(c.vector) for c in d.corner_normals]
        for l in [l.name for l in d.uv_layers if l.name != 'atlas']: d.uv_layers.remove(d.uv_layers[l])
        d.materials.clear(); d.materials.append(k); d.polygons.foreach_set('material_index', [0] * len(d.polygons)); d.normals_split_custom_set(N)
        for z in [z.name for z in d.color_attributes] + ['chart']:
            if z in d.attributes: d.attributes.remove(d.attributes[z])
def icon(path):
    """the small sign in the slot: the front view, white on nothing"""
    cam = bpy.data.cameras.new('i'); co = bpy.data.objects.new('i', cam); sc.collection.objects.link(co); sc.camera = co; cam.type = 'ORTHO'; cam.ortho_scale = .176; co.location = (0, -.5, .016); co.rotation_euler = (math.pi / 2, 0, 0); m = bpy.data.materials.new('w'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.8, .8, .8, 1); b.inputs['Roughness'].default_value = 1.
    keep = [(o, [s.material for s in o.material_slots]) for o in dev]; [setattr(s, 'material', None if False else m) for o in dev for s in o.material_slots if s.material.name not in ('Sta_void', 'Sta_bezel')]; l = bpy.data.lights.new('l', 'SUN'); l.energy = 3.2; lo = bpy.data.objects.new('l', l); lo.rotation_euler = (math.radians(58), 0, math.radians(-25)); sc.collection.objects.link(lo); sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = sc.render.resolution_y = 128; cy.samples = 64; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    for o, k in keep: [setattr(s, 'material', q) for s, q in zip(o.material_slots, k)]
    sc.render.film_transparent = False; [bpy.data.objects.remove(o) for o in (co, lo)]
if PRE: picture(PRE); tick('picture')
if dev: icon(f'{OUT}/Textures/Msg_Icon.png')
if dev: bake(dev, 'Msg_Device', PX); [setattr(o, 'location', (0, 0, 0)) for o in dev]; save(dev, f'{OUT}/Models/Msg_Device.fbx'); tick('device done')
if hand: high.hide_render = False; hand.hide_render = False; bake([hand], 'Msg_Hand', PX, high); H.press(hand); bpy.data.objects.remove(high); save([hand], f'{OUT}/Models/Msg_Hand.fbx'); tick('hand done')
