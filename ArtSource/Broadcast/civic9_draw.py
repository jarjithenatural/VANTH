"""Drawing kit of the Civic 9 broadcast: type, shapes, the city map, photos. Pictures are float arrays (height, width, 3), 0..1, as shown on a screen.
Type is Inter (SIL Open Font License), the copy that comes with Blender. Everything else is drawn here; nothing is taken from a real station."""
import os, bpy, blf, imbuf, numpy as np, OpenImageIO as oiio
W, H = 1920, 1080
INK, PETROL, PAPER, AMBER, RED = [np.array(c, np.float32) for c in ((.040, .078, .104), (.082, .225, .280), (.925, .905, .855), (.850, .620, .200), (.620, .165, .125))]
FONT = blf.load(os.path.join(bpy.utils.system_resource('DATAFILES'), 'fonts', 'Inter.woff2')); SS = 3; _memo = {}

def ease(t): t = min(1., max(0., t)); return t * t * (3 - 2 * t)
def out(t): t = min(1., max(0., t)); return 1 - (1 - t) ** 3
def read(p):
    return oiio.ImageBuf(p).get_pixels(oiio.FLOAT)[..., :3]
def save(a, p): b = oiio.ImageBuf(np.ascontiguousarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8))); b.specmod().attribute('Compression', 'jpeg:96'); b.write(p, 'uint8')
def size(a, w, h):
    s = oiio.ImageBuf(np.ascontiguousarray(a.astype(np.float32))); r = oiio.ImageBufAlgo.resize(s, 'lanczos3' if w > a.shape[1] else 'blackman-harris', 0., oiio.ROI(0, w, 0, h, 0, 1, 0, a.shape[2] if a.ndim == 3 else 1)); o = r.get_pixels(oiio.FLOAT); return np.clip(o if a.ndim == 3 else o[..., 0], 0, 1)

def text(s, px, bold=0., track=0.):
    """Coverage mask of a line of type; the base line lies at 0.78 of its height."""
    k = (s, px, bold, track)
    if k in _memo: return _memo[k]
    f = px * SS; blf.size(FONT, f); xs, x = [], 0.
    if track:
        for i, c in enumerate(s): xs.append((c, x)); x += (blf.dimensions(FONT, c + 'n')[0] - blf.dimensions(FONT, 'n')[0] if c != ' ' else f * .28) + track * SS
        w = x
    else: xs = [(s, 0.)]; w = blf.dimensions(FONT, s)[0]
    pad = int(bold * SS) + 6; w = int(w) + 2 * pad + f // 6; h = int(f * 1.36); w += -w % SS; h += -h % SS; im = imbuf.new((w, h)); m = np.zeros((h, w), np.float32)
    with im.with_buffer(write=True) as b: np.asarray(b).reshape(h, w, 4)[...] = (0, 0, 0, 255)
    blf.color(FONT, 1, 1, 1, 1)
    with blf.bind_imbuf(FONT, im):
        for c, x in xs: blf.position(FONT, pad + x, int(f * .30), 0); blf.draw_buffer(FONT, c)
    with im.with_buffer() as b: m = np.asarray(b).reshape(h, w, 4)[::-1, :, 0].astype(np.float32) / 255
    r = int(round(bold * SS))      # a heavier cut: the letters grown by a round brush
    if r: g = m.copy(); [np.maximum(g, np.roll(np.roll(m, dx, 1), dy, 0), out=g) for dy in range(-r, r + 1) for dx in range(-r, r + 1) if 0 < dx * dx + dy * dy <= r * r + 1]; m = g
    m = m.reshape(h // SS, SS, w // SS, SS).mean((1, 3)); _memo[k] = m; return m

def put(im, mask, x, y, col, a=1.):
    """Lays a colour through a mask at whole pixels, cut at the edges."""
    x, y = int(round(x)), int(round(y)); h, w = mask.shape[:2]; x0, y0, x1, y1 = max(0, x), max(0, y), min(im.shape[1], x + w), min(im.shape[0], y + h)
    if x1 <= x0 or y1 <= y0 or a <= 0: return
    m = mask[y0 - y:y1 - y, x0 - x:x1 - x, None] * a; t = im[y0:y1, x0:x1]; t += (np.asarray(col, np.float32) - t) * m
def box(im, x, y, w, h, col, a=1.):
    x0, y0, x1, y1 = [int(round(v)) for v in (max(0, x), max(0, y), min(im.shape[1], x + w), min(im.shape[0], y + h))]
    if x1 > x0 and y1 > y0 and a > 0: t = im[y0:y1, x0:x1]; t += (np.asarray(col, np.float32) - t) * a
def wiped(mask, k, soft=40): x = np.arange(mask.shape[1], dtype=np.float32); return mask * np.clip((k * (mask.shape[1] + soft) - x) / soft, 0, 1)[None]
def shot(big, cx, cy, zoom):
    """What a camera sees of a picture that is at least as large as the screen: centre in shares of it, zoom 1 = its full width."""
    h, w = big.shape[:2]; vw, vh = w / zoom, w / zoom * H / W; vh = min(vh, h); x0 = np.clip(cx * w - vw / 2, 0, w - vw); y0 = np.clip(cy * h - vh / 2, 0, h - vh)
    ys = np.clip(y0 + (np.arange(H) + .5) * vh / H - .5, 0, h - 1.001); xs = np.clip(x0 + (np.arange(W) + .5) * vw / W - .5, 0, w - 1.001); yi, xi = ys.astype(int), xs.astype(int); fy, fx = (ys - yi).astype(np.float32)[:, None, None], (xs - xi).astype(np.float32)[None, :, None]
    lo, hi = yi[0], yi[-1] + 2; p = big[lo:hi]; c = p[:, xi] * (1 - fx) + p[:, xi + 1] * fx; yi = yi - lo; return c[yi] * (1 - fy) + c[yi + 1] * fy
def heal(im, x0, y0, x1, y1, grain=.006, axis='both'):
    """Takes something off a plain wall: fills the box from what lies around it."""
    b = im[y0:y1, x0:x1]; h, w = b.shape[:2]; u, v = np.linspace(0, 1, w, dtype=np.float32)[None, :, None], np.linspace(0, 1, h, dtype=np.float32)[:, None, None]
    sm = lambda a: np.stack([np.convolve(np.pad(a[:, c], 6, 'edge'), np.ones(13) / 13, 'valid') for c in range(3)], 1).astype(np.float32)
    l, r = sm(im[y0:y1, x0 - 6:x0].mean(1))[:, None], sm(im[y0:y1, x1:x1 + 6].mean(1))[:, None]; t, d = sm(im[y0 - 6:y0, x0:x1].mean(0))[None], sm(im[y1:y1 + 6, x0:x1].mean(0))[None]
    a, c = l * (1 - u) + r * u, t * (1 - v) + d * v; n = np.random.default_rng(x0).normal(0, grain, (h, w, 1)).astype(np.float32); b[:] = {'x': a, 'y': c, 'both': (a + c) / 2}[axis] + n

def city(w=2400, h=1500):
    """The map of a city that does not exist: streets, river, ring road, and the parts the news speaks about, as masks."""
    rng = np.random.default_rng(9); y, x = np.mgrid[0:h, 0:w].astype(np.float32); ss = lambda e0, e1, v: np.clip((v - e0) / (e1 - e0), 0, 1)
    X, Y = x + 26 * np.sin(y / 210) + 14 * np.sin(x / 130 + 2), y + 22 * np.sin(x / 260 + 1); S = np.stack([rng.uniform(0, w, 34), rng.uniform(0, h, 34)], 1); ang = rng.uniform(-.6, .6, 34); gap = rng.uniform(34, 62, (34, 2)); best = np.full((h, w), 1e9, np.float32); second = best.copy(); who = np.zeros((h, w), int); nxt = who.copy()
    for i, (sx, sy) in enumerate(S): d = np.hypot(X - sx, (Y - sy) * 1.15); n = d < best; near = ~n & (d < second); second = np.where(n, best, np.minimum(second, d)); nxt = np.where(n, who, np.where(near, i, nxt)); who[n] = i; best = np.where(n, d, best)
    c, s = np.cos(ang)[who], np.sin(ang)[who]; u, v = (x * c + y * s) / gap[who, 0], (-x * s + y * c) / gap[who, 1]; tri = lambda q: np.abs((q + .5) % 1 - .5); st = np.maximum(1 - ss(.9, 2.1, tri(u) * gap[who, 0]), 1 - ss(.9, 2.1, tri(v) * gap[who, 1])); main = 1 - ss(2.6, 4., (second ** 2 - best ** 2) / (2 * np.hypot(S[who, 0] - S[nxt, 0], (S[who, 1] - S[nxt, 1]) * 1.15) + 1e-3))
    P = np.array([(1260, -40), (1225, 210), (1330, 430), (1290, 640), (1395, 860), (1360, 1100), (1450, 1540)], float); t = np.linspace(0, len(P) - 1, 260); cr = np.stack([np.interp(t, range(len(P)), P[:, k]) for k in (0, 1)], 1); cr = np.stack([np.convolve(np.pad(cr[:, k], 14, 'edge'), np.ones(29) / 29, 'valid') for k in (0, 1)], 1)
    rx = np.interp(y[:, 0], cr[:, 1], cr[:, 0]).astype(np.float32)[:, None]; river = 1 - ss(27, 30, np.abs(x - rx)); q = np.hypot((x - 1290) / 800, (y - 760) / 520) + .02 * np.sin(np.arctan2(y - 760, x - 1290) * 3); ring = 1 - ss(5, 7, np.abs(q - 1) * 640); bridge = (1 - ss(5, 7, np.abs(y - 700 - (x - 1300) * .08))) * (np.abs(x - 1300) < 330); land = 1 - river
    base = INK * .9 + (PETROL * .62 - INK * .9) * .45; im = np.empty((h, w, 3), np.float32); im[:] = base; tone = rng.uniform(-.018, .018, 34)[who][..., None]; im += tone.astype(np.float32)
    for m, col, a in ((st * land, PETROL * 1.25, .55), (main * land, PETROL * 1.7, .8), (river, INK * .55, 1.), (ring, PAPER * .72, .85), (bridge, PAPER * .72, .85)): im += (np.asarray(col, np.float32) - im) * (m * a)[..., None].astype(np.float32)
    east = ss(34, 38, x - rx) * (1 - ss(-8, -4, (q - 1) * 640)); west = ss(34, 38, rx - x) * (1 - ss(-8, -4, (q - 1) * 640)) * (1 - ss(1010, 1016, x + .15 * (y - 760))); hatch = .55 + .45 * (((x + y) % 26) < 9)
    return dict(map=np.clip(im, 0, 1), east=(east * hatch).astype(np.float32), edge=((east > .5) & ((q > .982) | (x - rx < 46))).astype(np.float32), west=(west * hatch).astype(np.float32))

def logo(im, x, y, px, a=1., k=1.):
    """CIVIC and a tile with the 9; its upper right corner is cut. x, y is the upper left corner, px the height of the tile."""
    w = text('CIVIC', int(px * .74), px * .012, px * .035); tile = np.ones((int(px), int(px * .86)), np.float32); h_, w_ = tile.shape; yy, xx = np.mgrid[0:h_, 0:w_]; tile *= np.clip((yy + (w_ - xx)) - px * .20, 0, 1)
    put(im, wiped(w, k), x, y + px * .5 - w.shape[0] * .545, PAPER, a); tx = x + w.shape[1] + px * .06; put(im, tile, tx, y, AMBER, a * k); n = text('9', int(px * .86), px * .018); put(im, n, tx + (w_ - n.shape[1]) / 2 + px * .02, y + px * .5 - n.shape[0] * .545, INK, a * k); return tx + w_ - x
