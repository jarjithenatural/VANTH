"""Office of Public Health: the tools its sounds are made with (noise, sine waves, resonances, rooms). Own work."""
import sys,os,wave,numpy as np
ROOT=sys.argv[1]; OUT=ROOT+'/Assets/HealthOffice/Audio'; os.makedirs(OUT,exist_ok=True); SR=48000; R=np.random.default_rng(1914); PI2=2*np.pi
T=lambda s:np.arange(int(s*SR))/SR
def out(name,x,peak=.9,fade=.004):
    x=np.asarray(x,float); x=x-x.mean(); f=int(fade*SR)
    if f: x[:f]*=np.linspace(0,1,f); x[-f:]*=np.linspace(1,0,f)
    x=x/np.abs(x).max()*peak; w=wave.open(f'{OUT}/{name}.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x*32767+R.uniform(-.5,.5,len(x))).astype('<i2').tobytes()); w.close(); print(f'{name:22s}{len(x)/SR:6.2f} s  rms {np.sqrt((x**2).mean()):.3f}')
def noise(n,lo,hi,tilt=0.,seed=None):
    """noise between lo and hi hertz, falling by tilt (1 = pink power); periodic, so a loop has no seam"""
    r=np.random.default_rng(seed) if seed is not None else R; f=np.fft.rfftfreq(n,1/SR); a=np.fft.rfft(r.standard_normal(n)); k=np.maximum(f,1)**(-tilt/2)/(1+(lo/np.maximum(f,.5))**6)**.5/(1+(f/hi)**6)**.5; x=np.fft.irfft(a*k,n); return x/x.std()
def slow(n,rate,seed=None): x=noise(n,rate*.2,rate,0,seed); return x/np.abs(x).max()
def filt(x,lo,hi,o=4): f=np.fft.rfftfreq(len(x),1/SR); return np.fft.irfft(np.fft.rfft(x)/(1+(lo/np.maximum(f,.5))**(2*o))**.5/(1+(f/hi)**(2*o))**.5,len(x))
def peakf(x,F): 
    """resonances of a duct or a room: F = (hertz, width, gain)"""
    f=np.fft.rfftfreq(len(x),1/SR); g=np.zeros_like(f)
    for c,w,a in F: g+=a/(1+((f-c)/w)**2)
    return np.fft.irfft(np.fft.rfft(x)*g,len(x))
def modes(s,F,D,A,bend=0.,bt=.05):
    t=T(s); x=np.zeros(len(t))
    for f,d,a in zip(F,D,A): x+=a*np.sin(PI2*f*(t+bend*bt*(1-np.exp(-t/bt)))+R.uniform(0,6.28))*np.exp(-t/d)
    return x*np.minimum(1,t/.0006)
def verb(x,s=1.6,dark=2600,wet=.35,pre=.012):
    n=int(s*3*SR); t=np.arange(n)/SR; h=noise(n,60,dark,.6)*np.exp(-t*6.9/s); h[:int(pre*SR)]=0; h/=np.sqrt((h**2).sum()); N=len(x)+n; y=np.fft.irfft(np.fft.rfft(x,N)*np.fft.rfft(h,N),N); y[:len(x)]+=0; d=np.zeros(N); d[:len(x)]=x; return d*(1-wet)+y*wet*1.6
def pad(x,s): return np.concatenate([x,np.zeros(max(0,int(s*SR)-len(x)))])
def lay(s,*L):
    y=np.zeros(int(s*SR)); 
    for at,x in L: i=int(at*SR); m=min(len(x),len(y)-i); y[i:i+m]+=x[:m] if m>0 else 0
    return y
def env(t,*P): return np.interp(t,[p[0] for p in P],[p[1] for p in P])
SHEET=np.array([61,94,137,171,212,263,318,377,451,522,634,748,911,1130,1420,1810]); 
def sheet(s,hard=1.,low=1.,bend=.0,jit=.06):
    F=SHEET*R.uniform(1-jit,1+jit,len(SHEET)); D=.42*(90/F)**.55*R.uniform(.6,1.3,len(F)); A=(F/140.)**(-.55/hard)*R.uniform(.4,1,len(F))*np.where(F<150,low,1); return modes(s,F,D,A,bend)*np.clip((s-T(s))/(.3*s),0,1)

BANDS=np.array([49,219,693,2049,5292,12650.]); EDGE=[20,120,400,1200,3500,8000,20000]
def shape(x,want,most=26):
    """turns the balance of a sound towards 'want': share of energy in dB in 20-120, 120-400, 400-1200, 1200-3500, 3500-8000, 8000-20000 Hz"""
    for _ in range(3):
        X=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/SR); P=np.abs(X)**2; tot=P.sum(); have=np.array([10*np.log10(P[(f>=a)&(f<b)].sum()/tot+1e-12) for a,b in zip(EDGE,EDGE[1:])]); g=np.clip(np.array(want)-have,-most,most); x=np.fft.irfft(X*10**(np.interp(np.log(np.maximum(f,1)),np.log(BANDS),g)/20),len(x)); x/=np.abs(x).max()
    return x
def tin(s,r,hard=1.,glide=.06,lo=58,hi=7600,k=110,ring=1.):
    """a thin sheet that is struck or snaps over: a hundred modes; the high ones are fed by the low ones, so they come a few thousandths later; tension lets the pitch fall"""
    t=T(s); x=np.zeros(len(t)); F=lo*(hi/lo)**np.sort(r.uniform(0,1,k)); 
    for f in F: d=ring*.34*(260/f)**.62*r.uniform(.5,1.6); w=.0005+.011*(f/2500)**.5*r.uniform(.3,1.4)/hard; A=(f/300)**(-.30/hard)*r.uniform(.25,1)*min(1,(f/130)**1.2); x+=A*np.sin(PI2*f*(t+glide*r.uniform(.5,1.3)*.05*(1-np.exp(-t/.05)))+r.uniform(0,6.28))*(1-np.exp(-t/w))*np.exp(-t/d)
    x*=np.clip((s-t)/(.35*s),0,1)**2; return x/np.abs(x).max()          # never cut off: a cut is heard as a click
def click(r,ms=3.,lo=700,hi=9000): n=int(.03*SR); return noise(n,lo,hi,.2,int(r.integers(1e9)))*np.exp(-np.arange(n)/SR/(ms/1000))*.4
def conv(x,h): N=len(x)+len(h); return np.fft.irfft(np.fft.rfft(x,N)*np.fft.rfft(h,N),N)[:len(x)]
def out2(name,l,r,peak=.6):
    """two channels, for the sounds that lie around the listener"""
    x=np.stack([l-l.mean(),r-r.mean()],1); x=x/np.abs(x).max()*peak; w=wave.open(f'{OUT}/{name}.wav','wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x*32767+R.uniform(-.5,.5,x.shape)).astype('<i2').tobytes()); w.close(); print(f'{name:22s}{len(x)/SR:6.2f} s  rms {np.sqrt((x**2).mean()):.3f}  two channels')
