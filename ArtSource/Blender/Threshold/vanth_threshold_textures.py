"""VANTH: the Threshold's 4K surface sets, packed for URP Lit from ambientCG CC0 scans.

Run headless:  blender -b --factory-startup --python vanth_threshold_textures.py -- <ambientCG download folder>
The folder holds one unzipped folder per set (e.g. Concrete036_4K-JPG/). Writes to Assets/Threshold/Textures/4K/:
  {name}_Color.jpg   base colour, copied byte for byte (sRGB)
  {name}_Normal.jpg  OpenGL normal (Unity's convention), copied byte for byte
  {name}_Mask.png    R metallic, G ambient occlusion, B height, A smoothness (1 - roughness)
                     -> URP Lit: _MetallicGlossMap (smoothness from its alpha) and _OcclusionMap (reads G)
Ambient occlusion: the scans have none, so it is made from the height map's cavities at two scales (wrapping, so
the set stays seamless). Sources and licences: Assets/Threshold/Textures/4K/CREDITS.md.
"""
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "Outdoor"))
import vanth_outdoor_textures as base  # noqa: E402  (load, save, blur)

PROJECT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
OUT = os.path.join(PROJECT, "Assets", "Threshold", "Textures", "4K")
SETS = {  # ambientCG id -> (resolution, name in the project, how much of the broad staining to remove 0..1)
    "Concrete036": ("4K", "Thr4K_SmoothCast", 0.75),
    "Concrete029": ("4K", "Thr4K_BoardFormed", 0.45),
    "Concrete027": ("4K", "Thr4K_BoardTies", 0.45),
    "Concrete032": ("4K", "Thr4K_Weathered", 0.7),
    "Metal038": ("2K", "Thr2K_Steel", 0.0),
}


def save_jpg(path, rgba, w, h):
    import bpy
    img = bpy.data.images.new(os.path.basename(path), w, h, alpha=False, float_buffer=False)
    img.colorspace_settings.name = "Non-Color"   # values are the scan's sRGB codes, written back unchanged
    img.pixels.foreach_set(np.ascontiguousarray(rgba, dtype=np.float32).ravel())
    img.filepath_raw = path
    img.file_format = "JPEG"
    bpy.context.scene.render.image_settings.quality = 95
    img.save(quality=95) if "quality" in img.save.__doc__ else img.save()
    bpy.data.images.remove(img)


def pack(src_dir, acg_id, res, name, flatten=0.0):
    f = lambda k: os.path.join(src_dir, f"{acg_id}_{res}-JPG", f"{acg_id}_{res}-JPG_{k}.jpg")
    rough, w, h = base.load(f("Roughness"))
    height = base.load(f("Displacement"))[0][..., 0]
    metal = base.load(f("Metalness"))[0][..., 0] if os.path.exists(f("Metalness")) else np.zeros_like(height)
    s = w / 4096.0
    d1 = height - base.blur(height, max(2, int(6 * s)))
    d2 = height - base.blur(height, max(4, int(28 * s)))
    ao = np.clip(1.0 + d1 * 2.2 + d2 * 1.4, 0.4, 1.0)
    mask = np.stack([metal, ao, height, 1.0 - rough[..., 0]], axis=-1)
    base.save(os.path.join(OUT, f"{name}_Mask.png"), mask, w, h)
    # colour: the broad stains (metre scale) are flattened toward the mean; pores and fine texture stay. At 4 m a
    # tile, full-strength scan staining reads as camouflage rather than concrete.
    if flatten > 0:
        c, _, _ = base.load(f("Color"))
        rgb = c[..., :3]
        broad = np.stack([base.blur(rgb[..., i], max(8, int(96 * s))) for i in range(3)], axis=-1)
        mean = rgb.reshape(-1, 3).mean(axis=0)
        rgb = np.clip(rgb - (broad - mean) * flatten, 0.0, 1.0)
        save_jpg(os.path.join(OUT, f"{name}_Color.jpg"), np.concatenate([rgb, np.ones_like(rgb[..., :1])], axis=-1), w, h)
    keys = (("NormalGL", "Normal"),) if flatten > 0 else (("Color", "Color"), ("NormalGL", "Normal"))
    for k, suffix in keys:
        with open(f(k), "rb") as a, open(os.path.join(OUT, f"{name}_{suffix}.jpg"), "wb") as b:
            b.write(a.read())
    return f"{name}: {w}x{h}, smoothness {float((1 - rough[..., 0]).mean()):.2f} mean, ao {float(ao.mean()):.2f} mean"


def main(src_dir):
    os.makedirs(OUT, exist_ok=True)
    for acg_id, (res, name, flatten) in SETS.items():
        print("[thr4k]", pack(src_dir, acg_id, res, name, flatten), flush=True)


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    main(argv[0] if argv else os.path.join(PROJECT, "..", "acg"))
