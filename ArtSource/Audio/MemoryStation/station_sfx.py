"""Memory Station sounds: footsteps (concrete, thin metal bridge, wet layers), the locked numbered doors, door 380 opening.

Two parts. The first makes everything metal: the bridge steps and the locked doors. The user approved those: do not touch
anything above "SECOND PART", not even the order of the calls, or they change (one row of random numbers runs through them).
The second makes concrete, water and door 380.

Cut from CC0 recordings (listed in Assets/Audio/MemoryStation/CREDITS.md) and layered with synthesized
weight, plate resonance and small water detail. Run with Blender's python (needs numpy only):

    python -I station_sfx.py <project root>

The recordings are not in the repository: put them in Handoff/downloads_cc0/ (addresses in CREDITS.md).
"""
import os, struct, sys, wave
import numpy as np

ROOT = sys.argv[1]
SRC = os.path.join(ROOT, 'Handoff', 'downloads_cc0')
OUT = os.path.join(ROOT, 'Assets', 'Audio', 'MemoryStation')
SR = 48000
R = np.random.default_rng(380)


# ---------------------------------------------------------------- reading, writing, filters
def read(rel):
    b = open(os.path.join(SRC, rel), 'rb').read()
    i, fmt, d = 12, None, b''
    while i < len(b) - 8:
        tag, n = b[i:i + 4], struct.unpack('<I', b[i + 4:i + 8])[0]
        if tag == b'fmt ': fmt = struct.unpack('<HHIIHH', b[i + 8:i + 24])
        if tag == b'data': d = b[i + 8:i + 8 + n]; break
        i += 8 + n + (n & 1)
    ch, sr, bits = fmt[1], fmt[2], fmt[5]
    if bits == 16: a = np.frombuffer(d[:len(d) // 2 * 2], '<i2') / 32768.
    else:
        r = np.frombuffer(d[:len(d) // 3 * 3], np.uint8).reshape(-1, 3).astype(np.int32)
        a = (((r[:, 0] | r[:, 1] << 8 | r[:, 2] << 16) ^ 0x800000) - 0x800000) / 8388608.
    a = a[:len(a) // ch * ch].reshape(-1, ch).mean(1)
    a = a - a.mean()
    if sr != SR:                                    # band-limited resampling of the whole file
        n = int(len(a) * SR / sr); f = np.fft.rfft(a); g = np.zeros(n // 2 + 1, complex)
        m = min(len(f), len(g)); g[:m] = f[:m]; a = np.fft.irfft(g, n) * (n / len(a))
    return a


def biquad(x, kind, f, q=.707, gain=0.):
    """The causal response of an RBJ biquad, applied through a zero-padded FFT."""
    w = 2 * np.pi * f / SR; al = np.sin(w) / (2 * q); c = np.cos(w); A = 10 ** (gain / 40)
    if kind == 'lp': b = [(1 - c) / 2, 1 - c, (1 - c) / 2]; a = [1 + al, -2 * c, 1 - al]
    if kind == 'hp': b = [(1 + c) / 2, -1 - c, (1 + c) / 2]; a = [1 + al, -2 * c, 1 - al]
    if kind == 'pk': b = [1 + al * A, -2 * c, 1 - al * A]; a = [1 + al / A, -2 * c, 1 - al / A]
    if kind == 'hs':
        s = 2 * np.sqrt(A) * al
        b = [A * (A + 1 + (A - 1) * c + s), -2 * A * (A - 1 + (A + 1) * c), A * (A + 1 + (A - 1) * c - s)]
        a = [A + 1 - (A - 1) * c + s, 2 * (A - 1 - (A + 1) * c), A + 1 - (A - 1) * c - s]
    n = len(x); m = 1 << int(np.ceil(np.log2(n + 8192))); z = np.exp(-2j * np.pi * np.arange(m // 2 + 1) / m)
    H = (b[0] + b[1] * z + b[2] * z * z) / (a[0] + a[1] * z + a[2] * z * z)
    return np.fft.irfft(np.fft.rfft(x, m) * H, m)[:n]


def lp(x, f, q=.707): return biquad(x, 'lp', f, q)
def hp(x, f, q=.707): return biquad(x, 'hp', f, q)


def clean(a, k=2.2, floor=.07):
    """Takes the steady hiss or hum of a recording away (spectral gate from its own quietest moments)."""
    N, h = 1024, 256; win = np.hanning(N + 1)[:N]; pad = np.concatenate([np.zeros(N), a, np.zeros(N)])
    n = (len(pad) - N) // h; fr = np.stack([pad[i * h:i * h + N] * win for i in range(n)]); F = np.fft.rfft(fr)
    mag = np.abs(F); live = mag.sum(1) > 1e-3; noise = np.percentile(mag[live], 15, axis=0)
    g = np.clip((mag - k * noise) / (mag + 1e-9), 0, 1) ** .5
    g = (np.roll(g, 1, 1) + g * 2 + np.roll(g, -1, 1)) / 4; g = np.maximum(g, np.roll(g, 1, 0) * .6); g = floor + (1 - floor) * g
    y = np.zeros(len(pad)); o = np.fft.irfft(F * g, N) * win
    for i in range(n): y[i * h:i * h + N] += o[i]
    return y[N:N + len(a)] / 1.5


def cut(a, t, length, pre=.004, tail=None):
    """One hit: from just before its onset, with a tail that dies away instead of stopping."""
    i = max(0, int((t - pre) * SR)); x = a[i:i + int(length * SR)].copy(); n = len(x)
    f = int(.002 * SR); x[:f] *= np.linspace(0, 1, f)
    e = int((tail or length * .55) * SR); x[n - e:] *= np.cos(np.linspace(0, np.pi / 2, e)) ** 2
    return x


def level(x):
    """Loudness of the hit itself: the loudest 40 ms, weighted the way ears weigh it."""
    y = biquad(hp(x, 90), 'hs', 1700, .7, 4); n = int(.04 * SR)
    return np.sqrt(np.convolve(y * y, np.ones(n) / n)).max() + 1e-9


def at(x, db): return x * (10 ** (db / 20) / level(x))
def speed(x, r): return np.interp(np.arange(0, len(x) - 1, r), np.arange(len(x)), x)


def mix(length, *layers):
    y = np.zeros(int(length * SR))
    for t, x in layers:
        i = int(t * SR); m = min(len(x), len(y) - i)
        if m > 0: y[i:i + m] += x[:m]
    return y


def save(name, x, db=-19., peak=.89):
    x = at(hp(x, 38), db); p = np.abs(x).max()
    if p > peak * .8:                               # a gentle ceiling, never a hard clip
        k = peak * .8; x = np.where(np.abs(x) > k, np.sign(x) * (k + (peak - k) * np.tanh((np.abs(x) - k) / (peak - k))), x)
    f = int(.012 * SR); x[-f:] *= np.linspace(1, 0, f)
    dice = R.uniform(-.5, .5, len(x))
    if name is None: return                         # an older sound, no longer used: only keeps the random numbers in step
    os.makedirs(OUT, exist_ok=True)
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767 + dice).astype('<i2').tobytes())
    print(f'{name:24s}{len(x) / SR:5.2f} s  peak {np.abs(x).max():.2f}  level {20 * np.log10(level(x)):.1f}')


# ---------------------------------------------------------------- synthesized layers
def thud(f0, f1, decay, length=.22):
    """The weight of the body going into something solid."""
    t = np.arange(int(length * SR)) / SR; f = f1 + (f0 - f1) * np.exp(-t / .018)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / decay) * np.minimum(1, t / .003)


def plate(freqs, t60, amps, length, contact):
    """A struck thin plate: damped modes, excited by a contact as long as a sole takes to land."""
    t = np.arange(int(length * SR)) / SR; y = np.zeros(len(t))
    for f, d, a in zip(freqs, t60, amps):
        f = f * R.uniform(.985, 1.015)
        y += a * R.uniform(.6, 1.25) * np.sin(2 * np.pi * f * t + R.uniform(0, 6.28)) * np.exp(-6.9 * t / (d * R.uniform(.85, 1.15)))
    n = int(contact * SR); push = np.sin(np.linspace(0, np.pi, n)); push /= push.sum()
    return np.convolve(y, push)[:len(t)]


def bubbles(length, count, lo, hi):
    y = np.zeros(int(length * SR))
    for _ in range(count):
        d = R.uniform(.0025, .007); t = np.arange(int(d * 5 * SR)) / SR; f = np.exp(R.uniform(np.log(lo), np.log(hi)))
        b = np.sin(2 * np.pi * f * (t + t * t * R.uniform(2, 6))) * np.exp(-t / d) * R.uniform(.3, 1); i = R.integers(0, len(y))
        b = b[:len(y) - i]; y[i:i + len(b)] += b * (1 - i / len(y))
    return y


# ---------------------------------------------------------------- the recordings
A = clean(read('fsd50k_cc0/429317.wav'), 1.6)                          # hard steps on concrete
B = clean(read('fsd50k_cc0/257700.wav'), 1.8)                          # running on concrete: body
M = clean(read('fsd50k_cc0/219303.wav'), 1.6)                          # running on metal
S = clean(read('archive_org_usc/R10-56-Footsteps on Metal Staircase.wav'), 2.6, .03)
P1 = clean(read('fsd50k_cc0/249930.wav'), 2.)                          # through a street puddle
P2 = clean(read('fsd50k_cc0/249911.wav'), 2.)                          # a splash, then steps in a puddle
H = clean(read('archive_org_usc/R09-83-Door Handle.wav'), 2.4, .03)
K = clean(read('fsd50k_cc0/164649.wav'), 1.8)                          # an old lock
D = clean(read('fsd50k_cc0/214232.wav'), 1.6)                          # a cell door hitting its frame
J = clean(read('archive_org_usc/DOORPrisn_Shaking prison cell door; or other metal_CS_USC.wav'), 2.4, .03)

a_on = [1.19, 1.45, 1.72, 2.11, 2.34, 2.59, 2.83]
b_on = [.97, 1.29, 1.94, 2.27, 2.61, 3.22, 3.53, 3.83, 4.14, 4.42, 4.74, 5.06, 5.35, 5.67, 5.97]
hard = lambda i, n=.22: cut(A, a_on[i % len(a_on)], n)
body = lambda i, n=.28: cut(B, b_on[i % len(b_on)], n)
order_a, order_b = R.permutation(16) % 7, R.permutation(np.arange(16) % 15)


def concrete(i, run):
    r = R.uniform(.94, 1.05)
    if run:                                         # one firm contact, more weight, a little grit thrown back
        return mix(.36, (0, at(speed(body(order_b[i]), r * .95), -18)), (0, at(speed(biquad(hard(order_a[i]), 'hs', 4200, .7, -4), r), -18.5)),
                   (.002, at(thud(118, R.uniform(64, 72), .034), -29)), (R.uniform(.05, .075), at(lp(hp(speed(hard(order_a[i] + 3), .8), 1300), 5200), -36)))
    # heel, then the rest of the sole a moment later: slower, rounder, quieter on top
    toe = R.uniform(.085, .115)
    return mix(.4, (0, at(speed(body(order_b[i + 4]), r * .9), -19)), (0, at(lp(speed(hard(order_a[i + 2]), r * .92), 3800), -20.5)),
               (.002, at(thud(96, R.uniform(60, 68), .030), -31)), (toe, at(lp(speed(hard(order_a[i + 5], .12), 1.06), 2800), -29)))


# the bridge: one fixed set of modes, so every step rings the same thin steel deck
MODES = np.array([131, 176, 243, 318, 421, 566, 742, 987, 1310, 1745, 2330, 3080])
RING = np.array([.42, .5, .46, .4, .36, .31, .27, .22, .18, .14, .11, .08])
LOUD = np.array([.55, .85, .85, .7, .7, .52, .42, .33, .24, .17, .11, .06])
m_on = [3.89, 5.31, 6.61, 7.37, 8.70, 9.37, 9.91, 11.10, 12.75, 13.31]
s_on = [.57, 1.21, 2.25, 3.32, 3.86, 4.91, 5.44, 2.78]


def metal(i):
    ticks = [(R.uniform(.02, .16), at(hp(plate([2900, 4100, 5300], [.05, .04, .03], [1, .7, .5], .09, .0006), 2200), R.uniform(-49, -42))) for _ in range(R.integers(2, 5))]
    return mix(.72, (0, at(lp(speed(body(i + 3), 1.05), 2400), -24)),                         # the shoe itself, no harder than on concrete
               (0, at(biquad(lp(cut(M, m_on[i], .30), 2600), 'pk', 560, .8, -3), -24)),        # recorded steel under a foot
               (.001, at(lp(speed(cut(S, s_on[i], .42), R.uniform(.97, 1.06)), 4200), -30)),   # its stair ring, kept small
               (.001, at(plate(MODES, RING, LOUD, .7, R.uniform(.0035, .006)), -25)),          # hollow hum of the deck
               *ticks)                                                                         # grating settling in its frame


p1, p2 = [.72, 1.10, 1.80, 2.24, 2.50, 2.84], [3.93, 5.28, 5.93, 6.60]


def puddle(i):
    src = [(P1, p1[0]), (P2, p2[1]), (P1, p1[2]), (P2, p2[3]), (P1, p1[4]), (P2, p2[2]), (P1, p1[3])][i]
    x = biquad(hp(cut(src[0], src[1], .36, .03, .22), 300), 'hs', 6500, .7, -5)
    return mix(.46, (0, at(x, -20)), (.02, at(lp(bubbles(.26, 7, 700, 2100), 3200), -36)))


def damp(i):
    src = [(P1, 1.39), (P1, 1.58), (P2, 7.22), (P1, 2.11), (P1, 2.69)][i]
    x = lp(biquad(hp(cut(src[0], src[1], .17, .012, .12), 420), 'hs', 4200, .7, -7), 6500)
    return mix(.22, (0, at(x, -20)))


# the numbered doors: a heavy steel leaf that does not move
PANEL = np.array([61, 94, 133, 188, 259, 352, 498, 690]); PANEL_T = np.array([.3, .34, .3, .24, .2, .16, .12, .09]); PANEL_A = np.array([1, .9, .7, .5, .32, .2, .12, .07])
j_on = [1.54, 2.33, 2.71, 3.09, 3.52]


def locked(i):
    r = R.uniform(.93, 1.04); two = i % 2 == 0; push = R.uniform(.20, .27); again = push + R.uniform(.15, .21)
    leaf = lambda db: at(plate(PANEL, PANEL_T, PANEL_A, .6, .006), db - 3)
    ls = [(0, at(speed(cut(H, [1.59, 2.14, 1.46, 2.01, 1.59][i], .30, .02), .82 * r), -25)),                    # the handle goes down
          (push - R.uniform(.05, .08), at(speed(cut(K, [.27, .12, .27, .12, .27][i], .13), .62 * r), -26)),       # the latch meets the bolt
          (push, leaf(-21)), (push, at(lp(speed(cut(D, [1.59, 3.60][i % 2], .34, .004, .3), .84 * r), 2600), -23)),  # the leaf stops dead against its frame
          (push + .012, at(lp(speed(cut(J, j_on[i], .19), .8), 3200), -27))]
    if two: ls += [(again, leaf(-25)), (again, at(lp(speed(cut(D, 3.60, .26, .004, .24), .9 * r), 1900), -28)), (again + .01, at(lp(speed(cut(J, j_on[(i + 2) % 5], .19), .78), 2600), -31))]
    end = again if two else push
    for k in range(4):                              # what is loose in it shakes itself still
        ls.append((end + .1 + k * R.uniform(.075, .095), at(lp(speed(cut(J, j_on[(i + k) % 5], .12), .86), 2400), -34 - 3.5 * k)))
    ls.append((end + R.uniform(.34, .46), at(lp(speed(cut(H, 2.40, .22, .015), .85), 3600), -34)))                # the handle springs back
    return mix(1.35, *ls)


for i in range(8): save(f'Shoe_On_Metal_{i + 1:02d}', concrete(i, False))         # the shoe under the bridge steps
for i in range(8): save(f'Shoe_On_Metal_Land_{i + 1:02d}', concrete(i, True))     # and under a landing there
for i in range(8): save(f'Step_Metal_{i + 1:02d}', metal(i))
for i in range(7): save(None, puddle(i), -20)
for i in range(5): save(None, damp(i), -20)
for i in range(5): save(f'Door_Locked_{i + 1:02d}', locked(i), -18)


# ================================================================ SECOND PART: concrete, water, door 380
# What was wrong with the first concrete and water: too much weight below 250 Hz, next to nothing above 5 kHz (noise removal and
# resampling had eaten it). Here the recordings stay as they are, and every hit is led to the balance a close microphone hears.
R = np.random.default_rng(3801)
BANDS = np.array([125, 500, 1600, 3500, 7000, 14000.]); EDGES = [0, 250, 1000, 2500, 5000, 10000, 20000]


def pitch(x, r):
    """Faster or slower without losing the top (band-limited)."""
    n = int(len(x) / r); F = np.fft.rfft(x); G = np.zeros(n // 2 + 1, complex); m = min(len(F), len(G)); G[:m] = F[:m]
    return np.fft.irfft(G, n) * (n / len(x))


def shape(x, target, most=9.):
    """Leads the hit to a balance: share of the energy in six bands, in dB. Gentle curves, and causal: nothing is heard before the hit."""
    M = 1 << (int(np.ceil(np.log2(len(x)))) + 2); F = np.fft.rfft(x, M); f = np.fft.rfftfreq(M, 1 / SR); g = np.zeros(6)
    for _ in range(4):
        P = np.abs(F * 10 ** (np.interp(np.log(f + 1), np.log(BANDS), g) / 20)) ** 2
        now = np.array([10 * np.log10(P[(f >= l) & (f < h)].sum() / P.sum() + 1e-9) for l, h in zip(EDGES, EDGES[1:])]); g = np.clip(g + (np.array(target) - now) * .8, -most, most)
    H = np.interp(np.log(f + 1), np.log(BANDS), g) * np.log(10) / 20; c = np.fft.irfft(H, M); c[1:M // 2] *= 2; c[M // 2 + 1:] = 0   # minimum phase
    return np.fft.irfft(F * np.exp(np.fft.rfft(c, M)), M)[:len(x)]


def calm(x, most=.5):
    """After the landing nothing may tick louder than half of it: single sharp grains are what gets on the nerves."""
    n = int(.014 * SR); top = np.abs(x[:n]).max() * most; w = int(.0015 * SR); a = np.abs(x)
    near = np.max([np.roll(a, k) for k in range(-w, w + 1, 6)], axis=0); near = np.maximum(near, a); g = np.minimum(1, top / (near + 1e-9)); g[:n] = 1
    return x * np.convolve(np.pad(g, w, 'edge'), np.hanning(2 * w + 1) / np.hanning(2 * w + 1).sum(), 'valid')


def own(target): return np.array(target) + R.uniform(-1.4, 1.4, 6)      # no two steps have quite the same balance


def hit(a, t, length, tail=None, look=.05):
    """One hit, starting exactly where it starts: 3 ms before it reaches a fifth of its height."""
    i = int((t - look) * SR); w = np.abs(a[max(0, i):int((t + look) * SR)]); e = np.convolve(w, np.ones(48) / 48, 'same'); k = np.argmax(e > e.max() * .2)
    j = max(0, max(0, i) + k - int(.003 * SR)); x = np.concatenate([a[j:j + int(length * SR)], np.zeros(int(length * SR))])
    return cut(x, .003, length, .003, tail)


C1 = read('fsd50k_cc0/418545.wav')                                      # boots running on concrete, outdoors: dry
C2 = read('fsd50k_cc0/429317.wav')                                      # firm steps on concrete, close
C3 = read('fsd50k_cc0/353799.wav')                                      # a shoe on gritty ground, very close
C4 = [read('fsd50k_cc0/422762.wav'), read('fsd50k_cc0/422756.wav')]     # single steps on stone
W1 = clean(read('fsd50k_cc0/249930.wav'), 1.1, .2); W2 = clean(read('fsd50k_cc0/249911.wav'), 1.1, .2)      # puddles
W3 = read('fsd50k_cc0/398039.wav'); W4 = read('fsd50k_cc0/398032.wav')                                      # small splashes, close
c1 = [1.13, 1.41, 1.98, 2.23, 2.77, 3.34, 3.87, 4.44, 4.98, 5.53, 6.14, 6.63, 6.93, 7.48, 7.76, 8.28, 8.64, 8.84, 9.40, 9.93, 10.89, 11.38]
c2 = [.99, 1.19, 1.45, 1.72, 2.11, 2.34, 2.59, 2.83]; c3 = [.40, 1.33, 1.70, 2.29, 3.37, 4.20, 4.38, 5.18, 5.31]
def lead(a, t, n=.24): x = hit(a, t, n, n * .66); return np.argmax(np.convolve(x * x, np.ones(96) / 96, 'same')) / SR
c1 = [t for t in c1 if lead(C1, t) < .014]                              # only steps that land once, not heel and then a louder toe
o1, o2, o3 = np.concatenate([R.permutation(len(c1)) for _ in range(4)]), np.concatenate([R.permutation(8) for _ in range(3)]), np.concatenate([R.permutation(9) for _ in range(3)])


def clear(i, run):
    k = i + (10 if run else 0); r = R.uniform(.95, 1.05)
    x = mix(.34, (0, at(pitch(hit(C1, c1[o1[k]], .24, .16), r * (.97 if run else .92)), -18)),                 # the step itself
            (0, at(pitch(hit(C2, c2[o2[k]], .085, .07), r), -20 if run else -22.5)),                             # the sole meeting the floor
            (0, at(pitch(hit(C4[k % 2], .05 if k % 4 else (.38, .53)[k % 2], .075, .06), r * R.uniform(.94, 1.04)), -23.5 if run else -25)),
            (R.uniform(.004, .012), at(hp(hit(C3, c3[o3[k]], .16, .11), 1500), -25 if run else -27)),            # fine grit under it
            (R.uniform(.075, .105), at(hp(hit(C3, c3[o3[k + 4]], .11, .09), 1800), -34 if run else -36)))        # and as it leaves
    return calm(shape(x, own((-6.8, -3.7, -5.8, -8.5, -13.5, -22) if run else (-7, -3.5, -6, -9.5, -15, -24))))



def splash(i):
    src = [(W1, .72), (W2, 5.28), (W1, 1.80), (W2, 6.60), (W1, 2.50), (W2, 5.93), (W1, 2.24), (W2, 3.93)][i]; r = R.uniform(.92, 1.05); slap = W3 if i % 2 == 0 else W4
    top = np.argmax(np.convolve(np.abs(slap), np.ones(240) / 240, 'same')) / SR
    x = mix(.42, (0, at(pitch(hit(slap, top, .26, .20), r * R.uniform(1.05, 1.3)), -21)), (.004, at(pitch(hit(src[0], src[1], .34, .24), r), -20)))
    return shape(x, own((-17, -7, -5, -5.5, -8, -16)))


def moist(i):
    src = [(W1, 1.39), (W1, 1.58), (W2, 7.22), (W1, 2.11), (W1, 2.69), (W2, 6.60)][i]
    x = mix(.2, (0, at(hp(hit(src[0], src[1], .17, .13), 250), -20)), (.002, at(hp(hit(C3, c3[(i * 2 + 1) % 9], .12, .09), 900), -27)))
    return shape(x, own((-22, -8, -5, -5.5, -8, -18)))


for i in range(10): save(f'Step_Concrete_Walk_{i + 1:02d}', clear(i, False))
for i in range(10): save(f'Step_Concrete_Run_{i + 1:02d}', clear(i, True))
for i in range(8): save(f'Wet_Puddle_{i + 1:02d}', splash(i), -20)
for i in range(6): save(f'Wet_Damp_{i + 1:02d}', moist(i), -20)


# ---------------------------------------------------------------- door 380, the one that opens: the leaf turns for 1.4 s
E1 = clean(read('fsd50k_cc0/83507.wav'), 1.5, .12)                      # a heavy metal door being opened
E2 = clean(read('fsd50k_cc0/213724.wav'), 1.3, .15)                     # the lock of a metal door
E3 = read('fsd50k_cc0/369924.wav')                                      # a metal door coming to rest
E4 = read('fsd50k_cc0/429130.wav')                                      # a hinge


def opening():
    t = np.arange(int(1.5 * SR)) / SR; turn = np.clip(6 * (t / 1.4) * (1 - t / 1.4), 0, None) / 1.5             # how fast the leaf moves
    air = biquad(biquad(R.normal(0, 1, len(t)), 'lp', 520), 'hp', 90) * turn ** 1.3
    hinge = pitch(cut(E4, 3.02, .66, .01, .3), .5); n = min(len(hinge), len(t)); hinge = lp(hinge[:n], 2200) * turn[:n]
    x = mix(3.0, (0, at(pitch(hit(E2, 2.68, .20, .12), .86), -23)),                                           # the bolt is drawn
               (.045, at(pitch(cut(E1, 1.00, .98, .02, .30), .92), -18)),                                        # handle, latch, the leaf coming free of its frame, handle back
               (.07, at(plate(PANEL * .82, PANEL_T * 1.5, PANEL_A, .9, .008), -27)),                             # its weight
               (.10, at(air, -37)), (.16, at(hinge, -34)),
               (1.40, at(lp(pitch(hit(E3, 6.11, 1.2, .9), .80), 2600), -26)),                                    # the stop, softly
               (1.41, at(plate(PANEL * .9, PANEL_T * 1.6, PANEL_A, .9, .010), -29)),
               (1.47, at(pitch(hit(E2, 3.91, .16, .1), .8), -36)))
    return shape(x, (-3.5, -5, -7.5, -11, -14.5, -23), 6)


save('Door_380_Open', opening(), -18)
