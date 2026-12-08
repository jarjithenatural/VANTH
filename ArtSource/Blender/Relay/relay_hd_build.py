# VANTH Relay kit, HD pass: full rebuild (geometry -> materials -> bake -> export -> save).
#   Live Blender:  exec(open(r"C:\Unity\Editors\VANTH\ArtSource\Blender\Relay\relay_hd_build.py").read())
#   Headless:      blender -b ArtSource/Blender/Relay/VANTH_RelayKit_HD.blend --python ArtSource/Blender/Relay/relay_hd_build.py
# Uses the GPU (OptiX/CUDA) for Cycles baking when one is available. The 2048 px vessel bake takes a few minutes.
import bpy, os

HERE = r"C:\Unity\Editors\VANTH\ArtSource\Blender\Relay"


def run(name):
    ns = {"__name__": name}
    exec(open(os.path.join(HERE, name)).read(), ns)
    return ns


sc = bpy.context.scene
sc.render.engine = 'CYCLES'
cp = bpy.context.preferences.addons["cycles"].preferences
for t in ("OPTIX", "CUDA", "HIP", "ONEAPI"):
    try:
        cp.compute_device_type = t; cp.get_devices()
        if any(d.type == t for d in cp.devices):
            for d in cp.devices: d.use = True
            sc.cycles.device = 'GPU'
            break
    except Exception:
        pass

mat = run("relay_hd_materials.py")["build_all"]()
geo = run("relay_hd_geometry.py")
for n in ("VR_Vessel_Body", "VR_Vessel_Core", "VR_Echo_Tablet"):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
body = geo["build_vessel_body"](mat["MB_VR_Concrete"], mat["MB_VR_Iron"])
core = geo["build_vessel_core"](mat["MB_VR_Ember"])
tab = geo["build_echo_tablet"](mat["MB_VR_EchoFrame"], mat["MB_VR_EchoPanel"])
tmp = bpy.data.collections.get("VR_tmp")
if tmp and not tmp.objects: bpy.data.collections.remove(tmp)

bake = run("relay_hd_bake.py")["bake_object"]
bake(core, 512, ("emit",), 64)
bake(tab, 1024, ("base", "rough", "metal", "normal", "ao", "emit"), 96)
bake(body, 2048, ("base", "rough", "metal", "normal", "ao"), 96)

core.location = (0, 0, 2.15)                      # preview layout only; export writes every piece at the origin
tab.location = (3.0, 0, 1.6)
report = run("relay_hd_export.py")["export_all"]()
bpy.ops.wm.save_mainfile()
print("VANTH_RELAY_HD", report["models"])
