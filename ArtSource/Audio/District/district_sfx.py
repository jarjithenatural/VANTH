# The sounds of the residential district that the project had no recording for. Everything is made here from noise and sine waves (own work); only the
# body of the steps on grass is cut from the project's own CC0 concrete steps. python district_sfx.py <Assets/Audio/MemoryStation> <Assets/District/Audio>
import sys, wave, numpy as np
SRC, OUT = sys.argv[1], sys.argv[2]; R = 44100; rng = np.random.default_rng(1986); TAU = 2*np.pi

def save(name, x, peak):
    x = np.atleast_2d(x); x = x*(peak/np.abs(x).max()); x = x + (rng.random(x.shape)-rng.random(x.shape))/65536
    with wave.open(f'{OUT}/{name}.wav', 'wb') as w: w.setnchannels(x.shape[0]); w.setsampwidth(2); w.setframerate(R); w.writeframes((np.clip(x.T, -1, 1)*32767).astype('<i2').tobytes())
    print(f'{name:20s} {x.shape[1]/R:5.1f} s  rms {20*np.log10(np.sqrt((x**2).mean())):6.1f} dB')
def load(name):
    with wave.open(f'{SRC}/{name}.wav') as w: n, c = w.getnframes(), w.getnchannels(); x = np.frombuffer(w.readframes(n), '<i2').reshape(-1, c).mean(1)/32768; r = w.getframerate()
    return x if r == R else np.interp(np.arange(int(len(x)*R/r))*r/R, np.arange(len(x)), x)

def shaped(seconds, gain, block=4096):
    """noise whose spectrum moves with time and whose end runs into its beginning: gain(f, t 0..1) -> amplitude"""
    hop = block//4; n = int(seconds*R)//hop*hop; x = rng.standard_normal(n); win = np.hanning(block+1)[:-1]; f = np.fft.rfftfreq(block, 1/R); y = np.zeros(n)
    for i in range(0, n, hop): at = (np.arange(block)+i) % n; y[at] += np.fft.irfft(np.fft.rfft(x[at]*win)*gain(f, i/n), block)*win
    return y
def wander(cycles, depth, seed):
    """a slow curve round 0 that closes on itself"""
    r = np.random.default_rng(seed); ph = r.random(len(cycles))*TAU; a = r.random(len(cycles))*0.6+0.4; return lambda t: depth*sum(a[k]*np.sin(TAU*c*t+ph[k]) for k, c in enumerate(cycles))/np.sqrt(len(cycles))
bell = lambda f, c, w: np.exp(-(np.log2(np.maximum(f, 1)/c)/w)**2)
low = lambda f, c, o: 1/(1+(f/c)**o)
high = lambda f, c, o: 1-1/(1+(f/c)**o)
def band(x, a, b, o=4): f = np.fft.rfftfreq(len(x), 1/R); return np.fft.irfft(np.fft.rfft(x)*high(f, a, o)*low(f, b, o), len(x))
def env(n, attack, decay): t = np.arange(n)/R; return np.minimum(1, t/attack)*np.exp(-np.maximum(0, t-attack)/decay)
def put(y, x, at, k=1.0): i = int(at*R); n = min(len(x), len(y)-i); y[i:i+n] += x[:n]*k
def room(x, seconds, bright, wet): t = np.arange(int(seconds*3*R))/R; h = band(rng.standard_normal(len(t)), 90, bright, 2)*np.exp(-t/seconds*2.3); h /= np.sqrt((h**2).sum()); n = len(x)+len(h); y = np.fft.irfft(np.fft.rfft(x, n)*np.fft.rfft(h, n), n); y[:len(x)] += x/wet; return y*wet

# --- wind: the body that is always there, and the part that only a gust brings. Left and right are two different airs that share their slow movement
c1, c2, c3 = wander([1, 2, 3], .35, 1), wander([2, 3, 5], .30, 2), wander([1, 3, 4], .4, 3)
def body(s): a = wander([3, 5, 7], .22, s); return lambda f, t: (np.maximum(f, 25)/100)**-.85*high(f, 45, 3)*low(f, 900, 3)*(1+.5*bell(f, 210*2**(c1(t)+a(t)), .5)+.35*bell(f, 430*2**(c2(t)+a(t)), .35))*np.exp(.35*c3(t)+.4*a(t))
save('Wind_Body', np.stack([shaped(26, body(11)), shaped(26, body(12))]), .55)
def gust(s): a = wander([4, 7, 9], .25, s); return lambda f, t: (np.maximum(f, 80)/400)**-.9*high(f, 180, 3)*low(f, 3800, 3)*(.55+1.5*bell(f, 520*2**(c2(t)+a(t)), .22)+.9*bell(f, 910*2**(c1(t)+a(t)*.8), .16)+.35*bell(f, 1650*2**(c3(t)*.6+a(t)), .18))*np.exp(.5*a(t))
save('Wind_Gust', np.stack([shaped(22, gust(21)), shaped(22, gust(22))]), .55)
t1 = wander([3, 5, 8, 13], .55, 31); save('Wind_Twigs', shaped(14, lambda f, t: high(f, 1500, 3)*low(f, 7800, 3)*(np.maximum(f, 200)/2500)**-.7*np.exp(t1(t)), 1024), .5)
# --- the city below: no single car, only a floor of sound; war has made it quiet
def town(s): a = wander([1, 2, 5], .3, s); return lambda f, t: high(f, 28, 4)*low(f, 120, 2.4)*(1+.8*bell(f, 58, .25)*np.exp(a(t)))+.05*bell(f, 330, .7)*np.exp(1.2*a(t))
save('City_Far', np.stack([shaped(24, town(41)), shaped(24, town(42))]), .5)
# --- far guns: the blow has lost everything but its weight on the way, and comes back from the hills
for v in range(4):
    n = int(.9*R); x = band(rng.standard_normal(n), 24, 95+15*v, 3)*env(n, .02+.012*v, .13+.04*v); y = np.zeros(int(6.5*R)); put(y, x, .05)
    if v % 2: put(y, x, .05+rng.uniform(.5, .9), .6)
    for k in range(5): put(y, band(x, 24, 75-8*k, 3), .7+.55*k+rng.uniform(0, .3), .42*.62**k)
    y = room(y, 2.1, 170, .5)[:int(6.5*R)]; y *= np.minimum(1, np.linspace(6, 0, len(y))); save(f'Far_Gun_{v+1}', y, .7)
# --- wet washing in the wind
for v in range(5):
    y = np.zeros(int(1.5*R)); t = .02
    for k in range(rng.integers(2, 5)):
        n = int(.22*R); a = rng.uniform(.35, 1); s = band(rng.standard_normal(n), 380, 2600, 2)*env(n, rng.uniform(.012, .03), rng.uniform(.02, .045)); put(y, s, t, a*.55); put(y, band(rng.standard_normal(n), 60, 190, 3)*env(n, .02, .05), t, a*1.6); t += rng.uniform(.11, .30)
    put(y, band(rng.standard_normal(int(1.1*R)), 700, 4200, 2)*np.hanning(int(1.1*R)), .1, .05); y *= np.minimum(1, np.linspace(8, 0, len(y))); save(f'Cloth_{v+1}', y, .6)
# --- a loose sheet of iron: a plate has hundreds of tones, and the wind knocks it against its nails
for v in range(4):
    f = np.sort(rng.uniform(150, 3600, 90)*(1+.02*v)); d = .30*(f/200)**-.45; t = np.arange(int(.9*R))/R; plate = (np.sin(TAU*f[:, None]*t+rng.random((90, 1))*TAU)*np.exp(-t/d[:, None])*(rng.random((90, 1))+.2)*(f[:, None]/400)**-.55).sum(0); plate *= np.minimum(1, t/.0012)
    y = np.zeros(int(2.4*R)); at, rate = .03, rng.uniform(11, 17)
    while at < 1.35: put(y, plate, at, rng.uniform(.2, 1)*np.sin(np.pi*min(1, (at+.12)/1.5))**1.4); at += rng.uniform(.6, 1.5)/rate
    y = band(y, 130, 3000, 2); y *= np.minimum(1, np.linspace(7, 0, len(y))); save(f'Sheet_{v+1}', y, .55)
# --- a drop into standing water at the foot of the cellar stairs: the bubble under it sings
for v in range(6):
    y = np.zeros(int(.9*R)); n = int(.09*R); t = np.arange(n)/R; f0 = rng.uniform(620, 1250); ph = TAU*np.cumsum(f0*(1+2.2*t/.09*rng.uniform(.3, .6)))/R; put(y, np.sin(ph)*env(n, .002, .014), .012); put(y, band(rng.standard_normal(n), 1800, 7000, 2)*env(n, .0006, .0025), .004, .22)
    if v % 2: put(y, np.sin(ph*1.5)*env(n, .002, .010), .07, .35)
    y = room(y, .75, 3400, .35)[:int(1.7*R)]; y *= np.minimum(1, np.linspace(5, 0, len(y))); save(f'Drip_{v+1}', y, .6)
# --- an old tube lamp: the choke at twice the mains, and the gas
t = np.arange(4*R)/R; hum = sum(a*np.sin(TAU*f*t+p) for f, a, p in ((100, 1, 0), (200, .5, 1), (300, .34, 2.1), (400, .12, .4), (500, .16, 1.2), (700, .07, 2.6), (900, .05, .2), (1300, .02, 1.7), (2100, .012, .9))); save('Lamp_Hum', hum*(1+.05*np.sin(TAU*.5*t)+.04*np.sin(TAU*1.25*t+1))+shaped(4, lambda f, q: bell(f, 4800, .5)*.05, 2048)[:len(t)] if len(shaped(4, lambda f, q: 0*f, 2048)) >= len(t) else hum, .4)
# --- a shoe in dead grass on wet earth: the weight, the soil giving way, and the dry blades
for run in (0, 1):
    for v in range(8):
        n = int(.42*R); y = np.zeros(n); b = load(f'Step_Concrete_{"Run" if run else "Walk"}_{v+1:02d}')[:n]; b = b/np.abs(b).max(); put(y, band(b, 45, 420, 2), 0, 1.5); at = int(np.argmax(np.abs(b)))/R; m = int(.16*R)
        put(y, band(rng.standard_normal(m), 90, 700, 2)*env(m, .010, .032), max(0, at-.012), .55)
        for k in range(30+22*run): q = int(rng.uniform(.003, .012)*R); z = rng.standard_normal(q)*np.hanning(q); u = rng.triangular(0, .05, .24); put(y, z, max(0, at-.03)+u, rng.uniform(.03, .16)*(1-u*2.6))
        w = band(y, 40, 6200, 2); w *= np.minimum(1, np.linspace(6, 0, n))*np.minimum(1, np.arange(n)/60); save(f'Step_Grass_{"Run" if run else "Walk"}_{v+1:02d}', w, .62 if run else .55)
