"""The sound of the broadcast: voice, a station melody of its own, room tone, rain. Everything but the voice is calculated here.
   python -I civic9_sound.py <voice folder> <work folder>      writes <work>/civic9.wav (48 kHz, mono: it comes out of one television)"""
import json, sys, wave, numpy as np
VOICE, WORK = sys.argv[1:3]; R = 48000; T = json.load(open(f'{WORK}/timeline.json')); N = int(T['length'] * R); mix = np.zeros(N); rng = np.random.default_rng(9)
def wav(p):
    with wave.open(p) as w: b = np.frombuffer(w.readframes(w.getnframes()), np.uint8).reshape(-1, 3); return ((b[:, 0].astype(np.int32) | b[:, 1].astype(np.int32) << 8 | b[:, 2].astype(np.int32) << 16) << 8 >> 8) / 8388608.
def lay(a, at, v=1.): i = int(at * R); a = a[:max(0, N - i)]; mix[i:i + len(a)] += a * v
def band(a, lo, hi, s=1.): F = np.fft.rfft(a); f = np.fft.rfftfreq(len(a), 1 / R) + 1e-6; return np.fft.irfft(F / np.sqrt(1 + (lo / f) ** (4 * s)) / np.sqrt(1 + (f / hi) ** (4 * s)), len(a))
def noise(sec, lo, hi): a = band(rng.normal(size=int(sec * R)), lo, hi); return a / a.std()
def fade(a, i, o): a = a.copy(); i, o = int(i * R), int(o * R); a[:i] *= np.linspace(0, 1, i) ** 2; a[-o:] *= np.linspace(1, 0, o) ** 2; return a
def bell(f, sec, soft=1.):      # felt hammer on a metal bar, a little like an old electric piano
    t = np.arange(int(sec * R)) / R; a = np.sin(2 * np.pi * f * t + 1.3 * soft * np.exp(-t * 5) * np.sin(2 * np.pi * f * 2 * t)) * np.exp(-t * 1.5) + .20 * np.sin(2 * np.pi * f * 4.02 * t) * np.exp(-t * 7); return fade(a, .004, .25)
def pad(fs, sec, i=.9, o=1.6): t = np.arange(int(sec * R)) / R; a = sum(np.sin(2 * np.pi * f * d * t + p) / (1 + k) for f in fs for k, (d, p) in enumerate(((1., 0.), (1.003, 1.), (2.001, 2.)))); return fade(a / len(fs), i, o)
def drum(sec=1.6): t = np.arange(int(sec * R)) / R; return np.sin(2 * np.pi * (52 * t + 9 * (1 - np.exp(-t * 18)) / 18 * 8)) * np.exp(-t * 3.6) + .10 * noise(sec, 200, 1800) * np.exp(-t * 40)
n = lambda m: 440 * 2 ** ((m - 69) / 12)
# the station's five notes; at the end of the programme the last one does not come home
OPEN = ((.30, 62), (.75, 69), (1.20, 67), (1.65, 64), (3.45, 69), (3.90, 74)); [lay(bell(n(m), 3.2), at, .17) for at, m in OPEN]; [lay(bell(n(m - 12), 3.2), at, .06) for at, m in OPEN]; lay(pad([n(50), n(57), n(62)], 4.2), 0., .085); lay(pad([n(43), n(50), n(59)], 4.0, .5, 1.9), 3.35, .10); [lay(drum(), at, v) for at, v in ((.28, .20), (1.62, .13), (3.42, .24))]
c = T['shots'][-1]['a']; [lay(bell(n(m), 4., .7), c + at, .13) for at, m in ((.35, 62), (.95, 69), (1.55, 67), (2.30, 63))]; lay(pad([n(50), n(57)], 6.0, 1.2, 2.6), c + .1, .07); lay(drum(), c + .33, .12)
for s in T['shots'][1:-1]:
    d, k, at = s['b'] - s['a'], s['kind'], s['a']; m = lambda lo, hi: fade(noise(d, lo, hi), .06, .06)
    if k in ('anchor', 'advice', 'shelter', 'statement', 'corridor', 'prices'): lay(m(90, 900), at, .0022)      # air in a studio
    if k in ('road', 'tram', 'stadium'): lay(m(500, 7000), at, .0075); lay(m(60, 300), at, .010)                # rain and a city far away
    if k == 'market': lay(m(120, 1200), at, .008)
    if k in ('corridor', 'shelter'): t = np.arange(int(d * R)) / R; lay(fade(sum(np.sin(2 * np.pi * 100 * j * t) / j ** 1.2 for j in (1, 2, 3, 5)), .08, .08), at, .0045)      # lamps
    if k in ('advice', 'weather', 'prices', 'stadium', 'tram'): t = np.linspace(0, 1, int(.42 * R)); lay(noise(.42, 300, 2600) * np.sin(np.pi * t) ** 2, at, .010)
for name, at in T['voice']: lay(wav(f'{VOICE}/{name}.wav'), at, 1.15)
F = np.fft.rfft(mix); f = np.fft.rfftfreq(N, 1 / R) + 1e-6; F *= 1 / np.sqrt(1 + (115 / f) ** 6) / np.sqrt(1 + (f / 11500) ** 6) * (1 + .35 * np.exp(-(np.log2(f / 2800)) ** 2)); mix = np.fft.irfft(F, N); mix = np.tanh(mix * 1.5) / 1.5; mix *= .84 / np.abs(mix).max(); mix[:480] *= np.linspace(0, 1, 480); mix[-2400:] *= np.linspace(1, 0, 2400)
with wave.open(f'{WORK}/civic9.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((mix * 32767).astype('<i2').tobytes())
r = lambda a, b: 20 * np.log10(np.sqrt((mix[int(a * R):int(b * R)] ** 2).mean()) + 1e-9); print('## opening', round(r(.3, 6), 1), 'voice', round(r(*[x for x in (T['voice'][0][1], T['voice'][0][1] + 4)]), 1), 'silence at the end', round(r(T['shots'][-2]['silent'] + .5, T['shots'][-2]['b'] - .2), 1), 'closing', round(r(c + .3, c + 5), 1), 'dB')
