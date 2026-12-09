"""
VANTH - outdoor world, 4K surface maps.

Run in Blender (live through the MCP add-on, or headless):
    blender -b --factory-startup --python ArtSource/Blender/Outdoor/vanth_outdoor_textures.py -- <ambientCG folder>

1. Packs five scanned CC0 concrete sets from ambientCG (4K JPG; Concrete028, 017, 030, 046, 044A) into what the
   outdoor shader reads: the colour as it is, the OpenGL normal as it is, and one mask map per set
   (R = ambient occlusion, G = smoothness = 1 - roughness, B = height, A = 1). Sets without an AO map get one
   made from their height (cavities darken).
2. Bakes one tileable 4K "weathering" map, procedurally (4D noise wrapped round a torus, so it tiles exactly):
   R = broad tonal variation between pours, G = run-off streaks (long vertical stains), B = grime and lichen-dark
   patches, A = the blend field the shader uses to break up the scans' repetition.

Everything is written to Assets/Art/Textures/Outdoor.
"""
import math
import os
import sys

import bpy
import numpy as np

PROJECT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
OUT = os.path.join(PROJECT, "Assets", "Art", "Textures", "Outdoor")
SETS = {  # ambientCG id -> name in the project
    "Concrete028": "Out_BoardFormed",
    "Concrete017": "Out_DarkSmooth",
    "Concrete030": "Out_CastSmooth",
    "Concrete046": "Out_Pale",
    "Concrete044A": "Out_Formwork",
}


def load(path):
    img = bpy.data.images.load(path, check_existing=False)
    img.colorspace_settings.name = "Non-Color"
    w, h = img.size
    px = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    bpy.data.images.remove(img)
    return px.reshape(h, w, 4), w, h


def save(path, rgba, w, h):
    img = bpy.data.images.new(os.path.basename(path), w, h, alpha=True, float_buffer=False)
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(np.ascontiguousarray(rgba, dtype=np.float32).ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def blur(a, r):
    """Box blur (wrapping), r pixels, separable, via cumulative sums."""
    for axis in (0, 1):
        pad = np.concatenate([a.take(range(-r, 0), axis=axis), a, a.take(range(0, r + 1), axis=axis)], axis=axis)
        c = np.cumsum(pad, axis=axis, dtype=np.float64)
        n = a.shape[axis]
        hi = c.take(range(2 * r + 1, 2 * r + 1 + n), axis=axis)
        lo = c.take(range(0, n), axis=axis)
        a = ((hi - lo) / (2 * r + 1)).astype(np.float32)
    return a


def pack(src_dir, acg_id, name):
    f = lambda k: os.path.join(src_dir, acg_id, f"{acg_id}_4K-JPG_{k}.jpg")
    rough, w, h = load(f("Roughness"))
    disp, _, _ = load(f("Displacement"))
    height = disp[..., 0]
    if os.path.exists(f("AmbientOcclusion")):
        ao = load(f("AmbientOcclusion"))[0][..., 0]
        made = False
    else:
        # cavities: how far below the local average the surface sits, at two scales
        d1 = height - blur(height, 6)
        d2 = height - blur(height, 28)
        ao = np.clip(1.0 + d1 * 2.2 + d2 * 1.4, 0.35, 1.0)
        made = True
    mask = np.stack([ao, 1.0 - rough[..., 0], height, np.ones_like(height)], axis=-1)
    save(os.path.join(OUT, f"{name}_Mask.png"), mask, w, h)
    # colour and normal are used as they are (copied byte for byte)
    for k, suffix in (("Color", "Color"), ("NormalGL", "Normal")):
        with open(f(k), "rb") as a, open(os.path.join(OUT, f"{name}_{suffix}.jpg"), "wb") as b:
            b.write(a.read())
    return {"name": name, "size": [w, h], "ao_made": made}


def periodic_noise(size, freq, seed, octaves=5, stretch=(1.0, 1.0)):
    """Tileable fractal noise: Blender's 4D noise sampled on a torus (u, v -> two circles)."""
    # Build with a shader-free approach: sample bpy's mathutils.noise on a coarse grid, then upsample.
    from mathutils import noise, Vector
    g = max(64, min(384, int(freq * max(stretch) * 40)))
    u = np.linspace(0, 2 * math.pi, g, endpoint=False)
    out = np.zeros((g, g), dtype=np.float32)
    amp, f, total = 1.0, freq, 0.0
    for o in range(octaves):
        R1, R2 = f * stretch[0] / (2 * math.pi), f * stretch[1] / (2 * math.pi)
        for j in range(g):
            cv, sv = math.cos(u[j]) * R2, math.sin(u[j]) * R2
            row = out[j]
            for i in range(g):
                row[i] += amp * noise.noise(Vector((math.cos(u[i]) * R1 + seed * 7.1, math.sin(u[i]) * R1, cv + o * 13.3, )), noise_basis="PERLIN_NEW") * 0.5 \
                    + amp * noise.noise(Vector((cv, sv + seed * 3.7, math.sin(u[i]) * R1 + o * 5.1)), noise_basis="PERLIN_NEW") * 0.5
        total += amp
        amp *= 0.5
        f *= 2.0
    out /= total
    # upsample (bilinear, wrapping) to the full size
    xs = np.arange(size) * g / size
    x0 = np.floor(xs).astype(int) % g
    x1 = (x0 + 1) % g
    t = (xs - np.floor(xs)).astype(np.float32)
    rows = out[:, x0] * (1 - t) + out[:, x1] * t
    full = rows[x0, :] * (1 - t)[:, None] + rows[x1, :] * t[:, None]
    return full


def weathering(size=4096):
    rng = np.random.default_rng(380)
    norm = lambda a: (a - a.min()) / max(1e-6, a.max() - a.min())
    pours = norm(periodic_noise(size, 3, 1, octaves=4))                                  # broad pour-to-pour tone
    streak_base = norm(periodic_noise(size, 4, 2, octaves=4, stretch=(9.0, 0.6)))      # long vertical stains
    streaks = np.clip((streak_base - 0.52) * 3.2, 0, 1) ** 1.4
    # streaks fade downward from where they start: a slow vertical ramp, varied per column
    # (a smooth, tileable cosine - 3 cycles per tile - whose phase drifts per column, so no seam lines up)
    phase = pours[size // 7, :][None, :] * 2.0
    ramp = 0.5 + 0.5 * np.cos(2 * math.pi * (3.0 * np.arange(size)[:, None] / size + phase))
    streaks *= (0.55 + 0.45 * ramp).astype(np.float32)
    grime = np.clip((norm(periodic_noise(size, 6, 3, octaves=5)) - 0.55) * 2.6, 0, 1) ** 1.6
    grain = rng.random((size, size), dtype=np.float32)
    blend = norm(periodic_noise(size, 5, 4, octaves=3)) * 0.9 + blur(grain, 2) * 0.1
    rgba = np.stack([pours, streaks, grime, blend], axis=-1)
    save(os.path.join(OUT, "Out_Weathering.png"), rgba, size, size)
    return {"weathering": size}


def tile_fbm(size, period, octaves, seed, ridged=False, gain=0.5):
    """Tileable fractal gradient (Perlin) noise evaluated at full resolution: quintic fade, wrapping lattice of
    random unit gradients, each octave shifted by a random phase so no lattice lines up."""
    rng = np.random.default_rng(seed)
    c = np.arange(size, dtype=np.float32) / size
    out = np.zeros((size, size), dtype=np.float32)
    amp, tot = 1.0, 0.0
    fade = lambda t: t * t * t * (t * (t * 6 - 15) + 10)
    for o in range(octaves):
        P = int(period * 2 ** o)
        ang = rng.random((P, P), dtype=np.float32) * np.float32(2 * math.pi)
        gx, gy = np.cos(ang), np.sin(ang)
        ox, oy = rng.random(2) * P
        fx, fy = (c * P + ox) % P, (c * P + oy) % P
        x0, y0 = np.floor(fx).astype(int), np.floor(fy).astype(int)
        tx, ty = (fx - x0).astype(np.float32), (fy - y0).astype(np.float32)
        x1, y1 = (x0 + 1) % P, (y0 + 1) % P
        TX, TY = tx[None, :], ty[:, None]
        def corner(yi, xi, dx, dy):
            return gx[yi][:, xi] * (TX - dx) + gy[yi][:, xi] * (TY - dy)
        n00, n10 = corner(y0, x0, 0, 0), corner(y0, x1, 1, 0)
        n01, n11 = corner(y1, x0, 0, 1), corner(y1, x1, 1, 1)
        u, v = fade(TX), fade(TY)
        n = (n00 * (1 - u) + n10 * u) * (1 - v) + (n01 * (1 - u) + n11 * u) * v
        n = n * 1.4
        if ridged:
            n = 1.0 - np.abs(n) * 2.0
        out += amp * n
        tot += amp
        amp *= gain
    return out / tot


def clouds(sheet=2048, puff=1024):
    """Cloud textures for the outdoor sky (replacing the 512 / 256 procedural ones on the outdoor cloud materials).
    Out_CloudSheet: tileable; R broad billowing coverage, G fine detail used to erode the edges.
    Out_CloudPuffs: one cumulus mass for the billboards; R density (flat base, billowing crown), G detail."""
    norm = lambda a: (a - a.min()) / max(1e-6, a.max() - a.min())
    broad = norm(tile_fbm(sheet, 4, 7, 11))
    billow = norm(tile_fbm(sheet, 6, 6, 12, ridged=True))
    cover = norm(broad * 0.7 + billow * 0.3)
    detail = norm(tile_fbm(sheet, 24, 4, 13, ridged=True))
    one = np.ones_like(cover)
    save(os.path.join(OUT, "Out_CloudSheet.png"), np.stack([cover, detail, cover, one], axis=-1), sheet, sheet)

    y, x = np.mgrid[0:puff, 0:puff].astype(np.float32) / puff          # row 0 = bottom in Blender's pixel order
    n1 = norm(tile_fbm(puff, 4, 6, 21))
    n2 = norm(tile_fbm(puff, 10, 4, 22, ridged=True))
    d = np.zeros_like(x)
    rng = np.random.default_rng(7)
    for _ in range(11):                                               # a crown of overlapping lobes on a flat base
        cx, cy, r = rng.uniform(0.24, 0.76), rng.uniform(0.36, 0.58), rng.uniform(0.14, 0.26)
        d = np.maximum(d, 1.0 - np.sqrt(((x - cx) / r) ** 2 + ((y - cy) / (r * 0.85)) ** 2))
    base = np.clip((y - 0.24) / 0.08, 0, 1)
    edge = np.clip(1.0 - (np.abs(x - 0.5) / 0.48) ** 4, 0, 1) * np.clip(1.0 - (np.abs(y - 0.5) / 0.48) ** 4, 0, 1)
    body = np.clip(d / 0.18, 0, 1)                                           # only inside the lobes: no veil
    dens = np.clip(d * 1.5 + (n1 - 0.5) * 0.55 + (n2 - 0.5) * 0.3, 0, 1) * body * base * edge
    save(os.path.join(OUT, "Out_CloudPuffs.png"), np.stack([dens, n2, dens, dens], axis=-1), puff, puff)
    return {"clouds": (sheet, puff)}


def main(src_dir):
    os.makedirs(OUT, exist_ok=True)
    rep = [pack(src_dir, k, v) for k, v in SETS.items()]
    rep.append(weathering())
    rep.append(clouds())
    return rep


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    print("VANTH_OUTDOOR_TEXTURES", main(args[0]))
