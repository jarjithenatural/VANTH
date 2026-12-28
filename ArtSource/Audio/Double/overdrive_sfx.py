"""The Double in overdrive: its motors far above their speed, the moment it seizes, hot metal that cools, a crank turned five times too fast, a flywheel, a large lamp that strikes.
Everything is calculated here, no recordings. Own work. Writes only its own files, the other sounds of the Double stay as they are.
python -I overdrive_sfx.py <project>"""
import sys,os; sys.dont_write_bytecode=True; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE+'/../HealthOffice')
import numpy as np, wave, sfxkit as K
from sfxkit import *
K.OUT=sys.argv[1]+'/Assets/Double/Audio'; os.makedirs(K.OUT,exist_ok=True); r=np.random.default_rng(1228); seed=lambda:int(r.integers(1e9)); MADE=[]
def save(n,x,p,f): K.out(n,x,p,f); MADE.append(n)
def hit(s,F,D,A): return modes(s,np.array(F,float),np.array(D,float),np.array(A,float))
def burst(ms,lo,hi,s=.12): n=int(s*SR); return noise(n,lo,hi,.3,seed())/2.*np.exp(-np.arange(n)/SR/(ms/1000))
room=lambda x,w=.10,s=.45:verb(x,s,5200,w,.004)[:len(x)]

# ---- the motors, a loop of three seconds. A shaft of 88 turns a second, three pairs of gears on it, none of them quite round. Whole turns fit into the loop
s=3.; t=T(s); n=len(t); w=1+.006*slow(n,4,seed())+.003*slow(n,23,seed()); ph=np.cumsum(w)/w.sum()*s; sh=88.; x=np.zeros(n)
for teeth,a in ((7,.50),(11,.42),(14,.20),(19,.17),(22,.12),(33,.06)):
    f=sh*teeth; am=1+.30*np.sin(PI2*sh*ph+teeth)+.16*np.sin(PI2*(sh/4)*ph+2*teeth); x+=a*am*np.sin(PI2*f*ph+r.uniform(0,6.28)+.25*np.sin(PI2*sh*ph))
for k,a in ((1,.34),(2,.30),(3,.20),(4,.13)): x+=a*np.sin(PI2*sh*k*ph+r.uniform(0,6.28))
br=noise(n,1800,7000,.5,seed())*(.6+.4*np.sin(PI2*sh*2*ph))*.085+noise(n,250,1400,.8,seed())*.13; save('Dbl_Whine',filt(np.tanh(x*.9)+br,70,7200),.62,0)
# ---- it is told to hurry: a relay, and the shafts take up speed
s=.62; t=T(s); f=120+620*(t/s)**1.6; g=np.sin(PI2*np.cumsum(f)/SR)*.22+np.sin(PI2*np.cumsum(f*2.75)/SR)*.10; g*=env(t,(0,0),(.05,.4),(.4,1),(s,0)); x=lay(s,(0,g),(.001,burst(1.,1500,7800)*.8),(.0015,hit(.2,[620,1130,1980,2900],[.035,.026,.018,.012],[.6,.45,.3,.15])),(.003,hit(.15,[165,290],[.03,.02],[.6,.4])),(.047,burst(.7,1700,7000)*.35)); save('Dbl_Engage',room(x,.10),.8,.001)
# ---- it seizes: teeth that catch slower and slower, the arm that stops hard, then heat leaving through every gap
s=2.3; L=[]; at=.004; gap=.013
while gap<.12: k=r.uniform(.9,1.12); L+=[(at,burst(1.6,900,7000)*r.uniform(.6,1)),(at+.0006,hit(.22,[k*410,k*760,k*1290,k*2230,k*3400],[.045,.036,.026,.017,.010],[.8,.7,.5,.32,.15]))]; at+=gap; gap*=1.42
L+=[(at,burst(3.,500,6000)*1.6),(at+.0008,hit(.9,[78,126,203,347,588,921,1470,2310],[.16,.14,.12,.12,.10,.08,.055,.035],[1.5,1.2,.9,.8,.6,.42,.3,.16]))]
n=int((s-at)*SR); h=noise(n,1600,9000,.6,seed())*env(np.arange(n)/SR,(0,0),(.05,.9),(.22,1),(.8,.35),(s-at,0))*(1+.35*slow(n,30,seed()))*.17; save('Dbl_Seize',room(lay(s,(at,h),*L),.20,.9),.92,.001)
# ---- hot metal that gets shorter: one tick, thin and dry, sometimes a second one right behind it
for i in range(6):
    k=r.uniform(.82,1.25); x=[(.001,burst(.35,3000,11000)*.6),(.0012,hit(.16,[k*2140,k*3390,k*4870,k*6900],[.030,.021,.013,.008],r.uniform(.3,1,4)*[.8,.7,.45,.25]))]
    if i%2: x+=[(.031+.02*r.random(),hit(.12,[k*2480,k*3900],[.018,.012],[.22,.15]))]
    save(f'Dbl_Tink_{i+1}',room(lay(.22,*x),.12),.7,.0005)
# ---- the crank at five times the speed of a hand: 36 teeth a second, each a little different, over the gears behind them. A loop of one and a half seconds
s=1.5; n=int(s*SR); x=np.zeros(n); N=55
for i in range(N):
    k=r.uniform(.94,1.06)*(1.05 if i%8==0 else 1); q=burst(.7,1300,6500,.05)*r.uniform(.4,.8); m=hit(.05,[k*540,k*1010,k*1720,k*2680],[.012,.010,.007,.005],[.6,.5,.35,.15]); y=np.zeros(n); j=int((i/N*s+r.uniform(-.0012,.0012))*SR)%n; idx=(j+np.arange(len(q)))%n; np.add.at(y,idx,q); idx=(j+30+np.arange(len(m)))%n; np.add.at(y,idx,m); x+=y*r.uniform(.75,1.05)
t=T(s); x=x/np.abs(x).max()+.12*np.sin(PI2*220*t)*(1+.4*np.sin(PI2*36*t))+.07*np.sin(PI2*440*t+1)+noise(n,160,900,.7,seed())*.05; save('Dbl_CrankRun',filt(x,110,7500),.7,0)
# ---- the flywheel, a loop of four seconds: air that the spokes push, the hum of the dynamo, a bearing. 15 turns, six spokes
s=4.; t=T(s); n=len(t); turn=PI2*15/s*t; sp=.5+.5*np.sin(6*turn); air=noise(n,45,420,1.1,seed())*(.35+.65*sp**2)*.55+noise(n,420,2200,1.,seed())*(.3+.7*sp**3)*.10; hum=sum(a*np.sin(PI2*f*t+p) for f,a,p in ((50,.42,0),(100,.50,.7),(200,.20,1.9),(300,.13,.3),(400,.06,2.2),(600,.035,1.)))*(1+.05*np.sin(turn)); be=noise(n,700,2600,.4,seed())*.035*(1+.5*np.sin(11*turn)); save('Dbl_Wheel',filt(air+hum+be,38,5000),.65,0)
# ---- a large lamp strikes: the contactor under the ceiling, the tin of the shade answers, the coil settles
for i in range(3):
    k=r.uniform(.94,1.07); s=1.1; t=T(s); coil=(.10*np.sin(PI2*100*t)+.07*np.sin(PI2*200*t+1)+.04*np.sin(PI2*300*t))*env(t,(0,0),(.03,1),(.35,.45),(s,0)); x=lay(s,(0,coil),(.001,burst(2.,700,6500)*.9),(.0016,hit(.5,[k*88,k*143,k*236],[.09,.07,.05],[1.,.8,.5])),(.002,hit(.9,[k*478,k*733,k*1120,k*1690,k*2540],[.22,.17,.12,.08,.045],[.30,.26,.18,.10,.05])),(.026,burst(.9,1500,6000)*.3)); save(f'Dbl_Strike_{i+1}',room(x,.16,.8),.88,.001)
for q in MADE:
    w=wave.open(f'{K.OUT}/{q}.wav'); y=np.frombuffer(w.readframes(w.getnframes()),'<i2')/32768; X=np.abs(np.fft.rfft(y))**2; F=np.fft.rfftfreq(len(y),1/SR); print(f'{q:14s} {len(y)/SR:.2f} s  peak {np.abs(y).max():.2f}  loud {np.sqrt((y**2).mean()):.3f}  middle {(X*F).sum()/X.sum():.0f} Hz  seam {abs(y[0]-y[-1]):.3f}')
