"""
VANTH - the stalker's voice, generated from nothing (no recordings, no third-party audio, so no licence to track).

    python -I ArtSource/Audio/Stalker/vanth_stalker_voice.py            (Blender's python has numpy)

Writes 44.1 kHz 16-bit mono WAVs to Assets/Audio/Stalker/Voice/ (and Foley/), plus a report of each clip's level,
length and brightness. Every clip is seeded, so a run always writes the same files.

How it tries to sound alive rather than electronic (the methods animal-vocalisation research describes for real
throats, used on a throat that cannot exist):
  - a glottal source with per-cycle jitter and shimmer, period doubling (alternate cycles weaker: vocal fry) and
    breath noise riding on each pulse, never a clean oscillator;
  - biphonation: two independent sources at a non-harmonic, drifting ratio, the "two voices at once" of a fox's or
    a deer's scream, which no human throat makes;
  - a vocal tract of parallel resonances whose formants slide during a call, placed low and wide for a tract far
    longer than a person's, with one formant pinched narrow (a whistle in the nose);
  - wet detail: sparse crackle in the exhale, gurgles, a ratchet of throat clicks at a rate below pitch;
  - layering: an octave-down copy for body, a sub-bass push on the close sounds, reversed inhales before attacks;
  - soft saturation (not hard clipping), and a synthesized room (decaying noise with a darker, longer tail) only on
    the distant calls; the game's 3D audio places everything else.
"""
import math
import os
import struct
import sys
import wave

import numpy as np

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(PROJECT, "Assets", "Audio", "Stalker")



# ------------------------------------------------------------------ primitives
def secs(n):
    return np.arange(int(n * SR)) / SR


def curve(points, n):
    """Piecewise-linear curve through (time 0..1, value) points, n samples."""
    t = np.linspace(0.0, 1.0, n)
    xs, ys = zip(*points)
    return np.interp(t, xs, ys)


def smooth_noise(n, rate, r):
    """Band-limited random wander (about `rate` changes per second), -1..1."""
    k = max(2, int(n / SR * rate) + 2)
    pts = r.uniform(-1, 1, k)
    return np.interp(np.linspace(0, k - 1, n), np.arange(k), pts)


def onepole_lp(x, fc):
    fc = np.broadcast_to(np.asarray(fc, float), x.shape)
    a = np.exp(-2 * np.pi * fc / SR).tolist()
    xs = x.tolist(); y = [0.0] * len(xs); s = 0.0
    for i, v in enumerate(xs):
        s = v + a[i] * (s - v)
        y[i] = s
    return np.array(y)


def hp(x, fc):
    return x - onepole_lp(x, fc)


def reson(x, F, BW):
    """Two-pole resonator, peak gain about 1, F and BW may vary per sample."""
    n = len(x)
    F = np.clip(np.broadcast_to(np.asarray(F, float), (n,)), 20, SR * 0.45)
    BW = np.broadcast_to(np.asarray(BW, float), (n,))
    r = np.exp(-np.pi * BW / SR); th = 2 * np.pi * F / SR
    a1 = (2 * r * np.cos(th)).tolist(); a2 = (-r * r).tolist()
    g = ((1 - r) * np.sqrt(np.maximum(1e-9, 1 - 2 * r * np.cos(2 * th) + r * r))).tolist()
    xs = x.tolist(); y = [0.0] * n; y1 = y2 = 0.0
    for i in range(n):
        y0 = g[i] * xs[i] + a1[i] * y1 + a2[i] * y2
        y[i] = y0; y2 = y1; y1 = y0
    return np.array(y)


def tract(src, formants):
    """Parallel formants: list of (F curve, BW, gain)."""
    out = np.zeros_like(src)
    for F, BW, g in formants:
        out += g * reson(src, F, BW)
    return out


def glottal(f0, r, jitter=0.04, shimmer=0.25, oq=0.6, fry=0.0, breath=0.25):
    """A pulse train with a throat's irregularity. f0: per-sample Hz. Returns the radiated (differentiated) pulse."""
    n = len(f0)
    wob = smooth_noise(n, 9, r) * jitter + r.normal(0, jitter * 0.35, n) * 0.2
    ph = np.cumsum(f0 * (1 + wob) / SR)
    cyc = np.floor(ph).astype(int); frac = ph - cyc
    amps = r.uniform(1 - shimmer, 1 + shimmer * 0.3, cyc.max() + 2)
    if fry > 0:
        amps[1::2] *= (1 - fry)                       # period doubling: every other pulse weaker
    oqs = np.clip(oq + r.normal(0, 0.06, cyc.max() + 2), 0.25, 0.95)
    o = oqs[cyc]
    pulse = np.where(frac < o, np.sin(np.pi * np.minimum(frac / o, 1.0)) ** 2, 0.0) * amps[cyc]
    d = np.diff(pulse, prepend=0.0) * 30
    noise = r.normal(0, 1, n) * (0.25 + pulse) * breath
    return d + noise


def noise(n, r, color="white"):
    w = r.normal(0, 1, n)
    if color == "pink":
        return onepole_lp(w, 900) * 3 + w * 0.3
    if color == "brown":
        b = np.cumsum(w); return hp(b / (np.abs(b).max() + 1e-9), 20)
    return w


def env(n, a, d, shape=1.0):
    """Attack a, decay d (seconds) envelope over n samples, with a sustain in between."""
    t = np.arange(n) / SR; T = n / SR
    e = np.minimum(1.0, t / max(a, 1e-4)) * np.minimum(1.0, (T - t) / max(d, 1e-4))
    return np.clip(e, 0, 1) ** shape


def crackle(n, r, rate=30, lo=1800, hi=5200, decay=0.003):
    """Sparse wet clicks."""
    x = np.zeros(n)
    k = r.poisson(rate * n / SR)
    for _ in range(k):
        i = r.integers(0, max(1, n - 400)); L = int(SR * decay * r.uniform(0.6, 2.0))
        t = np.arange(L) / SR; f = r.uniform(lo, hi)
        x[i:i + L] += np.sin(2 * np.pi * f * t) * np.exp(-t / (decay * 0.5)) * r.uniform(0.3, 1.0)
    return x


def ratchet(n, r, rate=(14, 24), F=1300, BW=180, decay=0.012):
    """Throat clicks below pitch rate: each a struck resonance, irregularly spaced."""
    x = np.zeros(n); i = 0
    while i < n:
        L = int(SR * decay * 4)
        t = np.arange(min(L, n - i)) / SR
        f = F * r.uniform(0.8, 1.25)
        x[i:i + len(t)] += (np.sin(2 * np.pi * f * t) + 0.5 * np.sin(2 * np.pi * f * 2.3 * t)) * np.exp(-t / decay) * r.uniform(0.5, 1.0)
        i += int(SR / r.uniform(*rate))
    return reson(x, F * 1.6, BW * 3) * 0.6 + x


def gurgle(n, r, depth=1.0):
    """Bubbling: noise through a resonance that jumps around, chopped by a fast irregular amplitude."""
    F = 350 + 500 * (smooth_noise(n, 22, r) * 0.5 + 0.5)
    chop = np.clip(smooth_noise(n, 35, r) * 1.6, 0, 1) ** 2
    return reson(noise(n, r), F, 120) * chop * depth * 4


def shift(x, ratio):
    """Varispeed (pitch and length together)."""
    n = int(len(x) / ratio)
    return np.interp(np.arange(n) * ratio, np.arange(len(x)), x)


def stretch(x, factor, r, grain=0.06):
    """Granular time stretch, keeping pitch: overlapping Hann grains read from a slower-moving pointer."""
    g = int(grain * SR); hop = g // 4; n = int(len(x) * factor)
    out = np.zeros(n + g); w = np.hanning(g); norm = np.zeros(n + g)
    for o in range(0, n, hop):
        src = int(o / factor + r.integers(-hop, hop))
        src = max(0, min(len(x) - g - 1, src))
        out[o:o + g] += x[src:src + g] * w; norm[o:o + g] += w
    return (out / np.maximum(norm, 1e-3))[:n]


def sat(x, drive=1.0):
    return np.tanh(x * drive) / np.tanh(drive)


def room(x, rt=2.2, wet=0.5, dark=2500, r=None):
    """A synthesized hall: decaying noise, the tail darker and longer than the start."""
    r = r or np.random.default_rng(7)
    L = int(rt * SR)
    t = np.arange(L) / SR
    ir = r.normal(0, 1, L) * 10 ** (-3 * t / rt)
    ir = ir * 0.6 + onepole_lp(r.normal(0, 1, L) * 10 ** (-3 * t / (rt * 1.4)), dark) * 1.4
    ir[:int(0.012 * SR)] *= np.linspace(0, 1, int(0.012 * SR))
    ir /= np.sqrt(np.sum(ir ** 2)) + 1e-9
    m = 1 << int(np.ceil(np.log2(len(x) + L)))
    y = np.fft.irfft(np.fft.rfft(np.concatenate([x, np.zeros(L)]), m) * np.fft.rfft(ir, m), m)[:len(x) + L]
    return np.concatenate([x, np.zeros(L)]) * (1 - wet) + y * wet * 3


def finish(x, peak=0.89, fade_in=0.004, fade_out=0.05):
    x = np.nan_to_num(x, nan=0.0, posinf=0.0, neginf=0.0)
    x = hp(x, 28)                                     # no DC, nothing the speaker can't move
    n = len(x); fi = int(fade_in * SR); fo = int(fade_out * SR)
    if fi: x[:fi] *= np.linspace(0, 1, fi)
    if fo: x[-fo:] *= np.linspace(1, 0, fo)
    m = np.abs(x).max()
    return x / m * peak if m > 1e-9 else x


def loopable(x, xf=0.6):
    """Crossfade the end into the start so it loops without a seam."""
    k = int(xf * SR)
    head, body, tail = x[:k], x[k:-k], x[-k:]
    w = np.linspace(0, 1, k)
    return np.concatenate([body, tail * (1 - w) + head * w])


def write(path, x):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    pcm = np.clip(x, -1, 1)
    with wave.open(path, "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
        f.writeframes((pcm * 32767).astype("<i2").tobytes())


def stats(x):
    spec = np.abs(np.fft.rfft(x * np.hanning(len(x))))
    fr = np.fft.rfftfreq(len(x), 1 / SR)
    cen = float(np.sum(fr * spec) / (np.sum(spec) + 1e-9))
    rms = float(np.sqrt(np.mean(x ** 2)))
    return f"{len(x) / SR:5.2f}s  rms {20 * np.log10(rms + 1e-9):6.1f} dB  centroid {cen:6.0f} Hz"


# ------------------------------------------------------------------ the voice
def big_tract(src, n, r, shape=None, scale=0.62):
    """A long, wide throat: formants about 0.6 of a person's, one narrow nasal whistle that wanders."""
    shape = shape or [(0, 1.0), (1, 1.0)]
    k = curve(shape, n)                                      # 0 = closed /u/-ish, 1 = open /a/-ish
    F1 = (300 + 450 * k) * scale; F2 = (800 + 500 * k) * scale; F3 = (2300 + 300 * k) * scale
    whistle = 1900 + 500 * smooth_noise(n, 2, r)
    return tract(src, [(F1, 90, 1.0), (F2, 130, 0.6), (F3, 220, 0.35), (whistle, 25, 0.12), (F3 * 1.9, 400, 0.15)])


def breath_cycle(T, r, rate=0.28, effort=0.5, fry=0.55):
    """Slow wet breathing: inhale through a narrow throat, exhale over a creaking, irregular glottis."""
    n = int(T * SR); out = np.zeros(n); t = 0.0
    while t < T - 0.4:
        inhale = r.uniform(0.9, 1.5) / (0.5 + effort); exhale = r.uniform(1.4, 2.2) / (0.5 + effort)
        i0 = int(t * SR); ni = int(inhale * SR)
        if i0 + ni >= n: break
        nz = noise(ni, r, "pink") * np.hanning(ni) ** 1.2
        out[i0:i0 + ni] += tract(nz, [(650 + 120 * smooth_noise(ni, 3, r), 160, 0.9), (1500, 300, 0.5), (3100, 600, 0.2)]) * (0.35 + effort * 0.4)
        e0 = i0 + ni + int(r.uniform(0.05, 0.25) * SR); ne = int(exhale * SR)
        if e0 + ne >= n: break
        f0 = (38 + 14 * effort) * (1 + 0.25 * smooth_noise(ne, 3, r))
        g = glottal(f0, r, jitter=0.12, shimmer=0.6, oq=0.35, fry=fry, breath=0.9)
        ex = big_tract(g * 0.25 + noise(ne, r, "pink") * 0.5, ne, r, [(0, 0.3), (0.5, 0.6), (1, 0.2)])
        ex += crackle(ne, r, rate=18 + 30 * effort) * 0.18
        shape_e = np.minimum(1.0, np.arange(ne) / (0.12 * SR)) * np.exp(-np.arange(ne) / (exhale * 0.45 * SR))
        out[e0:e0 + ne] += ex * shape_e * (0.6 + effort * 0.6)
        t = (e0 + ne) / SR + r.uniform(0.2, 1.2) / (0.4 + effort * rate * 3)
    return out


def call(T, r, f0pts, shape, bip=1.37, drive=1.6, fry=0.2, scale=0.62, breath=0.3):
    """A voiced call: biphonic glottal source through the big tract, with an octave-down body under it."""
    n = int(T * SR)
    f0 = curve(f0pts, n) * (1 + 0.03 * smooth_noise(n, 6, r))
    # an irregular tremor (no steady vibrato), and register breaks: the pitch jumps and comes back, as an animal's
    # voice does when the folds change mode
    f0 *= 1 + 0.025 * np.sin(2 * np.pi * np.cumsum(5.5 + 3 * smooth_noise(n, 2, r)) / SR)
    jumps = np.ones(n)
    for _ in range(r.integers(1, 4)):
        i = r.integers(0, n); L = int(r.uniform(0.08, 0.35) * SR)
        jumps[i:i + L] *= r.choice([0.72, 0.8, 1.22, 1.35])
    f0 *= onepole_lp(jumps, 60)
    # chaotic episodes: jitter and period doubling flare up for a moment
    chaos = np.zeros(n)
    for _ in range(r.integers(1, 3)):
        i = r.integers(0, n); L = int(r.uniform(0.1, 0.4) * SR)
        chaos[i:i + L] = 1.0
    chaos = onepole_lp(chaos, 30)
    a = glottal(f0 * (1 + chaos * 0.12 * r.normal(0, 1, n).cumsum() / np.sqrt(np.arange(1, n + 1))), r, jitter=0.07, shimmer=0.35, fry=fry, breath=breath)
    a += glottal(f0 * 0.5, r, jitter=0.15, shimmer=0.6, breath=0.2) * (0.15 + 0.6 * chaos)   # the subharmonic
    ratio = bip * (1 + 0.06 * smooth_noise(n, 1.5, r))
    b = glottal(f0 * ratio, r, jitter=0.1, shimmer=0.5, breath=breath)
    src = a + 0.55 * b
    v = big_tract(src, n, r, shape, scale)
    body = shift(v, 0.5)[:n] if len(shift(v, 0.5)) >= n else np.pad(shift(v, 0.5), (0, n - len(shift(v, 0.5))))
    v = v + 0.45 * onepole_lp(body, 900)
    return sat(v / (np.abs(v).max() + 1e-9) * drive, drive)


def inhale_rev(T, r):
    """A breath sucked in, made by reversing an exhale: the swell that comes before a scream."""
    n = int(T * SR)
    x = tract(noise(n, r, "pink"), [(700, 200, 1.0), (1700, 400, 0.6), (3200, 700, 0.3)]) * env(n, 0.01, T * 0.8, 2.0)
    return x[::-1]


def growl_bed(T, r, f0=55, drive=2.5):
    n = int(T * SR)
    g = glottal(f0 * (1 + 0.2 * smooth_noise(n, 4, r)), r, jitter=0.15, shimmer=0.7, oq=0.4, fry=0.6, breath=0.6)
    v = big_tract(g, n, r, [(0, 0.2), (1, 0.35)], 0.5) + gurgle(n, r, 0.3)
    return sat(v / (np.abs(v).max() + 1e-9) * drive, drive)


def place(dst, x, at):
    i = int(at * SR); j = min(len(dst), i + len(x))
    dst[i:j] += x[:j - i]
    return dst


# ------------------------------------------------------------------ the bank
def bank():
    clips = {}

    # 1. ambient breathing (loops): calm and hunting
    for name, eff, fry in (("Breath_Calm", 0.25, 0.6), ("Breath_Hunt", 0.95, 0.35)):
        r = np.random.default_rng(sum(map(ord, name)))
        x = breath_cycle(12.0, r, effort=eff, fry=fry)
        clips[f"Voice/STK_{name}"] = finish(loopable(x, 0.8), 0.8, 0, 0)

    # 2. close-range breathing: present, wet, a sub push on each exhale, a whistle through the nose
    for v in range(4):
        r = np.random.default_rng(100 + v)
        T = r.uniform(2.4, 3.6); n = int(T * SR)
        x = breath_cycle(T, r, effort=0.55 + 0.1 * v, fry=0.7)
        sub = np.sin(2 * np.pi * 42 * secs(T)[:n]) * env(n, 0.3, 1.2, 2) * 0.5
        whistle = reson(noise(n, r), 2600 + 400 * smooth_noise(n, 1, r), 18) * env(n, 0.4, 0.8) * 0.25
        clips[f"Voice/STK_BreathClose_{v}"] = finish(x + sub + whistle + crackle(n, r, 40) * 0.3, 0.85)

    # 3. distant calls: long, sliding, biphonic, far away in a stone hall
    for v in range(3):
        r = np.random.default_rng(200 + v)
        T = r.uniform(3.2, 4.4)
        top = r.uniform(360, 470)
        x = call(T, r, [(0, 150), (0.18, top), (0.45, top * 0.92), (0.7, top * 0.55), (1, 110)],
                 [(0, 0.1), (0.25, 1.0), (0.7, 0.6), (1, 0.05)], bip=r.uniform(1.29, 1.47), drive=1.4)
        x *= env(len(x), 0.25, T * 0.4, 1.3)
        x = onepole_lp(x, 1800)
        clips[f"Voice/STK_CallFar_{v}"] = finish(room(x, rt=3.2, wet=0.65, dark=1400, r=r), 0.8, 0.01, 0.6)

    # 4. throat: ratchets, gurgles, a stuttering glottis
    for v in range(5):
        r = np.random.default_rng(300 + v)
        T = r.uniform(0.9, 1.8); n = int(T * SR)
        x = ratchet(n, r, rate=(10 + 3 * v, 20 + 4 * v), F=r.uniform(900, 1700)) * 0.7
        if v % 2 == 0: x += gurgle(n, r, 0.6)
        if v >= 3: x += growl_bed(T, r, f0=r.uniform(40, 60), drive=1.8)[:n] * 0.5
        clips[f"Voice/STK_Throat_{v}"] = finish(x * env(n, 0.03, 0.25), 0.8)

    # 5. the scream: a reversed intake, then two voices tearing against each other, a growl under it, a choke
    for v in range(3):
        r = np.random.default_rng(400 + v)
        pre = inhale_rev(r.uniform(0.35, 0.5), r) * 0.6
        T = r.uniform(2.2, 2.9)
        top = r.uniform(780, 1050)
        s = call(T, r, [(0, 420), (0.08, top), (0.5, top * 1.08), (0.8, top * 0.8), (1, 300)],
                 [(0, 0.6), (0.1, 1.0), (0.85, 0.9), (1, 0.3)], bip=r.uniform(1.18, 1.31), drive=3.2, fry=0.35, scale=0.95, breath=0.6)
        s += growl_bed(T, r, f0=r.uniform(48, 62), drive=3)[:len(s)] * 0.45
        s *= env(len(s), 0.02, 0.6, 1.0)
        choke = ratchet(int(0.5 * SR), r, rate=(18, 30), F=1100) * env(int(0.5 * SR), 0.01, 0.3)
        x = np.zeros(len(pre) + len(s) + len(choke))
        place(x, pre, 0); place(x, s, len(pre) / SR - 0.02); place(x, choke * 0.5, (len(pre) + len(s)) / SR - 0.25)
        clips[f"Voice/STK_Scream_{v}"] = finish(x, 0.92)

    # 6. detection: a gasp in, a hard click, a short rising squeal
    for v in range(4):
        r = np.random.default_rng(500 + v)
        pre = inhale_rev(0.22, r) * 0.7
        click = ratchet(int(0.08 * SR), r, rate=(60, 80), F=1500, decay=0.006)
        T = r.uniform(0.5, 0.8)
        sq = call(T, r, [(0, 300), (0.6, r.uniform(700, 900)), (1, r.uniform(500, 650))], [(0, 0.4), (1, 1.0)], bip=1.41, drive=2.4, scale=0.9)
        sq *= env(len(sq), 0.015, 0.2)
        x = np.zeros(len(pre) + len(click) + len(sq))
        place(x, pre, 0); place(x, click, 0.2); place(x, sq, 0.26)
        clips[f"Voice/STK_Detect_{v}"] = finish(x, 0.9)

    # 7. investigating: a low questioning trill, quiet, ending upward; clicks in it
    for v in range(4):
        r = np.random.default_rng(600 + v)
        T = r.uniform(1.0, 1.7); n = int(T * SR)
        base = r.uniform(85, 120)
        x = call(T, r, [(0, base), (0.6, base * 0.9), (1, base * r.uniform(1.4, 1.8))], [(0, 0.2), (0.7, 0.3), (1, 0.6)], bip=1.5, drive=1.2, fry=0.5, scale=0.55)
        trem = 1 - 0.6 * (0.5 + 0.5 * np.sin(2 * np.pi * r.uniform(7, 11) * secs(T)[:len(x)]))   # a trill
        x = x * trem + ratchet(len(x), r, rate=(8, 14), F=1200) * 0.25
        clips[f"Voice/STK_Investigate_{v}"] = finish(x * env(len(x), 0.08, 0.3), 0.75)

    # 8. pursuit: short tearing shrieks and panting grunts between them
    for v in range(5):
        r = np.random.default_rng(700 + v)
        T = r.uniform(0.7, 1.3)
        top = r.uniform(600, 900)
        s = call(T, r, [(0, top * 0.6), (0.2, top), (1, top * 0.5)], [(0, 0.8), (1, 0.5)], bip=r.uniform(1.2, 1.45), drive=3.5, scale=0.9, breath=0.7)
        s *= env(len(s), 0.01, T * 0.5)
        grunt = growl_bed(0.35, r, f0=70, drive=3) * env(int(0.35 * SR), 0.01, 0.2)
        x = np.zeros(len(s) + int(0.5 * SR))
        place(x, s, 0); place(x, grunt * 0.6, T + 0.05)
        clips[f"Voice/STK_Pursuit_{v}"] = finish(x, 0.9)

    # 9. lost it: a long falling moan that breaks into stutters
    for v in range(3):
        r = np.random.default_rng(800 + v)
        T = r.uniform(2.0, 2.8)
        m = call(T, r, [(0, r.uniform(220, 280)), (0.4, 160), (1, 60)], [(0, 0.7), (0.6, 0.4), (1, 0.1)], bip=1.33, drive=1.8, fry=0.6, scale=0.6)
        stut = (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * curve([(0, 0.5), (0.5, 3), (1, 9)], len(m)) * secs(T)[:len(m)])))
        m *= np.where(np.arange(len(m)) > len(m) * 0.45, 0.35 + 0.65 * stut, 1.0)
        m += ratchet(len(m), r, rate=(6, 12), F=1000) * curve([(0, 0), (0.5, 0), (1, 0.5)], len(m))
        clips[f"Voice/STK_Lost_{v}"] = finish(m * env(len(m), 0.1, 0.8), 0.85)

    # 10. found a hiding place: an excited chatter climbing into a short shriek
    for v in range(3):
        r = np.random.default_rng(900 + v)
        n = int(0.7 * SR)
        chat = ratchet(n, r, rate=(18, 34), F=1400) * curve([(0, 0.3), (1, 1.0)], n)
        sh = call(0.6, r, [(0, 500), (0.3, r.uniform(950, 1150)), (1, 700)], [(0, 0.8), (1, 1.0)], bip=1.24, drive=3.0, scale=0.95)
        sh *= env(len(sh), 0.01, 0.3)
        x = np.zeros(n + len(sh)); place(x, chat * 0.8, 0); place(x, sh, 0.62)
        clips[f"Voice/STK_FoundHide_{v}"] = finish(x, 0.92)

    # foley: hand plants (a bony knock on stone), a skid, a body dragging low
    for v in range(4):
        r = np.random.default_rng(1000 + v)
        n = int(0.35 * SR); t = secs(0.35)[:n]
        knock = np.sin(2 * np.pi * r.uniform(90, 130) * t) * np.exp(-t / 0.04) + reson(noise(n, r), r.uniform(700, 1200), 250) * np.exp(-t / 0.01) * 0.7
        clips[f"Foley/STK_HandPlant_{v}"] = finish(knock + crackle(n, r, 30, 1500, 3500) * 0.05, 0.8, 0.0005, 0.05)
    for v in range(3):
        r = np.random.default_rng(1100 + v)
        T = r.uniform(0.5, 0.8); n = int(T * SR)
        scrape = reson(noise(n, r), curve([(0, 900), (1, 400)], n), 500) * 1.5 + reson(noise(n, r), 2600, 1200) * 0.4
        scrape *= np.clip(0.6 + 0.4 * smooth_noise(n, 40, r), 0, 1) * env(n, 0.01, T * 0.7)
        clips[f"Foley/STK_Skid_{v}"] = finish(scrape + crackle(n, r, 70, 1500, 4000) * 0.4, 0.75)
    for v in range(2):
        r = np.random.default_rng(1200 + v)
        T = 1.2; n = int(T * SR)
        drag = onepole_lp(noise(n, r, "pink"), 700) * np.clip(smooth_noise(n, 3, r) * 0.5 + 0.6, 0, 1) * env(n, 0.2, 0.4)
        clips[f"Foley/STK_Drag_{v}"] = finish(drag + crackle(n, r, 15, 800, 2000) * 0.03, 0.6)
    return clips


def main():
    clips = bank()
    lines = []
    for name, x in clips.items():
        bad = int(np.count_nonzero(~np.isfinite(x)))
        path = os.path.join(OUT, name + ".wav")
        write(path, x)
        lines.append(f"{name:32s} {stats(x)}  nonfinite {bad}")
    rep = os.path.join(HERE, "voice_report.txt")
    with open(rep, "w") as f:
        f.write("\n".join(lines) + "\n")
    print("\n".join(lines)); print(f"{len(clips)} clips -> {OUT}")


if __name__ == "__main__":
    main()
