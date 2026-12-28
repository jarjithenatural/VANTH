"""The Double: joint motors, a tick, fingers on steel, fingertips and skids on concrete. Everything is calculated here, no recordings. Own work.
python -I double_sfx.py <project>"""
import sys,os; sys.dont_write_bytecode=True; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE+'/../HealthOffice')
import numpy as np, sfxkit as K
from sfxkit import *
K.OUT=sys.argv[1]+'/Assets/Double/Audio'; os.makedirs(K.OUT,exist_ok=True); r=np.random.default_rng(77)
def hit(s,F,D,A,at=.0006): return modes(s,np.array(F),np.array(D),np.array(A))
def burst(ms,lo,hi,s=.12): n=int(s*SR); return noise(n,lo,hi,.3,int(r.integers(1e9)))/2.*np.exp(-np.arange(n)/SR/(ms/1000))
room=lambda x,w=.10:verb(x,.45,5200,w,.004)[:len(x)]
# fingertips on concrete: a hard pad with a nail in it. First the nail, then the weight behind it
for i in range(10):
    s=.20; k=r.uniform(.88,1.14); x=lay(s,(.001,burst(r.uniform(.9,1.6),1800,9500)*1.0),(.0014,hit(.09,[k*2350,k*3710,k*5480],[.010,.007,.005],[.30,.22,.14])),(.0022,hit(.10,[k*310,k*520,k*905],[.016,.012,.009],[.85,.5,.32])),(.004,burst(9,500,3200)*.16)); K.out(f'Dbl_Tap_{i+1:02d}',room(x,.12),.85,.001)
# the box is pulled over concrete: grains that catch and let go, no even hiss
for i in range(5):
    s=r.uniform(.40,.48); t=T(s); n=len(t); g=np.zeros(n); at=.015
    while at<s-.05: j=int(at*SR); L=int(r.uniform(.004,.018)*SR); g[j:j+L]+=np.exp(-np.arange(min(L,n-j))/SR/r.uniform(.002,.007))*r.uniform(.3,1.); at+=r.exponential(.0065)+.0018
    e=env(t,(0,0),(.05,.9),(.16,1),(s*.75,.55),(s,0)); body=noise(n,240,1500,.6,int(r.integers(1e9)))*(.35+g); top=noise(n,1500,7000,.7,int(r.integers(1e9)))*g; x=(body*.62+top*.48)*e; x+=.10*np.sin(PI2*np.cumsum(118+14*slow(n,9,int(r.integers(1e9))))/SR)*e*(.4+g); K.out(f'Dbl_Drag_{i+1}',room(filt(x,130,8000),.12),.8,.006)
# fingers close on a steel handle: four contacts within a twentieth of a second, the handle answers
for i in range(5):
    s=.42; k=r.uniform(.93,1.08); L=[]
    for j in range(4): a=.004+j*r.uniform(.009,.017); L+=[(a,burst(.8,1500,8000)*r.uniform(.5,1)),(a+.0005,hit(.34,[k*640,k*1180,k*1935,k*2870,k*4120],[.075,.060,.042,.030,.018],r.uniform(.2,1,5)*[.5,.6,.45,.3,.16]))]
    L.append((.010,hit(.12,[180,330],[.022,.016],[.7,.4]))); K.out(f'Dbl_Steel_{i+1}',room(lay(s,*L),.14),.85,.001)
for i in range(3): L=[(.006+j*r.uniform(.012,.02),burst(.7,2200,8000)*r.uniform(.3,.8)) for j in range(4)]+[(.03,hit(.12,[720,1290,2210],[.02,.015,.01],[.4,.3,.2]))]; K.out(f'Dbl_Air_{i+1}',room(lay(.26,*L),.1),.7,.001)
# one tick: a small escapement in a closed case
x=lay(.16,(.001,burst(.6,2000,7800)*.8),(.0014,hit(.12,[1480,2320,3660],[.012,.009,.006],[.5,.4,.2])),(.0016,hit(.12,[420,760],[.018,.013],[.6,.35])),(.034,burst(.5,1800,6000)*.18)); K.out('Dbl_Tick',room(x,.12),.7,.001)
# joint motors, a loop: gears that mesh, never quite evenly; a little brush noise. Whole turns fit into the loop, so it has no seam
s=3.; t=T(s); n=len(t); w=1+.012*slow(n,5,31)+.006*slow(n,17,32); ph=np.cumsum(w)/w.sum()*s; x=np.zeros(n)
for f,a in ((62,.50),(124,.42),(186,.30),(248,.20),(372,.16),(496,.12),(620,.06),(868,.035)): x+=a*np.sin(PI2*f*ph+r.uniform(0,6.28))*(1+.18*np.sin(PI2*7*ph+f))
x+=noise(n,700,3400,.8,33)*.055*(1+.6*np.sin(PI2*31*ph))+noise(n,120,600,.5,34)*.09; K.out('Dbl_Motor',filt(x,55,4200),.6,0)
# it is put down on concrete: skids first, then the weight, then the lid
x=lay(.75,(.002,hit(.5,[64,97,151,228,341],[.11,.09,.06,.045,.03],[1,.9,.6,.4,.25])),(.001,burst(2.2,900,6000)*.7),(.021,burst(1.8,1200,6500)*.5),(.022,hit(.3,[415,688,1120,1790,2660],[.07,.055,.04,.028,.02],[.30,.26,.2,.12,.07])),(.058,burst(1.2,1500,7000)*.22),(.06,hit(.25,[530,960,1530],[.05,.04,.03],[.12,.1,.07]))); K.out('Dbl_Land',room(x,.2),.9,.001)
# it hooks onto the frame on the player's back: cloth, one catch, a second one
n=int(.62*SR); c=noise(n,350,3800,.9,41)*env(np.arange(n)/SR,(0,0),(.05,.5),(.14,1),(.26,.35),(.62,0))*.16; x=lay(.62,(0,c),(.150,burst(1.1,1500,7500)*.8),(.151,hit(.3,[510,905,1490,2380],[.05,.04,.028,.02],[.6,.5,.35,.2])),(.153,hit(.2,[120,205],[.05,.035],[.9,.5])),(.238,burst(.9,1700,8000)*.5),(.239,hit(.25,[640,1130,1880],[.04,.03,.02],[.4,.3,.2]))); K.out('Dbl_Latch',room(x,.08),.85,.002)
n=int(.46*SR); x=noise(n,300,4200,1.,42)*env(np.arange(n)/SR,(0,0),(.07,.4),(.17,1),(.30,.4),(.46,0))*(1+.5*slow(n,40,43)); K.out('Dbl_Cloth',x,.7,.01)
x=lay(.2,(.002,burst(1.2,700,3500)*.6),(.003,hit(.15,[240,410,690],[.03,.02,.014],[.7,.5,.3])),(.075,burst(1.,700,3200)*.4),(.076,hit(.12,[215,380],[.025,.018],[.5,.3]))); K.out('Dbl_Refuse',room(x,.08),.7,.001)
import wave
for f in sorted(os.listdir(K.OUT)):
    if f.endswith('.wav'): w=wave.open(K.OUT+'/'+f); q=np.frombuffer(w.readframes(w.getnframes()),'<i2')/32768; X=np.abs(np.fft.rfft(q))**2; F=np.fft.rfftfreq(len(q),1/SR); print(f'{f:18s} {len(q)/SR:.2f} s  peak {np.abs(q).max():.2f}  loud {np.sqrt((q**2).mean()):.3f}  middle {(X*F).sum()/X.sum():.0f} Hz')
