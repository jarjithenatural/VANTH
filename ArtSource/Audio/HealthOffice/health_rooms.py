"""Office of Public Health: what its rooms sound like. Ventilation, a desk fan, machines, a clock, steam, and the bare rooms; also the few new single sounds.
   python -I health_rooms.py <project root>          own work from noise and sine waves, no recordings, no AI audio
Every loop is periodic (built in the frequency domain, or from tones that fit the length), so it has no seam. Nothing in here is sudden except the blow and the thuds."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from sfxkit import *
import sfxkit; from concurrent.futures import ThreadPoolExecutor
def drift(n,lo,hi,seed): x=noise(n,lo,hi,0,seed); return x/np.abs(x).max()          # slow, irregular, periodic
def tones(t,F,seed,s): r=np.random.default_rng(seed); q=lambda f:round(f*s)/s; return sum(a*np.sin(PI2*q(f)*t+r.uniform(0,6.28)+w*np.sin(PI2*q(.21+.1*i)*t+i)) for i,(f,a,w) in enumerate(F))
def bed():          # air in long ducts, all around: deep, soft, never quite still. Low notes are the same in both ears, the rest is not
    s=24; n=s*SR; low=noise(n,24,170,1.1,11); side=[]
    for e in (0,1): x=noise(n,140,5200,1.9,20+e); x=x*(1+.16*drift(n,.04,.35,30+e)+.05*drift(n,.8,3.,40+e)); x=x+.45*peakf(noise(n,90,1400,.8,50+e),[(176,24,1),(331,40,.7),(560,80,.4)])*(1+.25*drift(n,.05,.4,60+e)); side.append(shape(low*1.1*(1+.12*drift(n,.05,.3,70))+x,[-3.5,-4.5,-9,-16,-26,-40],20))
    out2('Vent_Bed',*side,.55)
def grille():       # standing right under one: a broad breath through tin louvres, with paper strips that tremble in it
    s=14; n=s*SR; x=noise(n,160,7500,.9,81)*(1+.13*drift(n,.1,.9,82)+.07*drift(n,2,7,83)); x+=.6*peakf(noise(n,150,3500,.3,84),[(420,70,1),(880,120,.8),(1650,220,.5)])*(1+.2*drift(n,.2,1.2,85)); g=np.clip(drift(n,.15,.8,86)*2.2-.55,0,1); f=noise(n,1800,8000,.4,87)*np.clip(np.sin(PI2*17*np.arange(n)/SR+2.2*drift(n,.6,3,88)),0,1)**3*g
    out('Air_Vent',shape(x+.30*f,[-15,-7.5,-4,-6.5,-13,-25],22),.6,0)
def blower():       # a big old machine that turns 24.5 times a second: roar of air, belt, bearings
    s=16; n=s*SR; t=T(s); shaft=1+.10*np.sin(PI2*24.5*t)+.05*np.sin(PI2*12.25*t+1); roar=noise(n,55,1500,1.3,91)*shaft*(1+.09*drift(n,.1,.8,92)); belt=noise(n,300,2600,.6,93)*np.clip(np.sin(PI2*4.0*t+.4*np.sin(PI2*.5*t)),0,1)**8*.5; bear=peakf(noise(n,900,7000,0,94),[(1240,60,1),(2480,120,.6),(4100,260,.4)])*(1+.3*np.sin(PI2*24.5*t))
    y=roar+tones(t,((49,.85,.2),(98,.75,.3),(147,.28,.3),(245,.34,.5),(490,.10,.8)),95,s)+belt+.10*bear/bear.std(); out('Blower_Hum',shape(y,[-3.5,-4.5,-8,-13,-22,-36],16),.7,0)
def turning(t,sp,seed):          # a desk fan at speed sp (0 to 1): motor, three blades that chop the air, a cage that is a little loose
    n=len(t); rev=np.cumsum(21*sp)/SR; air=noise(n,170,6500,1.0,seed); air2=noise(n,60,420,.6,seed+1); chop=1+.22*np.sin(PI2*3*rev)+.07*np.sin(PI2*rev+1)+.06*np.sin(PI2*6*rev); y=(air*.9+.8*air2)*chop*(1+.07*drift(n,.2,1.5,seed+2))*sp**1.7
    y+=sp**.5*(.40*np.sin(PI2*100*t)+.26*np.sin(PI2*200*t+1)+.10*np.sin(PI2*300*t+2)+.06*np.sin(PI2*400*t))*(1+.10*np.sin(PI2*rev)); b=peakf(noise(n,700,7000,0,seed+3),[(1180,45,1),(2350,90,.6),(3900,200,.35)]); y+=.16*b/b.std()*(1+.5*np.sin(PI2*rev+.5))*sp
    r=np.random.default_rng(seed+4); w=np.clip(drift(n,.1,.5,seed+5)+.1,0,1); k=np.nonzero(np.diff(np.floor(rev)))[0]; tk=modes(.03,[2100,3400,5200],[.004,.003,.002],[1,.6,.4])
    for i in k: m=min(len(tk),n-i); y[i:i+m]+=tk[:m]*.10*w[i]*r.uniform(.5,1)
    return y
FAN=[-11,-5.5,-4,-8,-14.5,-27]
def fan():
    s=12; n=s*SR; out('Fan_Desk_Loop',shape(turning(T(s),np.ones(n),110),FAN,14),.55,0)
def fanstop():
    t=T(7.2); sp=env(t,(0,1),(.5,.93),(1.6,.62),(3.0,.33),(4.6,.13),(5.8,.04),(6.4,0),(7.2,0)); y=shape(turning(t,sp,130),FAN,10)*env(t,(0,1),(6.3,.9),(7.0,0),(7.2,0)); k=lay(7.2,(0,modes(.1,[900,1700,3300],[.008,.006,.004],[1,.7,.4])*.10),(6.35,modes(.2,[420,1150,2500],[.03,.015,.01],[1,.5,.3])*.05)); out('Fan_Desk_Stop',y+k,.55)
def fridge():       # an old laboratory refrigerator: the compressor on rubber feet, a shelf that answers it, liquid in the pipe
    s=16; n=s*SR; t=T(s); y=tones(t,((49.5,1.,.1),(99,.80,.15),(148.5,.35,.2),(198,.22,.2),(297,.12,.3),(396,.06,.3)),141,s)*(1+.05*drift(n,.1,.6,142))+.40*noise(n,60,900,1.2,143)*(1+.08*np.sin(PI2*49.5*t)); g=np.clip(drift(n,.2,.9,144)*1.8-.6,0,1); y+=.10*peakf(noise(n,300,2500,0,145),[(620,40,1),(910,50,.8),(1330,70,.5)])*np.clip(noise(n,7,24,0,146),0,3)*g; out('Fridge_Hum',shape(y,[-2,-6,-14,-22,-32,-44],14),.55,0)
def cold():         # two coolers under the ceiling: much air, two motors that beat slowly against each other
    s=16; n=s*SR; t=T(s); y=noise(n,120,6000,1.,151)*(1+.10*np.sin(PI2*70.5*t)+.08*drift(n,.1,.7,152))+.7*noise(n,40,260,.6,153)+.55*(np.sin(PI2*99*t)+.9*np.sin(PI2*99.125*t+1))+.25*(np.sin(PI2*198*t)+.8*np.sin(PI2*198.25*t))+.2*np.sin(PI2*49.5*t); out('Cold_Hum',shape(y,[-6,-5,-6,-10,-17,-29],16),.6,0)
def clock():        # tick and tock of a wall clock in a wooden case, once a second
    r=np.random.default_rng(161); y=np.zeros(8*SR+SR)
    for i in range(8):
        o=i%2; a=int((i+r.uniform(-.004,.004)+.05)*SR); f=np.array([[310,560,1240,2350,3900,6100],[270,505,1120,2150,3600,5600]][o])*r.uniform(.99,1.01,6); x=modes(.3,f,[.030,.022,.010,.007,.005,.003],[.55,.5,.7,1,.7,.35])*r.uniform(.88,1); c=modes(.05,[4800,7200],[.0018,.0012],[1,.7])*.5; y[a:a+len(x)]+=x; y[a:a+len(c)]+=c; b=a+int(.018*SR); y[b:b+len(x)]+=x*.22
    y[:SR]+=y[8*SR:]; out('Clock_Loop',y[:8*SR],.5,0)
def steam():        # steam that stands across a passage: wide and white, with the pipe that sings a little under it and drops that spit
    s=10; n=s*SR; x=noise(n,500,17000,.25,171)*(1+.10*drift(n,.5,3,172)+.10*drift(n,6,22,173)); low=noise(n,60,500,.5,174)*(1+.3*drift(n,1,6,175)); wh=peakf(noise(n,1500,6000,0,176),[(2310,35,1),(3480,60,.6)]); r=np.random.default_rng(177); y=x+.35*low+.16*wh/wh.std()*(1+.5*drift(n,.2,1.,178))
    for a in r.uniform(0,s-.1,60): i=int(a*SR); k=noise(int(.03*SR),2500,14000,0,int(r.integers(1e9)))*np.exp(-T(.03)/.005)*r.uniform(.4,1.6); y[i:i+len(k)]+=k
    out('Steam_Loop',shape(y,[-24,-17,-10,-5.5,-4,-7],20),.7,0)
def tone():         # a room in which nothing runs: almost nothing
    s=20; n=s*SR; low=noise(n,22,120,1.2,181); out2('Room_Tone',*[shape(low+.5*noise(n,80,1500,1.6,182+e)*(1+.15*drift(n,.05,.3,184+e)),[-1.5,-7,-15,-25,-36,-48],24) for e in (0,1)],.5)
def blow():         # a heavy body against a steel door, from inside, once
    r=np.random.default_rng(191); y=lay(1.9,(0,modes(1.7,[43,67,96,141,205,288],[.22,.20,.16,.12,.09,.07],[1.6,1.5,1.2,.9,.6,.4],.35,.03)),(0,noise(int(.09*SR),50,1800,.7,192)*np.exp(-T(.09)/.016)*1.2),(.004,tin(1.5,r,.75,.10,70,3800,70,1.1)*.55),*[(a,modes(.12,[610*q,1480*q,2900*q],[.018,.012,.007],[1,.7,.4])*v) for a,q,v in ((.052,1.,.22),(.094,1.12,.15),(.151,.93,.10),(.236,1.05,.06))]); out('Blow',np.tanh(1.7*shape(verb(y,1.7,2600,.26)[:int(3.*SR)],[-4,-4,-7,-12,-21,-34],16)),.95,.0008)
def thud():         # a heavy door that falls into its frame, on felt
    y=lay(1.3,(0,modes(1.1,[51,78,118,176,263],[.16,.13,.10,.07,.05],[1.4,1.2,.8,.5,.3],.2,.03)),(0,noise(int(.12*SR),60,1500,.9,201)*np.exp(-T(.12)/.022)*.9),(.075,modes(.25,[330,760,1450],[.03,.02,.012],[.5,.3,.2])*.35),(.11,modes(.2,[1900,3100],[.01,.007],[.3,.2])*.25)); out('Door_Thud',shape(verb(y,1.5,2400,.26)[:int(2.2*SR)],[-5,-3.5,-8,-14,-23,-36],16),.85,.001)
def heave(name,sd,s,end):          # slats of a roller shutter that is pulled up by hand: they come in bunches, as the arms pull
    r=np.random.default_rng(sd); t=T(s); y=np.zeros(len(t)); at=.02
    while at<s-.30:
        v=np.sin(np.pi*min(1,at/(s-.25)))**.6; x=modes(.16,r.uniform(420,3000,6),r.uniform(.008,.03,6),r.uniform(.3,1,6))*r.uniform(.5,1)*v; i=int(at*SR); m=min(len(x),len(y)-i); y[i:i+m]+=x[:m]; at+=r.uniform(.022,.040)/max(v,.35)
    y+=.40*noise(len(t),90,1400,.9,sd+1)*np.sin(np.pi*np.clip(t/(s-.2),0,1))**.7; L=[(0,y),(0,tin(.5,r,.8,.1,80,3000,50,.7)*.35),(s-.24,tin(.9,r,.9,.12,70,4200,70,.9)*end)]; out(name,shape(verb(lay(s+.9,*L),1.5,3200,.26)[:int((s+1.4)*SR)],[-8,-5,-5,-7,-13,-25],16),.88)
JOBS=[bed,grille,blower,fan,fanstop,fridge,cold,clock,steam,tone,blow,thud,lambda:heave('Shutter_Heave',211,1.25,.35),lambda:heave('Shutter_Stuck',221,.45,1.3)]
if __name__=='__main__':
    with ThreadPoolExecutor(4) as p: [q.result() for q in [p.submit(j) for j in JOBS]]
