"""The voice of the Civic 9 newsreader (TV in Room 380). Speaks every line of civic9_script.json with Kokoro-82M (Apache 2.0), all on this computer.
   <env>/python -I civic9_voice.py <folder with model.onnx and <voice>.bin> <civic9_script.json> <output folder>"""
import json, os, sys, tempfile
sys.stdout.reconfigure(encoding='utf8')
import numpy as np, soundfile as sf
from kokoro_onnx import Kokoro
M, SCRIPT, OUT = sys.argv[1:4]
VOICE, SPEED, DEEPER = 'bf_emma', 0.98, 1.035          # said a little faster, then played a little lower: an older voice
v = os.path.join(tempfile.mkdtemp(), 'voices.npz'); np.savez(v, **{VOICE: np.fromfile(f'{M}/{VOICE}.bin', np.float32).reshape(-1, 1, 256)})
k = Kokoro(f'{M}/model.onnx', v); os.makedirs(OUT, exist_ok=True); RATE = 48000; length = {}
for line in json.load(open(SCRIPT, encoding='utf8'))['voice']:
    a, sr = k.create(line['say'], voice=VOICE, speed=SPEED * line.get('pace', 1.0) * DEEPER, lang='en-gb'); a = np.asarray(a, np.float64)
    loud = np.abs(a) > 0.012; i, j = np.argmax(loud), len(a) - np.argmax(loud[::-1]); a = a[max(0, i - 500):j + 1800]
    n = int(len(a) * RATE / sr * DEEPER); F = np.fft.rfft(a, len(a)); G = np.zeros(n // 2 + 1, complex); m = min(len(F), len(G)); G[:m] = F[:m]; b = np.fft.irfft(G, n) * n / len(a)
    f = min(240, n // 4); b[:f] *= np.linspace(0, 1, f); b[-f:] *= np.linspace(1, 0, f); b *= 0.10 / np.sqrt(np.mean(b[np.abs(b) > 0.01] ** 2)); b = np.tanh(b * 1.1) / 1.1
    sf.write(f"{OUT}/{line['id']}.wav", b.astype(np.float32), RATE, subtype='PCM_24'); length[line['id']] = round(n / RATE, 2); print(line['id'], length[line['id']], 's  peak', round(float(np.abs(b).max()), 2), k.tokenizer.phonemize(line['say'], 'en-gb')[:110])
json.dump(length, open(f'{OUT}/length.json', 'w'), indent=1); print('total', round(sum(length.values()), 1))
