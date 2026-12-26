"""Sounds of the messaging device, cut out of one CC0 recording and played "through" a small, old loudspeaker.

  python -I messenger_sfx.py <3571.aiff> <out folder>

Source: "Eurosignal", BigSoundBank no. 3571, Joseph Sardin, CC0 1.0: https://bigsoundbank.com/eurosignal-s3571.html
A call on that pager network was six tones of a tenth of a second each. The ring is one such call, twice, as it was sent.
Only the hum of the vibrating motor (Device_Buzz) is calculated here. No AI-generated audio.
"""
import struct, sys
import numpy as np

SR = 48000


def aiff(path):
    b = open(path, 'rb').read(); i = 12; bits = 0; d = b''
    while i < len(b) - 8:
        k = b[i:i + 4]; z = struct.unpack('>I', b[i + 4:i + 8])[0]
        if k == b'COMM': bits = struct.unpack('>h', b[i + 14:i + 16])[0]
        if k == b'SSND': d = b[i + 16:i + 8 + z]
        i += 8 + z + (z & 1)
    assert bits == 16; return np.frombuffer(d[:len(d) // 2 * 2], '>i2').astype(np.float64) / 32768.


def wav(path, x):
    import wave
    x = np.clip(x, -1, 1); w = wave.open(path, 'wb'); w.setnchannels(1); w.setsampwidth(3); w.setframerate(SR); q = (x * 8388607).astype('<i4'); w.writeframes(q.view(np.uint8).reshape(-1, 4)[:, :3].tobytes()); w.close()


def shape(x, f):
    """filter by a curve over frequency"""
    n = 1 << int(np.ceil(np.log2(len(x) + SR // 2))); F = np.fft.rfft(x, n); hz = np.fft.rfftfreq(n, 1 / SR); return np.fft.irfft(F * f(hz), n)[:len(x)]


def fade(x, a, b):
    x = x.copy(); n = int(a * SR); m = int(b * SR)
    if n: x[:n] *= .5 - .5 * np.cos(np.linspace(0, np.pi, n))
    if m: x[-m:] *= .5 + .5 * np.cos(np.linspace(0, np.pi, m))
    return x


def speaker(x, drive=1.6):
    """a coin-sized loudspeaker in a metal case: no low end, a hard middle, a little rattle where it is loud"""
    x = shape(x, lambda f: 1 / (1 + (420 / np.maximum(f, 1)) ** 4)); x = np.tanh(x * drive + .12) - np.tanh(.12)
    return shape(x, lambda f: (1 / (1 + (480 / np.maximum(f, 1)) ** 4)) * (1 / (1 + (f / 4200) ** 6)) * (1 + 1.3 * np.exp(-((f - 2300) / 520) ** 2) + .6 * np.exp(-((f - 1050) / 160) ** 2)))


def case(x, tail=.25):
    """what the case and the table add: a few very short, dull reflections"""
    r = np.random.default_rng(7); y = np.concatenate([x, np.zeros(int(tail * SR))]); out = y.copy()
    for d, g in ((.0011, .34), (.0027, -.22), (.0061, .16), (.013, -.09), (.021, .07), (.034, .05)): k = int(d * SR); out[k:] += g * y[:-k]
    n = int(tail * SR); h = r.normal(size=n) * np.exp(-np.arange(n) / SR / .045); h = shape(h, lambda f: 1 / (1 + (f / 1800) ** 2)); h /= np.sqrt((h ** 2).sum()); w = 1 << int(np.ceil(np.log2(len(y) + n)))
    return out + .10 * np.fft.irfft(np.fft.rfft(y, w) * np.fft.rfft(h, w), w)[:len(y)]


def level(x, db):
    """loudest tenth of a second at db"""
    n = SR // 10; m = max(np.sqrt((x[i:i + n] ** 2).mean()) for i in range(0, max(1, len(x) - n), n // 2)); x = x * 10 ** (db / 20) / m; p = abs(x).max()
    if p > .97: x = np.tanh(x / p * 1.3) / np.tanh(1.3) * .97
    return x


def main(src, out):
    x = aiff(src); cut = lambda a, b: x[int(a * SR):int(b * SR)]
    call = fade(cut(.80, 1.405), .004, .012); gap = np.zeros(int(.17 * SR))
    ring = np.concatenate([call, gap, call * .94]); wav(out + '/Device_Ring.wav', level(case(speaker(ring, 2.0), .35), -15.5))
    wav(out + '/Device_Message.wav', level(case(speaker(np.concatenate([fade(cut(1.005, 1.095), .003, .02), np.zeros(int(.03 * SR)), fade(cut(.905, .995), .003, .03)]), 1.4), .2), -21))
    wav(out + '/Device_Send.wav', level(case(speaker(fade(cut(1.305, 1.365), .002, .03), 1.3), .15), -24))
    # the motor: an off-centre weight at 165 turns a second, and the case drumming on whatever it lies on
    t = np.arange(int(.62 * SR)) / SR; r = np.random.default_rng(3); f = 165 * (1 - np.exp(-t / .05)) + 3 * np.sin(2 * np.pi * 5 * t); p = 2 * np.pi * np.cumsum(f) / SR
    hum = sum(np.sin(k * p + r.uniform(0, 6)) * a for k, a in ((1, 1.), (2, .55), (3, .30), (4, .22), (6, .10))); knock = np.maximum(0, np.sin(p / 2 + .4)) ** 14 * shape(r.normal(size=len(t)), lambda f: (f > 500) * 1 / (1 + (f / 2600) ** 4)) * 1.5
    wav(out + '/Device_Buzz.wav', level(fade(hum * .5 + knock, .03, .09), -24))
    for n in ('Ring', 'Message', 'Send', 'Buzz'): print(n)


if __name__ == '__main__': main(sys.argv[1], sys.argv[2])
