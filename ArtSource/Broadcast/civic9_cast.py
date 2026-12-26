"""Cuts the Civic 9 broadcast (TV in Room 380).   blender -b --factory-startup --python civic9_cast.py -- <step> <clips folder> <voice folder> <work folder> [...]
   plan            reads the two newsreader clips, finds which frames fit the spoken words, writes the timeline
   frames i n      draws every n-th frame, starting with i, into <work>/f        (several at the same time)
   look f,f,f out  a sheet of single frames, for checking"""
import sys, os, json, wave; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from civic9_draw import *
A = sys.argv[sys.argv.index('--') + 1:]; STEP, CLIPS, VOICE, WORK = A[:4]; FPS = 25; F = lambda s: int(round(s * FPS)); TICKER = 84

# ------------------------------------------------------------------ time
def envelope(name):
    with wave.open(f'{VOICE}/{name}.wav') as w: n, r = w.getnframes(), w.getframerate(); b = np.frombuffer(w.readframes(n), np.uint8).reshape(-1, 3); a = ((b[:, 0].astype(np.int32) | b[:, 1].astype(np.int32) << 8 | b[:, 2].astype(np.int32) << 16) << 8 >> 8) / 8388608.
    k = r // 100; m = len(a) // k; return np.sqrt((a[:m * k].reshape(m, k) ** 2).mean(1)), n / r
def breaks(e, n):
    """Middle of the n longest silences inside a spoken line, in seconds: that is where its sentences end."""
    q = e < .006; runs, i = [], 0
    while i < len(q):
        if q[i]: j = i; i = next((k for k in range(i, len(q)) if not q[k]), len(q)); runs += [(i - j, (i + j) / 200)] if j > 20 and i < len(q) - 20 else []
        else: i += 1
    return sorted(t for _, t in sorted(runs, reverse=True)[:n])

def timeline():
    say = [l['id'] for l in json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'civic9_script.json'), encoding='utf8'))['voice']]; env = {s: envelope(s) for s in say}; L = {s[:2]: env[s][1] for s in say}; B = lambda s, n: breaks(env[next(x for x in say if x[:2] == s)][0], n)
    v, S, t = [], [], 0.; add = lambda kind, a, b, **k: S.append(dict(kind=kind, a=round(a, 3), b=round(b, 3), **k)); speak = lambda s, at: v.append((next(x for x in say if x[:2] == s), round(at, 3)))
    add('opening', 0, 7.2); t = 7.2; speak('01', t + .75); e = t + .75 + L['01'] + .35; add('anchor', t, e, frame='wide', head='open'); t = e
    speak('02', t + .15); b = B('02', 1)[0]; add('east', t, t + .15 + b); add('anchor', t + .15 + b, t + .15 + L['02'] + .55, frame='close', lower=0); t += .15 + L['02'] + .55
    speak('03', t + .4); b = B('03', 2); add('road', t, t + .4 + b[1], part=0, lower=1); add('road', t + .4 + b[1], t + .4 + L['03'] + .5, part=1); t += .4 + L['03'] + .5
    speak('04', t + .5); add('advice', t, t + .5 + L['04'] + .8, at=[t + .5] + [t + .5 + x for x in B('04', 2)]); t += .5 + L['04'] + .8
    speak('05', t + .45); b = B('05', 4); add('shelter', t, t + .45 + L['05'] + .7, at=[t + .45 + x for x in b]); t += .45 + L['05'] + .7
    speak('06', t + .4); b = B('06', 1)[0]; add('statement', t, t + .4 + b); add('corridor', t + .4 + b, t + .4 + L['06'] + .6, lower=2); t += .4 + L['06'] + .6
    speak('07', t + .5); add('anchor', t, t + .5 + L['07'] + 1.5, frame='wide', lower=3); t += .5 + L['07'] + 1.5
    speak('08', t + .55); b = B('08', 3); add('weather', t, t + .55 + L['08'] + .6, at=[t + .55 + x for x in b]); t += .55 + L['08'] + .6
    speak('09', t + .4); b = B('09', 1)[0]; add('tram', t, t + .4 + b, lower=4); add('water', t + .4 + b, t + .4 + L['09'] + .5); t += .4 + L['09'] + .5
    speak('10', t + .4); b = B('10', 2)[0]; add('prices', t, t + .4 + b); add('market', t + .4 + b, t + .4 + L['10'] + .45, lower=5); t += .4 + L['10'] + .45
    speak('11', t + .4); add('stadium', t, t + .4 + L['11'] + .6); t += .4 + L['11'] + .6
    speak('12', t + .5); add('anchor', t, t + .5 + L['12'] + .3, frame='wide', head='close'); t += .5 + L['12'] + .3
    speak('13', t + .3); add('anchor', t, t + .3 + L['13'] + 5.2, frame='close', silent=t + .3 + L['13']); t += .3 + L['13'] + 5.2
    add('closing', t, t + 6.6); return dict(fps=FPS, length=round(t + 6.6, 3), voice=v, shots=S), env

LOWER = [('Contamination caused by a weapon', 'Office of Public Health does not say which one'), ('Eastern districts closed', 'Weir Bridge and ring road: emergency vehicles only'), ('Hospitals asked for more beds', 'The request was sent one hour before the statement'),
         ('How many people are affected?', 'The Office of Public Health has not answered'), ('Trams 2 and 7: every 20 minutes', 'Line 5 ends at Mill Square'), ('Winter market postponed', 'Tickets remain valid')]

# ------------------------------------------------------------------ the newsreader
def still(p, voice, first2):
    """Where she is silent the path must not rock between two frames: she is played very slowly there. Frames may be fractions."""
    q = [float(k) for k in p]; n = len(q); i = 0
    while i < n:
        if voice[i]: i += 1; continue
        j = next((k for k in range(i, n) if voice[k]), n); run = [k for k in range(i, j) if p[k] >= first2 or p[k] < 4]
        if len(run) > 5:
            a, b = run[0], run[-1] + 1 if j < n else n; lo = float(max(first2, p[a] if p[a] >= first2 else first2)); hi = float(p[b - 1]) if j < n and p[b - 1] >= first2 else lo + min(36, .27 * (b - a))
            if j < n and p[b - 1] < first2: hi = first2
            for k in range(a, b): q[k] = lo + (hi - lo) * (k - a) / max(1, b - a - 1)
        i = j
    return [round(k, 2) for k in q]
def plan():
    T, env = timeline(); d = f'{WORK}/clip'; fr = []
    for c in (1, 2): n = len([x for x in os.listdir(d) if x.startswith(f'c{c}_')]); fr += [f'c{c}_{k:03d}.jpg' for k in range(1, n + 1)]
    im = np.stack([read(f'{d}/{f}') for f in fr]); N = len(fr); h, w = im.shape[1:3]; g = im.mean(3)
    # follow the head by its eyes and nose, look at the mouth at the same place of the face
    ex, ey = 500, 170; ref = g[0, ey:ey + 110, ex:ex + 130]; mouth = []; pos = []
    for k in range(N):
        px, py = pos[-1] if pos else (0, 0); best = min(((np.abs(g[k, ey + dy:ey + dy + 110:2, ex + dx:ex + dx + 130:2] - ref[::2, ::2]).mean(), dx, dy) for dx in range(px - 6, px + 7) for dy in range(py - 5, py + 6))); pos.append(best[1:]); dx, dy = best[1:]; mouth.append(im[k, 288 + dy:346 + dy, 524 + dx:614 + dx])
    m = np.stack(mouth)[:, 10:46, 14:78]; lum = m.mean(3); grey = m.max(3) - m.min(3); teeth = np.clip((lum - .42) / .12, 0, 1) * np.clip((.36 - grey) / .08, 0, 1); dark = np.clip((.24 - lum) / .06, 0, 1); open_ = (teeth + dark).sum((1, 2)); open_ = np.convolve(np.pad(open_, 1, 'edge'), (.25, .5, .25), 'valid'); open_ -= np.percentile(open_[:141], 4); open_ = np.clip(open_ / np.percentile(open_[:141], 92), 0, 1.2); print('## head', min(p[0] for p in pos), max(p[0] for p in pos), 'open', np.round(open_[:141:6], 2))
    small = im[:, ::12, 200:960:12].reshape(N, -1); D = np.sqrt(((small[:, None] - small[None]) ** 2).mean(2)); near = np.median([D[i, i + 1] for i in range(N - 1) if i != 140]); print('## step', near)
    first2 = 141; calm = np.zeros(N, bool); calm[0:4] = calm[first2:first2 + 30] = True; tail = [k for k in range(N - 12, N) if open_[k] < .55]; calm[tail] = True
    total = F(T['length']); say = np.zeros(total)
    for s, at in T['voice']:
        e = np.convolve(env[s][0], np.ones(7) / 7, 'same'); e = e / np.percentile(e, 85)
        for f in range(F(at) - 1, F(at + env[s][1]) + 1): j = int((f / FPS - at) * 100) + 4; say[f] = min(1.15, e[j] ** .7) if 0 <= j < len(e) else 0
    out_ = {}
    for s in T['shots']:
        if s['kind'] != 'anchor': continue
        a, b = F(s['a']), F(s['b']); want = say[a:b]; n = b - a; voice = np.convolve(want > .08, np.ones(9), 'same') > 0; C = np.full((n, N * 2), 1e9); P = np.zeros((n, N * 2), int); dirs = np.repeat([1, -1], N); fk = np.tile(np.arange(N), 2)
        nx = np.clip(np.arange(N) + 1, 0, N - 1); pv = np.clip(np.arange(N) - 1, 0, N - 1); nx[140] = 140; pv[141] = 0; nx[0] = 1
        J = np.where(D < near * 3.2, .04 + np.maximum(D / near - .6, 0) * .45, 60.); J = np.concatenate([J[nx], J[pv]], 0)      # from (frame, direction) to a frame
        M = np.concatenate([J, J], 1); flip = (dirs[:, None] != dirs[None]) * .8; stay = (fk[:, None] == fk[None]) * .25; M = M + flip + stay
        def cost(t):
            c = (open_ - want[t] * .95) ** 2 * 1.3 if voice[t] else np.where(calm, 0., 1.2 + open_)
            return np.tile(c + (np.arange(N) >= first2) * (8. if voice[t] else 0.), 2)
        C[0] = cost(0)
        for t in range(1, n): q = C[t - 1][:, None] + M; P[t] = q.argmin(0); C[t] = q.min(0) + cost(t)
        p = [int(C[-1].argmin())]
        for t in range(n - 1, 0, -1): p.append(int(P[t][p[-1]]))
        p = [q % N for q in p[::-1]]; out_[str(a)] = still(p, voice, first2); o = open_[p]; j = np.abs(np.diff(p)); print('## shot', s['a'], 'frames', n, 'fits', round(float(np.corrcoef(o, want)[0, 1]), 2), 'jumps', int((j > 3).sum()), 'range', min(p), max(p), 'used', len(set(p)))
    T['faces'] = out_; json.dump(T, open(f'{WORK}/timeline.json', 'w'), indent=1); print('## length', T['length'], [(s['kind'], s['a']) for s in T['shots']])

# ------------------------------------------------------------------ the pictures
if STEP == 'plan': plan(); sys.exit()
T = json.load(open(f'{WORK}/timeline.json')); SHOTS = T['shots']; TOTAL = F(T['length']); C = city(); _ph, _fc = {}, {}
rnd = np.random.default_rng(4); GRAIN = rnd.normal(0, 1, (H + 200, W + 200, 1)).astype(np.float32); GRAIN = (GRAIN + np.roll(GRAIN, 1, 1) + np.roll(GRAIN, 1, 0)) / 1.73
def streaks(n, length, lean, seed):
    r = np.random.default_rng(seed); a = np.zeros((H, W), np.float32)
    for x, y, l, b in zip(r.uniform(0, W, n), r.uniform(0, H, n), r.uniform(.5, 1., n) * length, r.uniform(.3, 1., n)): k = np.arange(int(l)); a[(y + k).astype(int) % H, (x - k * lean).astype(int) % W] += b * np.sin((k + .5) / l * np.pi)
    a = np.clip(a, 0, 1); return ((a + np.roll(a, 1, 1) * .6 + np.roll(a, -1, 1) * .6) / 1.6)[..., None]
RAIN = [streaks(900, 46, .10, s) for s in range(3)] + [streaks(260, 110, .12, s) for s in range(3, 6)]
PANEL = np.empty((H, W, 3), np.float32); yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); PANEL[:] = (INK[None, None] + (PETROL - INK)[None, None] * np.clip(.95 - .55 * yy / H - .35 * np.abs(xx / W - .35), 0, 1)[..., None]); PANEL += (shot(C['map'], .5, .5, 1.12) - PANEL) * .16; QUIET = 1 - .72 * np.clip(1.5 - np.hypot((xx - 960) / 620, (yy - 580) / 300), 0, 1)[..., None]      # the map steps back behind the logo

def photo(n):
    if n not in _ph:
        a = np.load(f'{WORK}/{n}.npy').astype(np.float32); a = .02 + a * .95
        if n == 'road':      # warning lamps that take turns
            y, x = np.mgrid[0:a.shape[0], 0:a.shape[1]].astype(np.float32); k = a.shape[1] / 2048; two = []
            for half in (0, 1):
                b = a.copy()
                for i, (lx, ly) in enumerate(((140, 640), (495, 650), (897, 660), (1348, 672), (1840, 687), (1605, 642), (1960, 650))):
                    if i % 2 == half: d = np.hypot(x - lx * k, y - ly * k) / k; core = np.clip((24 - d) / 7, 0, 1)[..., None]; halo = np.exp(-(d / 46) ** 2)[..., None]; b += (np.array((.24, .10, .035), np.float32) * (1 + .4 * np.clip(1 - d / 18, 0, 1)[..., None]) - b) * core * .93; b[..., 0:1] *= 1 - .22 * halo
                two.append(b)
            a = two
        _ph[n] = a
    return _ph[n]
def camera(n, t, a, b, zoom, shake=1., rain=0.):
    """A photo seen by a news camera: slow move from a to b, a steady hand that is not quite steady, rain, grain."""
    p = photo(n); u = ease(t); wob = lambda s: shake * .0011 * (np.sin(NOW * 1.9 + s) + .6 * np.sin(NOW * 3.7 + s * 2.1) + .3 * np.sin(NOW * 7.3 + s * 3)); cx, cy, z = a[0] + (b[0] - a[0]) * u + wob(1.), a[1] + (b[1] - a[1]) * u + wob(4.), zoom[0] + (zoom[1] - zoom[0]) * u
    if isinstance(p, list): f = (NOW * .9) % 1; k = np.clip(np.sin(f * 2 * np.pi) * 5 + .5, 0, 1); im = shot(p[0], cx, cy, z) * (1 - k) + shot(p[1], cx, cy, z) * k
    else: im = shot(p, cx, cy, z)
    if rain: f = F(NOW); im += RAIN[f % 3][np.arange(H) - (f * 311) % H] * rain * .5; im += RAIN[3 + f % 3][np.arange(H) - (f * 577) % H] * rain
    return im
def face(shot_, t):
    i = min(int(t * FPS + .01), len(T['faces'][str(F(shot_['a']))]) - 1); q = T['faces'][str(F(shot_['a']))][i]; k = int(q); g = lambda j: read(f'{WORK}/clip/' + (f'c1_{j + 1:03d}' if j < 141 else f'c2_{j - 140:03d}') + '.jpg'); a = g(k)
    if q - k > .05: a = a + (g(k + 1) - a) * (q - k)
    h, w = a.shape[:2]; z = 1.62 if shot_['frame'] == 'close' else 1.; vw = w / z; vh = vw * H / W; x0 = int(np.clip(.425 * w - vw / 2, 0, w - vw)) if z > 1 else 0; y0 = int(.035 * h) if z > 1 else 0; c = size(a[y0:min(h, int(y0 + vh + .5)), x0:int(x0 + vw)], W, H); return .012 + c * np.array((.965, .975, .985), np.float32)

def tag(im, s, x, y, col=AMBER, ink=INK, px=34, k=1.):
    m = text(s.upper(), px, .9, 3); w, h = m.shape[1] + 34, int(px * 1.62); t = np.ones((h, w), np.float32); y_, x_ = np.mgrid[0:h, 0:w]; t *= np.clip(y_ + (w - x_) - h * .36, 0, 1); put(im, wiped(t, k), x, y, col); put(im, wiped(m, k), x + 17, y + h / 2 - m.shape[0] * .545, ink); return w
def lower(im, i, t, left):
    k = out((t - .45) / .5) * out(left / .3); a, b = LOWER[i]; m, n = text(a, 66, 1.5), text(b, 42, .5)
    if k <= 0: return
    w, w2 = m.shape[1] + 64, n.shape[1] + 64; k2 = out((t - .62) / .5) * out(left / .3); box(im, 96, 796, w * k, 96, PAPER, .97); box(im, 96, 796, 14, 96 + 66 * k2, AMBER); put(im, m[:, :max(0, int(w * k) - 40)], 96 + 36, 796 + 48 - m.shape[0] * .545, INK); box(im, 110, 892, (w2 - 14) * k2, 66, INK, .94); put(im, n[:, :max(0, int(w2 * k2) - 40)], 96 + 36, 892 + 33 - n.shape[0] * .545, PAPER)
def label(im, s, sub, x, y, k, col=PAPER, px=58): put(im, text(s, px, 1.3), x, y, col, k); sub and put(im, text(sub, int(px * .62), .3), x + 2, y + px * 1.12, PAPER, k * .92)
def over(mask, a): return shot(np.repeat(mask[..., None], 3, 2), *a)[..., :1]
def shade(im, x0, x1, a): im *= 1 - a * np.clip((x1 - xx) / (x1 - x0), 0, 1)[..., None]

def opening(t, D):
    u = .47 + t * .006; im = shot(C['map'], u, .52, 1.22 + t * .012); im *= .82 + .10 * np.exp(-((xx - (t * 420 - 300)) / 260) ** 2)[..., None]; im *= 1 - (1 - QUIET) * ease((t - 3.0) / .8)
    for i, (n, cx) in enumerate((('road', .42), ('shelter', .60), ('tram', .80))):
        k = out((t - .25 - i * .28) / .6); shut = ease((t - 3.0 - i * .07) / .45); hh = int(620 * k * (1 - shut)) // 2 * 2
        if hh > 3: p = photo(n); p = p[0] if isinstance(p, list) else p; q = shot(p, cx + (t - 2) * .012, .46, 1.12)[540 - hh // 2:540 + hh // 2, 700:1220]; g = q.mean(2, keepdims=True); im[540 - hh // 2:540 + hh // 2, 150 + i * 550:670 + i * 550] = (INK + (PAPER * .95 - INK) * np.clip(g * 1.25, 0, 1)) * np.array((.74, .93, 1.0), np.float32)
    line = ease((t - 3.1) / .5) * (1 - 0); w = 1620 + (760 - 1620) * ease((t - 3.45) / .5); line and box(im, 960 - w / 2, 640, w * line, 5, AMBER)
    k = ease((t - 3.6) / .7); k and logo(im, 580, 420, 190, k, k); m = text('EVENING NEWS', 62, 1.1, 17.); put(im, wiped(m, ease((t - 4.4) / .8)), 584, 676, PAPER); return im
def closing(t, D):
    back = t - D; im = shot(C['map'], .47 + back * .006, .52, 1.22 + back * .012); im *= .82; im *= 1 - (1 - QUIET) * (1 - ease((t - D + 1.1) / .9)); k = ease((t - .15) / .7) * (1 - ease((t - D + 1.1) / .7)); w = 760 * ease((t - .1) / .6) * (1 - ease((t - D + .9) / .7)); w > 2 and box(im, 960 - 380, 640, w, 5, AMBER); k and logo(im, 580, 420, 190, k, 1.)
    m = text('NEXT BULLETIN 22:00', 46, .8, 8.); put(im, wiped(m, ease((t - .8) / .7)), 584, 684, PAPER, k); return im
def anchor(t, D, s):
    im = face(s, t); a = lambda at: ease((t - at) / .45)
    if s.get('head') == 'open': k = out((t - 1.4) / .5); box(im, 1130, 250, 660 * k, 330, INK, .90); box(im, 1130, 250, 660 * k, 8, RED * 1.25); m = text('Emergency rules', 72, 1.6); put(im, wiped(m, a(1.7)), 1168, 290, PAPER); [put(im, wiped(text(q, 46, .4), a(2.1 + i * .35)), 1170, 402 + i * 72, PAPER * .96) for i, q in enumerate(('in force tonight', 'Curfew from 22:00'))]
    if s.get('head') == 'close':
        k = out((t - .25) / .5); box(im, 1110, 210, 700 * k, 440, INK, .90); box(im, 1110, 210, 700 * k, 8, AMBER)
        for i, q in enumerate(('Eastern districts closed', 'Three shelters open', 'Stay at home')): put(im, wiped(text(q, 54, 1.1), a(.5 + i * .35)), 1150, 262 + i * 122, PAPER); i < 2 and box(im, 1150, 368 + i * 122, 620 * a(.6 + i * .35), 2, PETROL * 1.8)
    if 'lower' in s: lower(im, s['lower'], t, D - t)
    return im
def east(t, D, s):
    u = ease(t / D); v = (.545 + .05 * u, .515, 1.25 + .22 * u); im = shot(C['map'], *v); k = ease((t - .35) / .8); im += (RED * 1.2 - im) * over(C['east'], v) * (.74 * k); im += (PAPER - im) * over(C['edge'], v) * (.10 * k); shade(im, 0, 900, .55); label(im, 'Eastern districts', 'No entry', 112, 420, ease((t - .7) / .5), px=88); tag(im, 'Contamination', 112, 350, RED * 1.15, PAPER, k=out((t - .5) / .4)); return im
def road(t, D, s): im = camera('road', t / D, *(((.44, .50), (.56, .50), (1.20, 1.24)) if s['part'] == 0 else ((.52, .40), (.60, .41), (2.05, 2.2))), rain=.16); s['part'] == 0 and tag(im, 'Weir Bridge, 19:52', 96, 84, INK, PAPER, 32, out((t - .3) / .4)); 'lower' in s and lower(im, s['lower'], t, D - t); return im
def advice(t, D, s):
    im = PANEL.copy(); tag(im, 'Official advice', 130, 150, RED * 1.15, PAPER, 40, out((t - .1) / .4))
    for i, (q, at) in enumerate(zip(('Stay at home', 'Keep windows shut', 'Do not touch what was left behind'), s['at'])): k = ease((t + s['a'] - at + .15) / .4); y = 268 + i * 206; box(im, 130, y, 1660 * out((t - .1 - i * .1) / .6), 3, PETROL * 1.7); put(im, text(str(i + 1), 108, 2.2), 136, y + 34, AMBER, k); put(im, wiped(text(q, 92, 1.8), k), 290, y + 44, PAPER)
    return im
def shelter(t, D, s):
    im = camera('shelter', t / D, (.56, .50), (.60, .55), (1.06, 1.22), .5); k = out((t - .15) / .5); box(im, 0, 0, 960 * k, H, INK, .91); k > .98 and box(im, 954, 0, 6, H, AMBER); g = lambda j: ease((t + s['a'] - s['at'][j] + .1) / .4); tag(im, 'Open tonight', 96, 110, k=out((t - .4) / .4)); put(im, text('Shelters', 100, 2.), 92, 184, PAPER, ease((t - .5) / .4))
    for i, (a, b) in enumerate((('Northgate School', 'main entrance'), ('Harrow Street', 'sports hall'), ('Central Station', 'lower level'))): y = 352 + i * 150; box(im, 98, y + 16, 16, 92, AMBER, g(i)); label(im, a, b, 142, y, g(i), px=66)
    put(im, text('Bring documents, medicine, warm clothes', 41, .6), 96, 838, PAPER, g(3)); return im
def statement(t, D, s): im = PANEL.copy(); put(im, text('“', 330, 6.), 104, 120, AMBER, ease(t / .4)); put(im, wiped(text('The situation is stable.', 124, 2.4), ease((t - .7) / .9)), 130, 420, PAPER); box(im, 134, 640, 420 * out((t - .5) / .6), 4, AMBER); put(im, text('Office of Public Health, statement at 20:00', 50, .5), 130, 672, PAPER * .97, ease((t - .8) / .5)); return im
def corridor(t, D, s): im = camera('corridor', t / D, (.52, .50), (.55, .47), (1.04, 1.20), .7); tag(im, 'City Hospital', 96, 84, INK, PAPER, 32, out((t - .3) / .4)); lower(im, s['lower'], t, D - t); return im
def weather(t, D, s):
    v = (.52, .52, 1.12 + .03 * t / D); im = shot(C['map'], *v); im += (PETROL * 1.1 - im) * .18; f = F(NOW); im += RAIN[f % 3][np.arange(H) - (f * 97) % H] * .10
    for i in range(16): y = 120 + (i * 211) % 800; x = 2060 - ((t * 250 + i * 463) % 2260); L = 150 + (i % 3) * 50; g = np.sin(np.linspace(0, np.pi, L))[None].astype(np.float32); put(im, np.repeat(g, 5, 0), x, y + 14 * np.sin(x / 190.), PAPER, .55 * ease((t + s['a'] - s['at'][2]) / .6) + .10)
    shade(im, 700, 1300, .62); tag(im, 'Weather', 112, 120, k=out((t - .15) / .4)); g = lambda j: ease((t + s['a'] - s['at'][j] + .1) / .4)
    for i, (a, b, j) in enumerate((('Tonight', 'Light rain, dry by morning', 0), ('Temperature', '4 degrees', 1), ('Wind', 'From the east', 2))): y = 262 + i * 196; put(im, text(a, 42, .4), 114, y, PAPER * .92, g(j)); put(im, wiped(text(b, 80, 1.6), g(j)), 110, y + 48, PAPER)
    return im
def tram(t, D, s): im = camera('tram', t / D, (.50, .55), (.56, .55), (1.10, 1.10), rain=.12); tag(im, 'Mill Square', 96, 84, INK, PAPER, 32, out((t - .3) / .4)); lower(im, s['lower'], t, D - t); return im
def water(t, D, s): u = ease(t / D); v = (.44 - .03 * u, .515, 1.22 + .12 * u); im = shot(C['map'], *v); k = ease((t - .2) / .7); im += (AMBER * .9 - im) * over(C['west'], v) * (.42 * k); shade(im, 0, 1100, .62); label(im, 'Low water pressure', 'Western districts, until Thursday', 112, 420, ease((t - .3) / .5), px=88); tag(im, 'Repairs', 112, 350, k=out((t - .2) / .4)); return im
def prices(t, D, s):
    im = PANEL.copy(); tag(im, 'Economy', 130, 150, k=out((t - .1) / .4)); put(im, text('Food prices', 84, 1.6), 126, 236, PAPER, ease((t - .2) / .4)); put(im, text('+3 %', 230, 5.), 118, 400, AMBER, ease((t - .8) / .5)); put(im, text('in one month', 50, .5), 130, 716, PAPER, ease((t - 1.) / .5)); v = (22, 25, 29, 31, 36, 92); X = 900; put(im, text('Change per month', 40, .4), X - 2, 238, PAPER * .92, ease((t - .3) / .4))
    for i, q in enumerate(v): k = out((t - .3 - i * .16) / .5); hh = 5.6 * q * k; box(im, X + i * 146, 826 - hh, 104, hh, AMBER if i == 5 else PETROL * 1.9); put(im, text('JASOND'[i], 38, .4), X + i * 146 + 38, 838, PAPER * .9, ease((t - .3) / .4))
    box(im, X - 16, 826, 868, 3, PAPER * .8); return im
def market(t, D, s): im = camera('market', t / D, (.46, .52), (.55, .50), (1.05, 1.10)); lower(im, s['lower'], t, D - t); return im
def stadium(t, D, s):
    im = camera('stadium', t / D, (.50, .52), (.47, .50), (1.08, 1.02), .6, .09); k = out((t - .5) / .5); w = 1180; box(im, 370, 716, w * k, 124, INK, .93); box(im, 370, 716, w * k, 7, AMBER); a = ease((t - .8) / .4); m, n = text('Rovers', 78, 1.6), text('Harbour', 78, 1.6); put(im, m, 828 - m.shape[1], 782 - m.shape[0] * .545, PAPER, a); put(im, n, 1100, 782 - n.shape[0] * .545, PAPER, a)
    k > .9 and box(im, 862, 723, 206, 117, PAPER, a); m = text('2 : 1', 78, 1.8); put(im, m, 965 - m.shape[1] / 2, 782 - m.shape[0] * .545, INK, a); m = text('Played without spectators', 44, .5); b = ease((t - 2.4) / .4); box(im, 370, 840, w * b, 70, PAPER, .96); put(im, m, 960 - m.shape[1] / 2, 875 - m.shape[0] * .545, INK, b); return im

KIND = dict(opening=lambda t, D, s: opening(t, D), closing=lambda t, D, s: closing(t, D), anchor=anchor, east=east, road=road, advice=advice, shelter=shelter, statement=statement, corridor=corridor, weather=weather, tram=tram, water=water, prices=prices, market=market, stadium=stadium)
WIPE = {'advice', 'weather', 'tram', 'prices', 'stadium', 'closing'}; UP, DOWN = SHOTS[1]['a'] + .3, SHOTS[-1]['a']
def scene(i, t): s = SHOTS[i]; return KIND[s['kind']](t, s['b'] - s['a'], s)
def frame(f):
    global NOW
    NOW = f / FPS; i = max(k for k, s in enumerate(SHOTS) if F(s['a']) <= f); s = SHOTS[i]; t = (f - F(s['a'])) / FPS; im = scene(i, t); wipe = i and (s['kind'] in WIPE or i == 1 or (s['kind'] == 'anchor' and SHOTS[i - 1]['kind'] == 'stadium'))
    if wipe and t < .44:      # a petrol bar with an amber edge carries the next subject in
        x = int(-420 + (W + 840) * ease(t / .44)); old = scene(i - 1, SHOTS[i - 1]['b'] - SHOTS[i - 1]['a'] + t); im[:, max(0, x):] = old[:, max(0, x):]; box(im, x - 400, 0, 400, H, PETROL); box(im, x - 12, 0, 12, H, AMBER)
    if s['kind'] not in ('opening', 'closing'): logo(im, 1690, 70, 52, .92 * ease((NOW - UP) / .5))
    k = out((NOW - UP) / .4) * (1 - ease((NOW - DOWN) / .4))
    if k > 0: y = H - TICKER * k; box(im, 0, y, W, TICKER, INK); box(im, 0, y, W, 3, PETROL * 1.7); box(im, 0, y, 196, TICKER, AMBER); m = text('21:14', 52, 1.4); put(im, m, 98 - m.shape[1] / 2, y + TICKER / 2 - m.shape[0] * .545, INK)
    r = np.random.default_rng(f); a, b = r.integers(0, 200, 2); return im + GRAIN[a:a + H, b:b + W] * (.0075 if s['kind'] in ('anchor', 'road', 'shelter', 'corridor', 'tram', 'market', 'stadium') else .0022)

# the line of small print. It is not in the film: the television draws it, and it changes every time the bulletin comes round
SMALL = [('Curfew from 22:00', 'Weir Bridge closed', 'Shelter Harrow Street: ' + h, 'Schools stay closed until further notice', 'Tram line 5 ends at Mill Square', 'A vaccine transport to the city hospital is overdue', 'Library: no late fees this month', 'Lost dog, grey, answers to Biscuit, Mill Square') for h in ('places available', 'full', 'no contact since 19:40')]
def small(i):
    ms = [text(q, 44, .7) for q in SMALL[i]]; w = 8192; gap = (w - sum(m.shape[1] for m in ms)) / len(ms); assert gap > 60, gap; a = np.zeros((64, w, 3), np.float32); x = gap / 2
    for m in ms: put(a, m, x, 32 - m.shape[0] * .545, (1, 1, 1)); x += m.shape[1]; box(a, x + gap / 2 - 6, 27, 11, 11, (1, 1, 1)); x += gap
    return a[..., 0]
SPEED = 170.
def with_ticker(im, f, line):
    a = min(1., max(0., (f / FPS - UP - .4) / .4)) * (1 - min(1., max(0., (f / FPS - DOWN) / .2)));
    if a <= 0: return im
    im = im.copy(); w = W - 214; x = ((f / FPS - UP) * SPEED - w * .55) % 8192; k = np.arange(w) + x; j = np.floor(k).astype(int); r = (k - j).astype(np.float32); m = line[:, j % 8192] * (1 - r) + line[:, (j + 1) % 8192] * r; m *= np.clip((np.arange(w) - 0) / 40, 0, 1); put(im, m, 214, H - TICKER + 11, PAPER, a); return im
if STEP == 'ticker':
    for i in range(3): a = small(i); b = oiio.ImageBuf(np.ascontiguousarray((a[..., None] * 255 + .5).astype(np.uint8))); b.write(f'{A[4]}/Civic9_Ticker_{i + 1}.png', 'uint8'); print('## ticker', i, a.shape)
    print('## up', UP, 'down', DOWN)
if STEP == 'frames':
    line = small(0); os.makedirs(f'{WORK}/p', exist_ok=True)
    import time; i, n = map(int, A[4:6]); os.makedirs(f'{WORK}/f', exist_ok=True); t0 = time.time(); todo = range(TOTAL)[i::n] if len(A) < 8 else range(int(A[6]), int(A[7]))[i::n]
    for f in todo: im = frame(f); save(im, f'{WORK}/f/{f:05d}.jpg'); save(with_ticker(im, f, line), f'{WORK}/p/{f:05d}.jpg')
    print('##', i, len(todo), 'pictures', round((time.time() - t0) / max(1, len(todo)), 3), 's each')
if STEP == 'look':
    fs = [int(float(q) * FPS) for q in A[4].split(',')]; line = small(1); ims = [size(with_ticker(frame(min(f, TOTAL - 1)), f, line), 960, 540) for f in fs]; k = 2 if len(ims) < 7 else 3; ims += [ims[0] * 0] * (-len(ims) % k); save(np.concatenate([np.concatenate(ims[r:r + k], 1) for r in range(0, len(ims), k)], 0), A[5])
