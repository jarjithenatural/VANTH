"""Cleans the news photos (Higgsfield Soul 2.0, made for this broadcast): takes off lettering that the generator invented, everything that could pass for a brand,
and what does not belong in the picture; crops; enlarges to the working size.   blender -b --factory-startup --python civic9_photos.py -- <folder with photo_*.png> <work folder>"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from civic9_draw import *
SRC, WORK = sys.argv[sys.argv.index('--') + 1:][:2]; os.makedirs(WORK, exist_ok=True)
def keep(name, a, x0, y0, x1, y1, w=2560): c = a[y0:y1, x0:x1]; c = size(c, w, int(round(w * (y1 - y0) / (x1 - x0)))); np.save(f'{WORK}/{name}.npy', c.astype(np.float16)); save(c, f'{WORK}/{name}.jpg'); print('##', name, c.shape)
def quad(a, pts, col, alpha=1., soft=1.2):
    y, x = np.mgrid[0:a.shape[0], 0:a.shape[1]].astype(np.float32); m = np.ones(x.shape, np.float32)
    for (ax, ay), (bx, by) in zip(pts, pts[1:] + pts[:1]): L = np.hypot(bx - ax, by - ay); m = np.minimum(m, np.clip(((bx - ax) * (y - ay) - (by - ay) * (x - ax)) / L / soft + .5, 0, 1))
    n = np.random.default_rng(1).normal(0, .010, a.shape[:2] + (1,)).astype(np.float32); a += (np.asarray(col, np.float32) + n - a) * (m * alpha)[..., None]

a = read(SRC + '/photo_closed_road.png').copy(); keep('road', a, 0, 0, 2048, 1152)
a = read(SRC + '/photo_shelter.png').copy(); heal(a, 994, 258, 1056, 314, .004, 'x'); heal(a, 1652, 238, 1698, 284, .004, 'x'); keep('shelter', a, 836, 96, 2048, 778)
a = read(SRC + '/photo_market.png').copy(); heal(a, 1294, 560, 1376, 650, axis='x'); heal(a, 1806, 240, 1836, 362, axis='x'); keep('market', a, 1084, 150, 2048, 692)
a = read(SRC + '/photo_corridor.png').copy(); heal(a, 40, 630, 216, 786); heal(a, 1042, 424, 1092, 474); keep('corridor', a, 0, 60, 1850, 1101)
a = read(SRC + '/photo_tram_stop.png').copy()
for b in ((676, 486, 826, 522), (890, 684, 1006, 714), (1319, 538, 1358, 594), (1384, 488, 1510, 518)): heal(a, *b)
quad(a, [(1196, 530), (1284, 530), (1284, 570), (1196, 570)], (.03, .035, .035)); n = text('2', 40, .8); put(a, n, 1228, 530 + 20 - n.shape[0] * .545, (.55, .95, .30))
quad(a, [(556, 486), (644, 486), (644, 510), (556, 510)], (.04, .04, .045)); heal(a, 52, 546, 120, 586); quad(a, [(-5, 610), (42, 614), (42, 732), (-5, 732)], (.33, .36, .36)); keep('tram', a, 20, 60, 1930, 1134)
a = read(SRC + '/photo_stadium.png').copy(); g = a.copy()
quad(a, [(1030, 628), (2048, 682), (2048, 716), (1030, 648)], (.135, .160, .165)); quad(a, [(400, 768), (1003, 628), (1003, 660), (400, 802)], (.135, .160, .165))
k = np.ones(61, np.float32) / 61; net = g[640:760, 640:850]; bl = np.stack([np.stack([np.convolve(np.pad(net[r, :, c], 30, 'edge'), k, 'valid') for c in range(3)], 1) for r in range(net.shape[0])]); bl = bl * .5 + bl.mean(2, keepdims=True) * .5; post = np.clip((net.min(2, keepdims=True) - .52) / .12, 0, 1); yy, xx = np.mgrid[640:760, 640:850]; low = yy < 660 + (850 - xx) * .33 + 26; part = np.where(low[..., None], bl * (1 - post) + net * post, net); a[640:760, 640:850] = np.where((yy > 628 + (1003 - xx) * .232 - 4)[..., None] & low[..., None], part, net)
heal(a, 1526, 447, 1694, 468, .006, 'x'); heal(a, 1510, 490, 1768, 532, .012); heal(a, 1424, 330, 1452, 380); keep('stadium', a, 470, 150, 1900, 954)
