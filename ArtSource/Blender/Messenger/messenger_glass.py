"""The wear of the screen glass: grease (R) and hair scratches (G), 512 x 512, own work.
python -I messenger_glass.py <folder of the textures>      (Blender's Python: numpy, OpenImageIO)"""
import sys
import numpy as np, OpenImageIO as oiio
n = 512; r = np.random.default_rng(11); f = np.fft.fftfreq(n)[:, None] ** 2 + np.fft.fftfreq(n)[None] ** 2


def noise(p):
    a = np.fft.ifft2(np.fft.fft2(r.normal(size=(n, n))) / (f + 1e-5) ** p).real
    return (a - a.min()) / (a.max() - a.min())


g = np.clip((noise(.85) - .42) / .4, 0, 1) * (.5 + .5 * noise(.45)); y, x = np.mgrid[0:n, 0:n]
for _ in range(3):      # where a thumb has wiped
    cx, cy, a = r.uniform(90, 420), r.uniform(90, 420), r.uniform(-.9, .9); u = (x - cx) * np.cos(a) + (y - cy) * np.sin(a); v = -(x - cx) * np.sin(a) + (y - cy) * np.cos(a)
    g = np.maximum(g, .75 * np.exp(-(u / 95) ** 4 - (v / 30) ** 4) * (.55 + .45 * np.sin(v * .9 + 3 * noise(.8))))
s = np.zeros((n, n))
for _ in range(90):
    cx, cy, a, l = r.uniform(0, n), r.uniform(0, n), r.normal(.5, .7), r.gamma(2, 30); c = r.uniform(-.002, .002); t = np.linspace(-l, l, int(6 * l) + 2)
    px = cx + t * np.cos(a) - c * t * t * np.sin(a); py = cy + t * np.sin(a) + c * t * t * np.cos(a); w = r.uniform(.15, 1) ** 2 * (1 - (t / l) ** 2)
    k = (px >= 0) & (px < n - 1) & (py >= 0) & (py < n - 1); px, py, w = px[k], py[k], w[k]; i, j = px.astype(int), py.astype(int); fx, fy = px - i, py - j
    for dx, dy, q in ((0, 0, (1 - fx) * (1 - fy)), (1, 0, fx * (1 - fy)), (0, 1, (1 - fx) * fy), (1, 1, fx * fy)): np.maximum.at(s, (j + dy, i + dx), w * q)
o = np.stack([g, s, np.zeros_like(g)], -1).clip(0, 1).astype(np.float32); out = oiio.ImageBuf(oiio.ImageSpec(n, n, 3, oiio.UINT8)); out.set_pixels(oiio.ROI(0, n, 0, n, 0, 1, 0, 3), o)
assert out.write(sys.argv[1] + '/Msg_Glass.png')
