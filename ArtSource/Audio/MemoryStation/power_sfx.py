"""Memory Station sounds, second set: the two machines and their coupling, switches and relays, the generator of Room 380, the lift.

Cut from CC0 recordings (listed in Assets/Audio/MemoryStation/CREDITS.md) and layered with synthesized weight and resonance.
Uses the tools of station_sfx.py without running it: nothing the first set made is touched. Run with Blender's python (numpy only):

    python -I power_sfx.py <project root>
"""
import ast, os, sys, wave
import numpy as np

here = os.path.dirname(os.path.abspath(__file__)); src = open(os.path.join(here, 'station_sfx.py'), encoding='utf8').read(); tools = {'__name__': 'tools'}
want = ('ROOT', 'SRC', 'OUT', 'SR', 'R', 'EDGES', 'BANDS', 'EDGES, BANDS')
for n in ast.parse(src).body:
    names = [ast.unparse(t).strip('()') for t in n.targets] if isinstance(n, ast.Assign) else []
    if isinstance(n, (ast.Import, ast.ImportFrom, ast.FunctionDef)) or any(k in want for k in names): exec(compile(ast.Module([n], []), 'station_sfx.py', 'exec'), tools)
globals().update({k: v for k, v in tools.items() if not k.startswith('__')})
R = tools['R'] = np.random.default_rng(3801); OUT = tools['OUT'] = os.path.join(sys.argv[1], 'Assets', 'Audio', 'MemoryStation', 'Power')
usc = lambda n: read('archive_org_usc/' + n + '.wav'); fsd = lambda n: read(f'fsd50k_cc0/{n}.wav')


def mean(x, n):
    """Running mean over n samples, the same length as x."""
    c = np.cumsum(np.concatenate([[0.], np.pad(x, (n // 2, n - n // 2 - 1), 'edge')])); return (c[n:] - c[:-n]) / n


def steady(a, length, x=1.0, even=.7, start=None, over=1.):
    """A loop: the calmest stretch of a recording, its end faded into its beginning, its slow swelling evened out."""
    n, f, w = int(length * SR), int(x * SR), SR // 10; a = a if len(a) > n + f + SR // 2 else np.concatenate([a, a[::-1], a]); e = 10 * np.log10(mean(a * a, w)[::w] + 1e-12); m = (n + f) // w + 1
    s = start if start is not None else min(range(2, len(e) - m - 1, 2), key=lambda i: e[i:i + m].std() + .15 * abs(np.median(e) - e[i:i + m].mean())) * w / SR
    y = a[int(s * SR):int(s * SR) + n + f].copy(); k = int(SR * over); g = np.sqrt(np.maximum(mean(np.pad(y * y, k // 2, 'reflect'), k)[k // 2:k // 2 + len(y)], 0)) + 1e-9; y *= (g.mean() / g) ** even
    t = np.linspace(0, np.pi / 2, f); o = y[:n].copy(); o[:f] = y[:f] * np.sin(t) + y[n:n + f] * np.cos(t); return o


def around(x, target, most=10.):
    """shape() for a loop: worked on as a ring, so its ends still meet."""
    F = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR); g = np.zeros(6)
    for _ in range(5):
        P = np.abs(F * 10 ** (np.interp(np.log(f + 1), np.log(BANDS), g) / 20)) ** 2; now = np.array([10 * np.log10(P[(f >= l) & (f < h)].sum() / P.sum() + 1e-9) for l, h in zip(EDGES, EDGES[1:])]); g = np.clip(g + (np.array(target) - now) * .8, -most, most)
    return np.fft.irfft(F * 10 ** (np.interp(np.log(f + 1), np.log(BANDS), g) / 20) * (f > 32), len(x))


def ring(x, r):
    """Pitch of a loop, still a loop."""
    n = int(len(x) / r); F = np.fft.rfft(x); G = np.zeros(n // 2 + 1, complex); m = min(len(F), len(G)); G[:m] = F[:m]; return np.fft.irfft(G, n) * (n / len(x))


def keep(name, x, db):
    """Writes a loop: no fades, loudness over its whole length."""
    y = biquad(hp(np.tile(x, 2), 60), 'hs', 1700, .7, 4)[len(x):]; x = x * 10 ** (db / 20) / np.sqrt((y * y).mean()); p = np.abs(x).max()
    if p > .8: x = np.where(np.abs(x) > .64, np.sign(x) * (.64 + .25 * np.tanh((np.abs(x) - .64) / .25)), x)
    os.makedirs(OUT, exist_ok=True)
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32767 + R.uniform(-.5, .5, len(x))).astype('<i2').tobytes())
    e = [20 * np.log10(np.sqrt((x[i:i + SR // 5] ** 2).mean()) + 1e-9) for i in range(0, len(x) - SR // 5, SR // 5)]
    print(f'{name:24s}{len(x) / SR:5.2f} s  peak {np.abs(x).max():.2f}  loop, level swings {np.ptp(e):.1f} dB, seam {abs(x[0] - x[-1]) / (np.abs(np.diff(x)).max() + 1e-9):.2f} of its own largest step')


def tone(freqs, amps, length, wob=0.):
    """Mains hum and the like, a whole number of turns in the length."""
    t = np.arange(int(length * SR)) / SR; return sum(a * np.sin(2 * np.pi * round(f * length) / length * t + i * 1.7 + wob * np.sin(2 * np.pi * 2 / length * t + i)) for i, (f, a) in enumerate(zip(freqs, amps)))


def buzz(length, decay): t = np.arange(int(length * SR)) / SR; return sum(a * np.sin(2 * np.pi * f * t + f) for f, a in ((100, 1), (200, .6), (300, .5), (500, .3), (700, .18), (1100, .08))) * np.exp(-t / decay) * np.minimum(1, t / .004)


# ---------------------------------------------------------------- the recordings
DRUM = usc('MACHInd_Large machine cycle; turning drum or dryer_CS_USC'); PRESS = usc('MACHInd_Old printing press; no motor noise_CS_USC'); POUND = usc('MACHInd_Metallic pounding in factory_CS_USC')
BEAR = usc('MOTRComb-BROKEN_Car bearing knocking_CS_USC') if os.path.exists(os.path.join(SRC, 'archive_org_usc', 'MOTRComb-BROKEN_Car bearing knocking_CS_USC.wav')) else None
import glob
def find(part): p = glob.glob(os.path.join(SRC, 'archive_org_usc', '*' + part + '*.wav')); assert p, part; return read(os.path.relpath(sorted(p)[0], SRC))
if BEAR is None: BEAR = find('bearing')
GENB, GENS, HUM, VARI = find('Generator building'), find('industrial generator starting'), find('Steady Machine with Hum'), find('Vari-Speed')
CLIK, LOCK, SWCH = clean(find('MECHClik'), 1.5, .05), clean(find('MECHLock'), 1.5, .05), clean(find('MECHSwtch'), 1.5, .05)
BOX, EDOOR, SLID = clean(find('DOORSlid'), 1.5, .1), clean(find('DOORMetl_Elev'), 1.6, .1), clean(find('Sliding Metal Door Closes'), 1.4, .15)
SCHL, HAMM, LEVR, CLNK, GATE, SMAL = clean(fsd(117556), 1.3, .15), clean(fsd(146257), 1.3, .15), clean(fsd(94131), 1.5, .1), clean(fsd(383828), 1.4, .12), clean(fsd(363241), 1.4, .15), clean(fsd(395041), 1.5, .1)
LIFT = fsd(166698)
print({k: round(len(v) / SR, 1) for k, v in dict(DRUM=DRUM, BEAR=BEAR, GENB=GENB, GENS=GENS, HUM=HUM, VARI=VARI, SLID=SLID, HAMM=HAMM, LIFT=LIFT).items()})
IRON = np.array([212., 341., 517., 783., 1130., 1620., 2310., 3180.]); IRON_T = np.array([1.1, .9, .75, .55, .42, .3, .2, .14]); IRON_A = np.array([1., .8, .75, .5, .4, .25, .15, .08])     # a heavy casting
SHEET = np.array([88., 131., 176., 243., 318., 422., 560., 760.]); SHEET_T = np.array([1.3, 1.1, 1., .8, .65, .5, .35, .25]); SHEET_A = np.array([1., .9, .8, .6, .5, .35, .22, .12])       # a door of folded sheet
rms = lambda a: np.sqrt((a * a).mean())
top = lambda a: int(np.argmax(mean(np.abs(a), 240))) / SR


# ---------------------------------------------------------------- the two machines
keep('Machine_Hum', around(steady(ring(DRUM, .92), 9., 1., .8, None, .3) / rms(DRUM) + .7 * steady(ring(GENB, .8), 9., 1., .6) / rms(GENB), (-2.8, -5, -9.5, -15, -22, -32)), -25)
keep('Machine_Rattle', around(steady(BEAR, 7., .8, .5), (-13, -7, -4, -6.5, -12, -22)), -25)
for i in range(3):       # each half turn: the weight in the drum passes its lowest point
    x = mix(.62, (0, at(thud(74, 47, .085, .5), -17)), (.004, at(lp(pitch(hit(PRESS, 9.82, .3, .22), R.uniform(.62, .7)), 1500), -22)), (.012, at(plate(IRON * .5, IRON_T * .5, IRON_A, .5, .007), -29)), (.05, at(lp(pitch(hit(PRESS, (22.05, 9.82, 27.10)[i], .22, .16), .8), 2600), -31)))
    save(f'Machine_Beat_{i + 1:02d}', shape(x, (-2.6, -5, -9, -14, -21, -32), 7), -18)
for i, (a, t, r) in enumerate([(PRESS, 41.54, .72), (PRESS, 27.10, .80), (PRESS, 13.44, .74), (PRESS, 22.05, .66), (SMAL, 4.27, .62), (SMAL, .73, .60)]):      # when it stumbles
    x = mix(.5, (0, at(pitch(hit(a, t, .3, .22), r), -19)), (.002, at(plate(IRON * R.uniform(.9, 1.15), IRON_T * .45, IRON_A, .42, .003), -25)), (0, at(thud(120, 70, .05, .3), -25))); save(f'Machine_Knock_{i + 1:02d}', shape(x, own((-10, -5.5, -4.5, -8, -14, -24)), 8), -20)

# ---------------------------------------------------------------- hands on levers
for i, (a, t) in enumerate([(CLIK, 12.71), (CLIK, 15.85), (CLIK, 10.52), (LOCK, 7.61), (LOCK, 10.21)]):       # the regulator, click by click
    save(f'Detent_{i + 1:02d}', shape(mix(.16, (0, at(pitch(hit(a, t, .11, .08), R.uniform(.62, .74)), -20)), (0, at(thud(210, 140, .018, .12), -26)), (.001, at(plate(IRON * 1.8, IRON_T * .14, IRON_A, .13, .002), -29))), own((-20, -9, -5, -5, -10, -20))), -25)
sw = lambda t, r=1.: pitch(hit(SWCH, t, .14, .1), r)
save('Lever_Throw', mix(.7, (0, at(pitch(hit(LEVR, .10, .3, .2), .82), -25)), (.17, at(pitch(cut(BOX, 5.40, .3, .004, .22), .9), -22)), (.24, at(pitch(hit(LOCK, 24.29, .12, .09), .55), -19)), (.24, at(thud(150, 80, .05, .3), -21)), (.243, at(plate(IRON, IRON_T * .3, IRON_A, .4, .003), -26))), -20)
save('Lever_Back', mix(.7, (0, at(pitch(hit(LOCK, 2.95, .12, .09), .6), -24)), (.15, at(pitch(hit(LEVR, .10, .3, .2), .74), -27)), (.25, at(pitch(hit(LOCK, 22.15, .12, .09), .48), -20)), (.25, at(thud(130, 70, .055, .3), -21)), (.253, at(plate(IRON * .9, IRON_T * .3, IRON_A, .4, .004), -27))), -21)
save('Lever_Refuse', shape(mix(.6, (0, at(pitch(hit(LOCK, 5.80, .1, .08), .55), -25)), (.08, at(thud(170, 95, .035, .25), -20)), (.082, at(lp(pitch(hit(SMAL, 7.06, .2, .15), .8), 1800), -22)), (.21, at(pitch(hit(LOCK, 23.36, .1, .08), .5), -29)), (.27, at(thud(150, 90, .03, .2), -28))), (-11, -4.5, -5, -9, -15, -26), 7), -22)
save('Button', mix(.3, (0, at(sw(1.58, .85), -24)), (.002, at(thud(240, 150, .02, .12), -28)), (.11, at(sw(3.11, .95), -30))), -24)

# ---------------------------------------------------------------- the coupling
def teeth():
    t, x, gap = 0., [], .052
    for k in range(9):
        a, q = [(PRESS, 19.61), (PRESS, 6.28), (PRESS, 14.18), (SMAL, 6.13), (PRESS, 3.68)][k % 5]; v = -19 - 1.2 * k + R.uniform(-1.5, 1.5)
        x += [(t, at(pitch(hit(a, q, .14, .11), R.uniform(.62, .78)), v)), (t, at(plate(IRON * R.uniform(.95, 1.1), IRON_T * .35, IRON_A, .3, .002), v - 4)), (t, at(thud(160, 90, .03, .15), v - 3))]; t += gap * R.uniform(.8, 1.3) * (1 + k * .06)
    return x
save('Clutch_Grind', shape(mix(1.15, *teeth(), (.02, at(hp(lp(R.normal(0, 1, int(.5 * SR)), 1500), 500) * np.exp(-np.linspace(0, 4, int(.5 * SR))), -31))), (-10, -5, -4.5, -6.5, -12, -22), 7), -19)
save('Clutch_Engage', shape(mix(3.0,
    (0, at(pitch(cut(SCHL, 2.47, .5, .004, .3), .82), -14)), (.002, at(pitch(hit(HAMM, top(HAMM), 1.2, .9), .70), -17)), (.002, at(thud(92, 41, .17, .9), -13)),           # one blow: the teeth are home
    (.004, at(plate(IRON * .72, IRON_T * 2.1, IRON_A, 2.4, .004), -21)), (.075, at(pitch(cut(BOX, 4.27, .3, .004, .2), .7), -21)), (.11, at(plate(SHEET * .7, SHEET_T * 1.8, SHEET_A, 2.2, .012), -25)),
    (.36, at(lp(pitch(hit(PRESS, 27.10, .25, .18), .6), 1800), -29)), (.62, at(lp(pitch(hit(PRESS, 22.05, .25, .18), .55), 1500), -33))), (-3.2, -5, -7.5, -11, -17, -27), 7), -15)

# ---------------------------------------------------------------- electricity
save('Contactor', shape(mix(1.6, (0, at(pitch(hit(SWCH, 4.45, .16, .12), .42), -16)), (.001, at(thud(135, 58, .075, .5), -15)), (.002, at(pitch(cut(BOX, 3.44, .22, .004, .15), .85), -18)), (.003, at(plate(SHEET, SHEET_T * .8, SHEET_A, 1.1, .005), -23)), (.024, at(pitch(hit(LOCK, 31.94, .1, .08), .5), -21)), (.02, at(buzz(1.4, .26), -31))), (-5.5, -5, -6, -8.5, -13.5, -23), 7), -16.5)
for i, (t, r) in enumerate([(4.45, .60), (2.29, .55), (3.83, .62)]): save(f'Relay_{i + 1:02d}', shape(mix(.5, (0, at(sw(t, r), -20)), (.001, at(thud(190, 105, .03, .2), -22)), (.002, at(plate(SHEET * 1.7, SHEET_T * .3, SHEET_A, .4, .003), -28)), (.018, at(sw(1.58, .7), -29))), own((-13, -6, -5, -6, -11, -20)), 7), -20)
save('Transfer_Throw', shape(mix(1.7, (0, at(pitch(hit(LEVR, .10, .35, .25), .62), -25)), (.12, at(lp(pitch(cut(BOX, .22, .5, .02, .3), 1.1), 1600), -27)),
    *[(.50 + .013 * k, at(pitch(hit(LOCK, t, .14, .1), .42 + .04 * k), -18)) for k, t in enumerate((24.29, 22.15, 25.68))], (.50, at(thud(120, 52, .10, .6), -15)), (.503, at(pitch(hit(HAMM, top(HAMM), .7, .5), .95), -21)), (.505, at(plate(SHEET * 1.1, SHEET_T, SHEET_A, 1.1, .005), -23)), (.52, at(buzz(.9, .11), -27))), (-6, -5, -5.5, -8, -13, -22), 7), -16.5)

# ---------------------------------------------------------------- the generator of Room 380
keep('Generator_Hum', around(steady(GENB, 9., 1.2) / 1. + .35 * tone((50, 100, 150, 200, 300), (.5, 1, .3, .35, .16), 9., .25) * np.sqrt((GENB ** 2).mean()) * 1.4, (-3.5, -4.6, -8, -13, -20, -30)), -23)
keep('Generator_Whine', around(steady(HUM, 7.) / np.sqrt((HUM ** 2).mean()) * .5 + tone((384, 768, 1152, 1536, 2304), (1, .55, .28, .16, .06), 7., .5) * (1 + .12 * np.sin(2 * np.pi * 3 * np.arange(int(7. * SR)) / (7. * SR))), (-22, -4, -5, -11, -22, -34)), -28)
gs = steady(GENS, 6., .5, .2, .6); env = np.interp(np.arange(len(gs)) / SR, (0, .25, 1.6, 4.0, 6.), (0, 1, .8, .35, 0))
save('Generator_Start', shape(mix(6.4, (0, at(pitch(hit(SWCH, 4.45, .16, .12), .40), -17)), (.001, at(thud(130, 52, .09, .6), -15)), (.003, at(plate(SHEET * .8, SHEET_T, SHEET_A, 1.2, .006), -23)), (.03, at(pitch(hit(HAMM, top(HAMM), .8, .6), .6), -24)), (.02, at(buzz(3.4, 1.0), -25)), (.06, at(gs * env, -22))), (-4.5, -5, -6.5, -10, -16, -26), 7), -17)

# ---------------------------------------------------------------- the lift
keep('Lift_Motor', around(steady(LIFT, 6., 1., .8, 14.6) / np.sqrt((LIFT ** 2).mean()) + .5 * steady(VARI, 6., .8, .8) / np.sqrt((VARI ** 2).mean()), (-4, -4.5, -7.5, -12, -19, -30)), -25)
def doors(close):
    T = 4.2; t = np.arange(int(T * SR)) / SR; v = np.clip(6 * (t / T) * (1 - t / T) / 1.5, 0, 1); roll = steady(BOX[int(.2 * SR):int(1.9 * SR)], .9, .3, .8, 0.); roll = np.tile(roll, 6)[:len(t)]; chain = steady(EDOOR, 2.2, .4, .5); chain = np.tile(chain, 3)[:len(t)]
    L = [(0, at(pitch(hit(LOCK, 24.29, .12, .09), .45), -24)), (.03, at(pitch(cut(EDOOR, 7.77, 1.2, .01, .7), .9), -21)), (.05, at(thud(110, 60, .08, .4), -21)), (.04, at(lp(roll, 1500) * v ** .8, -25)), (.04, at(chain * v ** .7, -27)), (.04, at(hp(lp(pitch(SLID, .8)[:len(t)] if len(SLID) > len(t) * .8 else np.resize(pitch(SLID, .8), len(t)), 2600), 200) * v, -30))]
    for q, d in ((.9, -29), (1.6, -30), (2.35, -28.5), (3.1, -30)): L.append((q + R.uniform(-.05, .05), at(lp(pitch(hit(SMAL, (4.27, 6.13, .73)[int(q) % 3], .16, .12), .7), 2200), d)))           # over the joints of the rail
    e = T - .06; big = close
    L += [(e, at(thud(105, 46, .15 if big else .09, .9), -14.5 if big else -19)), (e + .002, at(pitch(cut(SCHL, 2.47, .4, .004, .28), .95), -17 if big else -23)), (e + .004, at(plate(SHEET * .8, SHEET_T * 1.7, SHEET_A, 1.8, .008), -19 if big else -23)), (e + .03, at(pitch(cut(EDOOR, 10.91, .66, .01, .4), .95), -21)), (e + (.34 if big else .2), at(pitch(hit(LOCK, 7.61, .1, .08), .5), -24))]
    return shape(mix(6.0, *L), (-4.5, -4.2, -7, -11.5, -18, -28), 6)
save('Lift_Doors_Open', doors(False), -17.5); save('Lift_Doors_Close', doors(True), -16)
save('Lift_Brake', shape(mix(1.4, (0, at(pitch(hit(SWCH, 4.45, .16, .12), .45), -20)), (.001, at(thud(115, 50, .11, .6), -16)), (.004, at(pitch(hit(CLNK, 4.31, .3, .22), .8), -19)), (.006, at(plate(SHEET * .75, SHEET_T, SHEET_A, 1.2, .008), -23)), (.03, at(buzz(1.2, .35), -30))), (-4, -4.8, -7, -11, -17, -27), 7), -17.5)
