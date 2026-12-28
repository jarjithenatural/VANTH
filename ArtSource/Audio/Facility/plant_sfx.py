"""The Plant: its sounds. Cut from CC0 recordings (University of Southern California and Sunset Editorial collections on the Internet Archive; list in Assets/Facility/CREDITS.md)
and layered with own weight, resonance and room. Numpy only:   python -I plant_sfx.py <project root> [name part]"""
import sys,os,glob,struct,numpy as np
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE+'/../HealthOffice'); import sfxkit as K; from sfxkit import *
OUT=K.OUT=ROOT+'/Assets/Facility/Plant/Audio'; os.makedirs(OUT,exist_ok=True); K.R=R=np.random.default_rng(1973); ONLY=sys.argv[2] if len(sys.argv)>2 else ''
DIRS=[ROOT+'/Blender Graphics/cc0_facility/sound',ROOT+'/Handoff/downloads_cc0/archive_org_usc']; had={}
def rec(part):
    if part in had: return had[part]
    p=[f for d in DIRS for f in glob.glob(d+'/*.wav') if part in os.path.basename(f)]; assert len(p)>=1,part; b=open(p[0],'rb').read(); i=b.find(b'fmt '); fmt,ch,sr,_,_,bits=struct.unpack('<HHIIHH',b[i+8:i+24]); j=b.find(b'data',i); n=struct.unpack('<I',b[j+4:j+8])[0]; d=b[j+8:j+8+n]
    if bits==16: x=np.frombuffer(d[:len(d)//2*2],'<i2').astype(float)/32768
    elif bits==24: a=np.frombuffer(d[:len(d)//3*3],np.uint8).reshape(-1,3).astype(np.int32); x=((a[:,0]<<8|a[:,1]<<16|a[:,2]<<24)>>8)/8388608.
    else: x=np.frombuffer(d[:len(d)//4*4],'<f4' if fmt==3 else '<i4').astype(float)/(1 if fmt==3 else 2147483648.)
    x=x[:len(x)//ch*ch].reshape(-1,ch).mean(1); assert sr==SR; had[part]=x; return x
def cut(part,a,s,pitch=1.,fi=.003,fo=.08,first=True):
    """s seconds from second a, played at another speed, loudest point 1; it starts right at the blow"""
    x=rec(part); y=x[int(a*SR):int((a+s*pitch+.15)*SR)]
    if first: k=np.abs(y[:int(.14*SR)]); h=np.argmax(k>.30*np.abs(y[:int(.3*SR)]).max()); y=y[max(0,h-int(.004*SR)):]
    n=int(s*SR); y=np.interp(np.arange(n)*pitch,np.arange(len(y)),y,right=0.); t=np.arange(n)/SR; y=y*np.clip(t/fi,0,1)*np.clip((s-t)/fo,0,1); return y/np.abs(y).max()
def low(s,f,d,drop=.25): t=T(s); return np.sin(PI2*f*(t+drop*d*(1-np.exp(-t/d))))*np.exp(-t/d)*np.clip(t/.002,0,1)
def ring(s,F,d=.5,a=1.): return modes(s,F,[d*(F[0]/f)**.5 for f in F],[a*(F[0]/f)**.4 for f in F])
def loop(part,a,s,x=1.2,even=.75,pitch=1.):
    """a calm stretch as a ring: its end runs into its beginning, its swelling is evened out"""
    y=rec(part)[int(a*SR):]; n,f=int(s*SR),int(x*SR); y=np.interp(np.arange(n+f)*pitch,np.arange(len(y)),y); k=int(.6*SR); e=np.sqrt(np.convolve(np.pad(y*y,k//2,'reflect'),np.ones(k)/k,'same')[k//2:k//2+len(y)])+1e-9; y=y*(e.mean()/e)**even; t=np.linspace(0,np.pi/2,f); o=y[:n].copy(); o[:f]=y[:f]*np.sin(t)+y[n:n+f]*np.cos(t); return o/o.std()
def around(x,want,most=16.):
    """shape() for a ring"""
    F=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/SR); g=np.zeros(6)
    for _ in range(6): P=np.abs(F*10**(np.interp(np.log(np.maximum(f,1)),np.log(BANDS),g)/20))**2; now=np.array([10*np.log10(P[(f>=a)&(f<b)].sum()/P.sum()+1e-12) for a,b in zip(EDGE,EDGE[1:])]); g=np.clip(g+(np.array(want)-now)*.8,-most,most)
    y=np.fft.irfft(F*10**(np.interp(np.log(np.maximum(f,1)),np.log(BANDS),g)/20)*(f>28),len(x)); return y/y.std()
def hum(n,A,f0=50.):
    """mains hum, whole periods in the ring"""
    t=np.arange(n)/SR; return sum(a*np.sin(PI2*f0*k*t+R.uniform(0,6.28)) for k,a in A.items())
def w(name,x,peak=.9,fade=.004):
    if ONLY in name: K.out('Pla_'+name,x,peak,fade)
def ringloop(name,x,peak=.7):
    if ONLY in name: K.out('Pla_'+name,x,peak,0)
S='Metal_Thump'; HIT='METLImpt'; CL='MECHClik'; LK='MECHLock'; SQ='Squeaky_Wheel'; RD='Metal Rattling Door'; CH='Chains_Dragging'; BX='boxcar'; GI='GIRDERS'
# ---------------------------------------------------------------- shutters
for i,(a,p) in enumerate(((.25,.86),(.70,.92),(3.15,.84),(4.10,.9),(8.40,.88))): w(f'Chain_{i+1}',shape(lay(.55,(0,cut(CH,a,.42,p,fo=.16)),(0,.25*ring(.3,[940,1560,2480,3900],.05))),[-24,-13,-7,-4,-6,-17]),.8)
for i,(a,p) in enumerate(((7.45,.72),(7.75,.78),(11.55,.7),(17.65,.76))): w(f'Slat_{i+1}',shape(lay(.62,(0,cut(RD,a,.5,p,fo=.22)),(0,.35*low(.3,88,.05))),[-13,-6,-4,-8,-15,-26]),.82)
w('Shutter_Stop',shape(lay(1.3,(0,cut(BX,1.30,.9,.86,fo=.4)),(0,.8*low(.6,62,.10)),(.05,.4*cut(RD,8.2,.8,.8,fo=.4))),[-7,-5,-6,-10,-17,-28]),.9)
# ---------------------------------------------------------------- water
n=6*SR; ringloop('Drain_Loop',around(loop('WATRFlow',10,6)*.8+loop('AIRHiss',14,6)*.6+filt(noise(n,500,9000,.4),400,9000)*.25,[-26,-15,-7,-4,-6,-13]),.7)
ringloop('Line_Loop',around(peakf(loop('WATRFlow',50,8),[(210,60,1.),(430,90,.8),(760,140,.5),(1300,260,.25)])+.2*noise(8*SR,60,300,.8),[-12,-4,-5,-12,-24,-40]),.6)
w('Valve_Strain',shape(lay(1.5,(0,cut('Large_Metal_Squeak',5.55,1.4,.56,fi=.05,fo=.6,first=False)),(.02,.4*cut(GI,30.3,1.1,.5,fi=.05,fo=.5,first=False))),[-14,-6,-4,-8,-18,-34]),.8)
for i,(a,p) in enumerate(((5.05,.55),(9.75,.6),(13.40,.52),(16.25,.58))): w(f'Valve_Turn_{i+1}',shape(lay(.62,(0,cut(SQ,a,.55,p,fi=.04,fo=.3)),(0,.5*cut(LK,2.45,.2,.6)),(0,.12*noise(int(.55*SR),200,2200,.8)*np.hanning(int(.55*SR)))),[-22,-9,-4,-6,-13,-25]),.75)
w('Valve_Seat',shape(lay(1.1,(0,cut(S,.65,.9,.62,fo=.5)),(0,.7*low(.5,74,.09)),(0,.5*cut(HIT,2.90,.6,.6,fo=.4))),[-9,-5,-4,-9,-18,-30]),.9)
for i in range(5):      # a drop into a finger of water: the plop is a bubble that rings and climbs
    s=.32; t=T(s); f=R.uniform(620,1250); b=np.sin(PI2*(f*t+f*.9*t*t*3))*np.exp(-t/R.uniform(.016,.030))*np.clip(t/.001,0,1); c=np.sin(PI2*(f*1.9*t+f*3*t*t))*np.exp(-t/.010)*.35; w(f'Drip_{i+1}',lay(s,(0,.35*click(R,1.2,2200,11000)),(.007,b),(R.uniform(.045,.08),.55*c)),.7)
# ---------------------------------------------------------------- switchgear
w('Switch_Close',shape(lay(1.5,(0,cut(HIT,5.10,1.0,.62,fo=.6)),(.012,.8*cut(HIT,.55,.6,.8,fo=.4)),(0,1.0*low(.6,58,.085)),(.028,.5*cut(LK,2.90,.25,.7)),(.07,.25*ring(1.2,[212,347,561,890,1340],.32))),[-7,-6,-5,-8,-14,-24]),.95)
w('Switch_Drop',shape(lay(1.2,(0,cut(HIT,.55,.8,.74,fo=.5)),(.03,.7*cut('Shaking prison',7.75,.5,.8,fo=.3)),(0,.8*low(.5,66,.07))),[-9,-6,-4,-7,-14,-25]),.92)
t=T(1.7); w('Fault_Bang',shape(lay(1.9,(0,cut('ELECSprk',.15,.55,.8,fo=.4)*1.0),(0,1.2*low(.9,46,.13)),(0,.9*cut(HIT,5.10,.8,.5,fo=.5)),(.02,.35*filt(noise(len(t),200,9000,.6),150,8000)*np.exp(-t/.16)),(.05,.3*cut('ELECArc',11.2,.7,.9,fo=.6))),[-5,-6,-6,-7,-9,-15]),.95)
w('Spring',shape(lay(.9,(0,cut(LK,7.55,.4,.62,fo=.25)),(.02,.6*cut(CL,1.0,.3,.7)),(.01,.35*ring(.8,[486,731,1290,1960],.16))),[-16,-8,-4,-6,-12,-22]),.85)
w('Relay',shape(lay(.25,(0,cut(CL,.70,.12,.9)),(.006,.35*cut(CL,1.65,.1,1.1)),(0,.25*low(.12,170,.02))),[-30,-12,-5,-4,-8,-18]),.8)
for i,(a,p) in enumerate(((.70,1.1),(1.00,1.0),(1.65,1.15),(12.60,1.05))): w(f'Chatter_{i+1}',shape(cut(CL,a,.09,p,fo=.05),[-34,-15,-6,-3,-7,-17]),.75)
w('Throw_On',shape(lay(.7,(0,cut(HIT,8.10,.45,.86,fo=.3)),(0,.6*cut(LK,10.15,.25,.75)),(0,.5*low(.3,96,.045)),(.02,.18*ring(.6,[330,540,910],.15))),[-12,-7,-4,-7,-13,-23]),.88)
w('Throw_Off',shape(lay(.7,(0,.7*cut(LK,15.65,.25,.7)),(.045,cut(HIT,10.40,.45,.8,fo=.3)),(.045,.45*low(.3,88,.045))),[-12,-7,-4,-7,-14,-24]),.85)
for i,(a,p) in enumerate(((1.00,.74),(.70,.72),(12.60,.70),(15.70,.73),(19.55,.71))): w(f'Tooth_{i+1}',shape(lay(.35,(0,cut(CL,a,.2,p,fo=.12)),(0,.35*low(.2,120,.03)),(0,.25*ring(.3,[640,1080,1730],.06))),[-20,-9,-4,-6,-12,-22]),.82)
ringloop('Switch_Hum',around(hum(6*SR,{2:1.,4:.45,6:.32,8:.12,10:.10,12:.07,18:.03})+.05*noise(6*SR,300,5000,.7),[-4,-4,-10,-22,-34,-48]),.55)
# ---------------------------------------------------------------- shaft lock, damper
for i,(a,p) in enumerate(((7.10,.74),(8.50,.8),(16.25,.72),(10.05,.78))): w(f'Clamp_{i+1}',shape(lay(.5,(0,cut(SQ,a,.42,p,fi=.03,fo=.22)),(0,.3*cut(LK,4.20,.15,.8))),[-26,-12,-5,-4,-11,-22]),.7)
w('Clamp_Off',shape(lay(1.6,(0,cut(HIT,12.80,1.1,.55,fo=.7)),(.0,.8*cut('Metal_Clangs',10.70,.5,.7,fo=.3)),(0,.8*low(.5,70,.08)),(.21,.35*cut(HIT,15.30,.5,.7,fo=.35)),(.33,.16*cut(HIT,10.40,.4,.75,fo=.3))),[-10,-6,-4,-7,-14,-25]),.92)
for i,(a,p) in enumerate(((5.05,.42),(8.50,.45),(11.30,.44))): w(f'Damper_{i+1}',shape(lay(.5,(0,.6*cut(SQ,a,.45,p,fi=.05,fo=.25)),(0,.5*cut(CL,1.95+.0*i,.12,.6)),(0,.3*noise(int(.45*SR),150,1800,.8)*np.hanning(int(.45*SR))*.3)),[-20,-8,-4,-8,-15,-27]),.7)
w('Damper_End',verb(shape(lay(1.1,(0,cut('Sliding Metal Door Closes',1.88,.8,.72,fo=.5)),(0,.6*low(.5,57,.10)),(0,.4*tin(.9,R,.8,.05,70,4000,60,1.3))),[-8,-4,-6,-12,-20,-32]),1.5,1600,.3),.88)
# ---------------------------------------------------------------- blower
n=8*SR; ringloop('Motor_Loop',around(loop('Constant High-Speed',12,8)*.7+loop('Generator building',4,8)*.55+hum(n,{2:1.1,4:.5,6:.25,1:.4}),[-5,-4,-7,-10,-17,-30]),.72)
ringloop('Air_Loop',around(loop('MACHHvac',3,10)*.8+noise(10*SR,40,3000,1.1)*.45,[-7,-3,-7,-13,-21,-33]),.72); ringloop('Bearing_Loop',around(loop('MOTRTurb',5,6),[-26,-10,-4,-6,-14,-28]),.55)
w('Clutch',shape(lay(1.2,(0,cut(HIT,2.90,.7,.6,fo=.4)),(0,.8*low(.5,72,.07)),(.06,.6*cut(HIT,.55,.5,.7,fo=.35)),(.10,.3*cut('Shaking prison',9.90,.5,.7,fo=.3))),[-8,-5,-5,-8,-15,-27]),.92)
n=int(2.6*SR); t=T(2.6); g=cut('Factory Machines',8,2.6,.62,fi=.05,fo=.3,first=False); w('Growl',shape(lay(2.8,(0,(g+.8*np.sin(PI2*np.cumsum(38*np.exp(-t/1.2)+11)/SR))*env(t,(0,0),(.12,1),(.7,.9),(2.4,0))),(0,.7*cut(HIT,2.90,.6,.5,fo=.4)),(1.9,.4*cut(S,1.25,.6,.6,fo=.4))),[-5,-4,-7,-12,-20,-32]),.88)
w('Screech',shape(lay(1.5,(0,cut(GI,42.0,1.2,.72,fi=.01,fo=.7,first=False)),(0,.8*cut(HIT,5.10,.7,.5,fo=.4)),(0,.6*low(.5,64,.08))),[-9,-7,-4,-6,-15,-28]),.88)
w('Blower_Drop',shape(lay(2.4,(0,cut(HIT,5.10,.9,.58,fo=.5)),(0,1.*low(.6,52,.09)),(.05,.35*cut('Vari-Speed',14,2.2,.7,fi=.05,fo=1.9,first=False)*env(T(2.2),(0,1),(1.,.4),(2.2,0)))),[-6,-5,-5,-9,-17,-28]),.92)
t=T(4.6); w('Catch',shape(lay(4.8,(0,cut(HIT,5.10,.8,.5,fo=.5)),(0,1.1*low(.8,44,.14)),(.05,.8*cut('Vari-Speed',6.3,4.5,.8,fi=.3,fo=1.6,first=False)*env(T(4.5),(0,.3),(.5,.9),(3.,.8),(4.5,0))),(.02,.45*np.sin(PI2*np.cumsum(30+70*(1-np.exp(-t/1.8)))/SR)*env(t,(0,0),(.2,1),(3,.6),(4.6,0)))),[-5,-4,-7,-10,-17,-29]),.92,.02)
# ---------------------------------------------------------------- hand, doors, lift
w('Arm_Take',shape(lay(.9,(0,.5*cut(LK,4.20,.25,.8)),(.16,.35*cut('Short door latch',.28,.3,.8)),(.10,.18*noise(int(.4*SR),400,5000,.5)*np.hanning(int(.4*SR))*.4),(.42,.4*cut(CL,6.40,.15,.8))),[-24,-10,-4,-5,-10,-20]),.7)
w('Door_Bar',shape(lay(.9,(0,cut(LK,22.10,.3,.62)),(.03,.8*cut('Shaking prison',1.15,.5,.8,fo=.3)),(0,.6*low(.3,92,.05))),[-13,-6,-4,-7,-13,-23]),.88); w('Door_Swing',shape(cut('DOORPrisn_Jail',14.8,1.7,.8,fi=.12,fo=.8,first=False),[-16,-6,-3,-8,-18,-34]),.55); w('Door_Hit',shape(lay(.8,(0,cut('Sliding Metal Door Closes',1.88,.6,.95,fo=.4)),(0,.7*low(.4,74,.06))),[-8,-4,-6,-12,-22,-34]),.85)
w('Door_Rattle',shape(cut('G31-39-Locked',4.50,.75,.95,fo=.3),[-12,-4,-4,-9,-17,-28]),.8); w('Lift_Thud',verb(shape(lay(.9,(0,cut(BX,.85,.6,.6,fo=.4)),(0,.7*low(.5,48,.11))),[-5,-4,-9,-16,-27,-40]),1.3,900,.4),.85); t=T(.34); w('Refuse',shape(lay(.55,(0,cut(CL,1.95,.12,.9)),(.03,.35*hum(len(t),{2:1.,4:.6,6:.5,10:.3})*np.clip(t/.01,0,1)*np.clip((.34-t)/.02,0,1)),(.37,.6*cut(CL,.70,.1,.85))),[-14,-6,-5,-8,-16,-28]),.7)
# ---------------------------------------------------------------- events
w('Blow',shape(lay(2.0,(0,cut(BX,1.30,.8,.62,fo=.5)),(0,.9*cut('Metal_Clangs',10.70,.6,.45,fo=.4)),(0,1.3*low(.8,49,.12)),(.01,.6*tin(1.4,R,1.,.05,58,5200,90,1.5)),(.09,.45*cut(RD,24.40,1.2,.75,fo=.8))),[-6,-5,-5,-9,-15,-26]),.98)
w('Bar_Slide',shape(lay(2.0,(0,.55*cut('METLFric',1.0,.75,.7,fi=.05,fo=.15,first=False)),(.72,cut(HIT,7.95,.9,.72,fo=.7)),(.72,.4*ring(1.2,[318,871,1690,2790],.35)),(.90,.5*cut(HIT,10.40,.6,.8,fo=.4)),(1.03,.28*cut(HIT,10.40,.5,.84,fo=.4)),(1.12,.16*cut(HIT,10.40,.4,.88,fo=.3))),[-22,-9,-4,-5,-11,-20]),.85)
t=T(2.2); w('Air_Burst',shape(lay(2.4,(0,.8*cut('Banging_Metal_Pipe',8.60,.4,.7,fo=.25)),(.015,cut('AIRBrst',1.28,1.5,.62,fi=.004,fo=1.2)*env(T(1.5),(0,1),(.25,.75),(1.5,.25))),(.25,.30*filt(rec('WATRStm')[SR*3:SR*3+int(2.1*SR)],600,9000)/.06*.35*env(T(2.1),(0,0),(.3,1),(1.1,.3),(2.1,0)))),[-24,-12,-7,-4,-6,-12]),.92)
t=T(1.7); w('Relay_Buzz',shape(cut('ELECArc',12.0,1.7,.8,fi=.05,fo=.1,first=False)*.6+.5*hum(len(t),{2:1.,4:.7,6:.6,8:.4,12:.3})/2,[-18,-7,-5,-6,-9,-18]),.6); w('Relay_Snap',shape(lay(.9,(0,cut('ELECSprk',2.80,.35,1.,fo=.28)),(0,.5*low(.2,140,.03)),(.0,.6*cut(CL,.70,.15,.8)),(.12,.10*cut('ELECArc',14.4,.6,1.,fo=.55))),[-20,-10,-6,-4,-5,-12]),.92)
w('Fan_Groan',verb(shape(cut(GI,37.0,2.5,.42,fi=.5,fo=1.2,first=False)*env(T(2.5),(0,.5),(.9,1),(2.5,.2)),[-9,-3,-5,-13,-27,-44]),1.8,1200,.35),.85,.02)
w('Hook_Tick',verb(shape(lay(.5,(0,cut('CHAINMvmt',5.0,.35,.42,fo=.25)),(0,.35*ring(.45,[512,1130,1870],.09))),[-24,-10,-4,-5,-11,-24]),1.6,3000,.25),.75)
w('Upstairs',verb(shape(lay(1.2,(0,cut('DOORPrisn_Jail',11.32,1.0,.72,fo=.6)),(0,.8*low(.7,44,.14))),[-5,-3,-9,-20,-34,-50]),3.2,650,.6,.03),.9,.02)
for i in range(3): t=T(.9); w(f'Tube_Start_{i+1}',shape(lay(1.,(0,.6*cut(CL,(.70,1.0,1.65)[i],.1,1.2)),(.05,.30*ring(.5,[2310+i*130,3720,5480],.07)),(.08,.20*hum(len(t),{2:1.,4:.8,6:.6,10:.4,14:.2})*env(t,(0,0),(.05,1),(.5,.35),(.9,0)))),[-22,-9,-7,-5,-6,-16]),.7)
w('Flap_Fall',shape(lay(1.8,(0,tin(1.3,R,1.1,.05,85,7000,100,1.1)),(0,.6*cut(RD,24.40,.7,.9,fo=.4)),(0,.5*low(.4,82,.06)),(.24,.45*tin(.9,R,.9,.04,95,5600,80,.9)),(.43,.22*tin(.7,R,.8,.04,100,4600,70,.8)),(.60,.10*tin(.6,R,.8,.04,100,4000,60,.7))),[-13,-7,-4,-6,-11,-20]),.95)
# ---------------------------------------------------------------- rooms: big, still, no tune
def bed(name,s,want,F,seed,extra=0.,peak=.5):
    n=int(s*SR); L=[]
    for k in (0,1): a=noise(n,35,2600,1.0,seed+k); a=peakf(a,F)*.6+a*.4*a.std(); a*=1+.22*slow(n,.35,seed+7+k); L.append(around(a+extra*0,want))
    if ONLY in name: K.out2('Pla_'+name,L[0],L[1],peak)
bed('Hall_Tone',16,[-4,-4,-11,-21,-33,-48],[(41,8,1.),(67,10,.8),(118,18,.6),(236,40,.4)],41); bed('Side_Tone',12,[-7,-3,-9,-18,-30,-45],[(96,14,1.),(171,22,.8),(340,60,.5)],57); bed('Gallery_Tone',14,[-6,-3,-9,-17,-28,-42],[(52,9,1.),(104,14,.9),(208,26,.7),(520,90,.3)],73)
ringloop('Riser_Loop',around(peakf(noise(10*SR,60,2400,.7,91),[(73,9,1.),(146,14,.9),(222,20,.6),(610,110,.35)])*(1+.45*slow(10*SR,.5,92)),[-6,-3,-9,-19,-32,-48]),.6)
