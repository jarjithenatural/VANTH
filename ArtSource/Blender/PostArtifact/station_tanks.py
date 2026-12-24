"""Memory Station: the two pressure tanks beside the bridge, as worn steel. Shape, size and place are those of the first model.
   blender -b --factory-startup --python station_tanks.py -- <project root> [tex] [mesh]
Writes Sta_Tank_Color/Normal/Mask (4096, one set for both tanks) and Sta_Tanks.fbx (Tank_1, Tank_2; origin: world).
The sheet is unrolled: across = once around (middle column = the crown), down = along the tank, pole to pole of the longer one.
The shorter tank skips a piece in the middle, and the jump lies under a weld.
Scans: Metal046B, Metal053C (ambientCG, CC0). Everything else is made here."""
import sys, os, math, zipfile, tempfile, time, numpy as np
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
A = sys.argv[sys.argv.index('--') + 1:]; ROOT = A[0]; WHAT = set(A[1:]) or {'tex', 'mesh'}; t0 = time.time()
RAD, CAP, Y, Z = 1.12, .42, 294.55, 1.72                 # radius, depth of a head, axis
TANKS = (('Tank_1', 27.3, 4.6), ('Tank_2', 35.4, 5.4))   # name, middle, length
q = [math.pi / 2 * i / 400 for i in range(401)]
HEAD = sum(math.hypot(RAD * (math.sin(b) - math.sin(a)), CAP * (math.cos(b) - math.cos(a))) for a, b in zip(q, q[1:]))   # from the pole to the shell, over the curve
FULL = 2 * HEAD + TANKS[1][2] - 2 * CAP; SHORT = 2 * HEAD + TANKS[0][2] - 2 * CAP

if 'tex' in WHAT:
    keep = sys.argv; sys.argv = ['x', '--', ROOT, 'none']; import station_textures as st; sys.argv = keep
    from station_textures import spec, rank, blur, lines, load, save
    N = 4096; PX, PY = 2 * math.pi * RAD / N, FULL / N; F = np.float32
    u = ((np.arange(N) + .5) / N)[None, :].astype(F); s = ((np.arange(N) + .5) * PY)[:, None].astype(F)
    end = np.minimum(s, FULL - s)                         # metres from the nearer pole
    # a head stands upright: there water runs straight down its face, not around the pole. So whatever is stained, spotted or
    # scratched on it is laid on from the front, by the true place on its face (out: from the axis, sideways and up)
    qs = np.linspace(0, math.pi / 2, 2000); ds = np.concatenate([[0], np.cumsum(np.hypot(RAD * np.diff(np.sin(qs)), CAP * np.diff(np.cos(qs))))])
    out = np.interp(end[:, 0], ds, RAD * np.sin(qs)).astype(F)[:, None]; side = out * np.sin((u - .5) * 2 * math.pi); up = out * np.cos((u - .5) * 2 * math.pi)
    ang = np.degrees(np.arccos(np.clip(up / RAD, -1, 1))).astype(F)                      # by height: 0 on the crown, 180 underneath
    HR = np.nonzero(end[:, 0] < HEAD * .97)[0]
    def face(a):
        gx = (N / 2 - up[HR] / PX) % N; gy = (N * np.where(HR < N // 2, .3, .7)[:, None] + side[HR] / PY) % N; x0 = gx.astype(int) % N; y0 = gy.astype(int) % N; fx = (gx - np.floor(gx)).astype(F); fy = (gy - np.floor(gy)).astype(F); x1 = (x0 + 1) % N; y1 = (y0 + 1) % N
        k = (1 - step(end[HR], HEAD * .68, HEAD * .96)).astype(F); b = a.copy()
        if a.ndim == 3: fx, fy, k = fx[..., None], fy[..., None], k[..., None]
        b[HR] = a[HR] * (1 - k) + ((a[y0, x0] * (1 - fx) + a[y0, x1] * fx) * (1 - fy) + (a[y1, x0] * (1 - fx) + a[y1, x1] * fx) * fy) * k; return b
    spun = lambda a: (lambda k: a * (1 - k) + a[:, :1] * k)((1 - step(out, .30, .95)).astype(F))      # turned on a lathe: whole rings towards the pole
    step = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1)).astype(F)
    noise = lambda *a, **k: spec(N, *a, **k).astype(F)
    # ---- scans, pixel for pixel
    def scan(name, kinds):
        with tempfile.TemporaryDirectory() as td:
            z = zipfile.ZipFile(f'{ROOT}/Handoff/downloads_cc0/ambientcg/{name}_2K-JPG.zip')
            return [load(z.extract(f'{name}_2K-JPG_{k}.jpg', td)).astype(F) for k in kinds]
    c46, r46, n46 = scan('Metal046B', ('Color', 'Roughness', 'NormalGL')); c53, r53 = scan('Metal053C', ('Color', 'Roughness'))
    two = lambda a: np.tile(a, (2, 2) + (1,) * (a.ndim - 2))
    patch = two((r46[..., 0] - r46[..., 0].mean()) / r46[..., 0].std()); fleck = two((c46.mean(2) - c46.mean()) / c46.mean(2).std()); patch, fleck = face(patch), face(fleck)
    fold = np.minimum(np.arange(N), N - 1 - np.arange(N)); turn = lambda a: a.swapaxes(0, 1)[np.arange(N) % 2048][:, fold % 2048]      # its runs fall away from the crown, down both flanks
    rc = face(turn(c53)); rs = face(rank(turn(c53[..., 0] - c53[..., 2]) + .02 * noise(40, .5, 71)).astype(F)); rr = face(turn(r53[..., 0]))
    # ---- welds: heads to shell, two around the middle, one along each course
    jog = .0016 * noise(6, 1.2, 72)
    HW, M0, M1 = HEAD + .055, SHORT / 2, FULL - SHORT / 2
    around = np.minimum.reduce([np.abs(s - HW + jog), np.abs(FULL - s - HW + jog), np.abs(s - M0 + 0 * jog), np.abs(s - M1 + 0 * jog)])
    long_ = np.full((N, N), 9., F)
    for at, a, b in ((.285, HW, M0), (.700, M0, M1), (.655, M1, FULL - HW)):
        d = np.abs(u - at) * 2 * math.pi * RAD; inside = (s > a) & (s < b); long_ = np.where(inside, np.minimum(long_, np.hypot(d, 0) + np.abs(jog)), long_)
    weld = np.minimum(around, long_); run = np.where(around < long_, u * 2 * math.pi * RAD, s); W = .0065
    bead = np.sqrt(np.clip(1 - (weld / W) ** 2, 0, 1)); ripple = .5 + .5 * np.sin(2 * math.pi * (run / .0062 + .55 * (weld / W) ** 2 + .25 * noise(300, .3, 73) * .4))
    ground = 1 - step(weld + .006 * noise(30, .7, 74), .030, .058)                     # the grinder went along both sides of every seam
    # ---- grain: rolled around the shell, spun around the heads; the grinder went across it
    grain = spun(noise(420, .15, 75, 34., 1., 1700)); coarse = spun(noise(90, .35, 76, 60., 1.)); cross = noise(420, .15, 77, 1., 22., 1700)
    g = grain * (1 - ground) + cross * ground
    course = np.where(s < HW, .4, np.where(s < M0, -.5, np.where(s < M1, .9, np.where(s < FULL - HW, -.1, -.6)))).astype(F)                # every plate came out of another batch
    cloud = face(noise(2.2, 1.1, 78)); wave = face(noise(9, 1.5, 79, 1.3, 1., 90))
    scr = np.clip(blur(lines(N, 700, 80, 60, 620), .55), 0, 1).astype(F) + .6 * np.clip(blur(lines(N, 90, 81, 400, 1500), .8), 0, 1).astype(F)
    scr = face(scr)
    # ---- dirt that ran down, and rust: where water stays (seams, saddles, underneath), and in a few freckles
    drip = face(rank(noise(30, .45, 82, 34., 1.)).astype(F)); fade = face(rank(noise(3, .8, 83, 1.4, 1.)).astype(F)); falls = step(ang, 14, 50) * (1 - step(ang, 120, 172) * .6)
    dirt = np.clip((drip - .60) * 2.6, 0, 1) * np.clip(fade * 1.9 - .75, 0, 1) * falls; dirt = np.maximum(dirt, .55 * step(ang + 9 * cloud, 128, 176))
    seat = step(end, HEAD + .40, HEAD + .60) * (1 - step(end, HEAD + .84, HEAD + 1.02)) * step(ang, 118, 136)                                   # over the saddles
    share = .005 + .035 * np.exp(-weld / .022) + .20 * seat + .13 * step(ang + 8 * cloud, 140, 178) + .06 * dirt + .02 * step(cloud, 1.4, 2.4)
    rust = np.clip((rs - (1 - share)) / .018 + .5, 0, 1).astype(F); halo = np.clip((rs - (1 - share * 2.6)) / .16, 0, 1).astype(F) * (1 - rust)
    # ---- colour (this is what the steel mirrors, so it stays close to grey)
    base = .600 + .016 * course + .016 * cloud + .013 * grain * (1 - ground) + .010 * cross * ground + .018 * np.clip(fleck, -2, 3) - .010 * coarse + .030 * ground
    col = base[..., None] * np.array([1.0, .987, .962], F)
    heat = lambda a, b, c: np.exp(-((weld - b + .0025 * cloud) / c) ** 2)[..., None] * a
    mixc = lambda col, k, c: col * (1 - k) + np.array(c, F) * k
    old = (.75 + .25 * noise(5, .8, 84))[..., None].clip(.3, 1)
    col = mixc(col, heat(.42, .013, .0055) * old, (.70, .56, .34)); col = mixc(col, heat(.40, .0215, .0050) * old, (.46, .34, .36)); col = mixc(col, heat(.36, .0305, .0065) * old, (.40, .47, .60))
    col = col * (1 - .16 * bead[..., None] * (1 - ripple[..., None])); col = mixc(col, .30 * scr[..., None].clip(0, 1), (.80, .79, .77))
    col = col * (1 - dirt[..., None] * np.array([.42, .47, .56], F)); col = mixc(col, .50 * halo[..., None], (.40, .27, .17)); col = col * (1 - rust[..., None]) + (rc * np.array([.50, .50, .50], F)) * rust[..., None]
    toe = np.exp(-((weld - W) / .0022) ** 2); col *= 1 - .35 * toe[..., None]
    # ---- roughness, metal
    rough = .455 + .030 * patch.clip(-2, 3) + .030 * cloud - .025 * course + .016 * g + .020 * coarse - .055 * ground + .05 * scr.clip(0, 1) + .19 * dirt + .16 * halo
    rough = rough * (1 - rust) + (.72 + .16 * rr) * rust; rough = rough.clip(.33, .95)
    metal = (1 - .55 * dirt - .55 * halo) * (1 - rust) + .06 * rust; ao = 1 - .30 * toe - .10 * rust
    # ---- relief: seen in what the steel mirrors. Heights in metres
    h = .00055 * wave + .0013 * bead * (.82 + .18 * ripple) - .0011 * np.exp(-(weld / .055) ** 2) + .00016 * rust * (rr - .3)
    r = np.random.default_rng(85)
    for _ in range(9):                                                                 # a few old knocks
        cx, cy, w = r.uniform(.16, .84), r.uniform(.9, FULL - .9), r.uniform(.035, .10); dx = (u - cx) * 2 * math.pi * RAD; dy = s - cy; h -= r.uniform(.0008, .0020) * np.exp(-(dx * dx + dy * dy * r.uniform(.6, 1.6)) / (w * w))
    sx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * PX); sy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) / (2 * PY)
    nn = face(two(n46)); clean_ = (1 - rust); sx -= .9 * (nn[..., 0] - nn[..., 0].mean()); sy -= .9 * (nn[..., 1] - nn[..., 1].mean())
    sy += .020 * grain * (1 - ground) * clean_; sx += .020 * cross * ground * clean_; sy += .10 * (np.roll(scr, 1, 0) - np.roll(scr, -1, 0)); z = 1 / np.sqrt(1 + sx * sx + sy * sy)
    dither = lambda a: a + (np.random.default_rng(86).random(a.shape, dtype=F) - .5) / 255
    save('Sta_Tank_Color', col, 'jpg'); save('Sta_Tank_Normal', dither(np.dstack([-sx * z * .5 + .5, -sy * z * .5 + .5, z * .5 + .5]))); save('Sta_Tank_Mask', np.dstack([metal, ao, np.full((N, N), .5, F), 1 - rough]))
    print(f'rust {rust.mean() * 100:.1f} % ({rust[:, int(N * .22):int(N * .42)].mean() * 100:.1f} % on the flank), roughness {rough.mean():.2f}, slopes {np.sqrt((sx * sx + sy * sy).mean()):.3f}, {time.time() - t0:.0f} s')

if 'mesh' in WHAT:
    from stkit import *
    OUT = ROOT + '/Assets/PostArtifact/Station/Models/Sta_Tanks.fbx'; fresh(); O = []
    for name, cx, ln in TANKS:
        m = Mod(name); k = ln / 2 - CAP; total = 2 * HEAD + 2 * k; ring = []          # (along, radius, normal along, normal out, metres over the curve)
        for i in range(17):
            a = math.pi / 2 * (i / 16) ** .85; na, nr = math.cos(a) / CAP, math.sin(a) / RAD; l = math.hypot(na, nr)
            d = sum(math.hypot(RAD * (math.sin(y) - math.sin(x)), CAP * (math.cos(y) - math.cos(x))) for x, y in zip(*(lambda t: (t, t[1:]))([a * j / 200 for j in range(201)])))
            ring.append((-k - CAP * math.cos(a), RAD * math.sin(a), -na / l, nr / l, d))
        left = ring + [(-k * (1 - j / 4), RAD, 0., 1., HEAD + k * j / 4) for j in range(1, 5)]
        right = [(-x, r_, -na, nr, total - d) for x, r_, na, nr, d in left[::-1]]
        SEG = 96
        for half, shift in ((left, 0.), (right, FULL - total)):
            m.part(.5)
            for (x0, r0, a0, n0, d0), (x1, r1, a1, n1, d1) in zip(half, half[1:]):
                for i in range(SEG):
                    p, w = i / SEG, (i + 1) / SEG; P, Nn, U = [], [], []
                    for f, (x, rr_, na, nr, d) in ((p, (x0, r0, a0, n0, d0)), (w, (x0, r0, a0, n0, d0)), (w, (x1, r1, a1, n1, d1)), (p, (x1, r1, a1, n1, d1))):
                        t = (f - .5) * 2 * math.pi; P.append((cx + x, Y + rr_ * math.sin(t), Z + rr_ * math.cos(t))); Nn.append((na, nr * math.sin(t), nr * math.cos(t))); U.append((f, 1 - (d + shift) / FULL))
                    m.poly(P, Nn, U, 'tank')
        for x in (cx - ln * .28, cx + ln * .28): m.box(x - .10, x + .10, Y - .85, Y + .85, 0, .95, 'plain', .01, '-z')
        o = m.build(ao=False); lmuv(o); O.append(o); print(name, tris(o), 'tris', [round(v, 3) for v in o.dimensions])
    save(O, OUT); print('tanks', round(time.time() - t0, 1), 's')
