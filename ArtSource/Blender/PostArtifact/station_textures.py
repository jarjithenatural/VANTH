"""Memory Station: shared surface maps. Run with Blender's Python:
   blender -b --factory-startup --python station_textures.py -- <project root> [names]
All noise is made in the frequency domain, so every map tiles without a seam.
Packing (same order as the Threshold sets): mask = R metal, G occlusion, B height, A smoothness."""
import bpy, sys, os, zipfile, tempfile, numpy as np
A=sys.argv[sys.argv.index('--')+1:]; ROOT=A[0]; ONLY=set(A[1:]); OUT=ROOT+'/Assets/PostArtifact/Station/Textures'; DL=ROOT+'/Handoff/downloads_cc0'
def want(n): return not ONLY or n in ONLY
def save(name,a,ext='png'):
    a=np.clip(a,0,1).astype(np.float32); h,w=a.shape[:2]
    if a.ndim==2: a=np.dstack([a]*3)
    if a.shape[2]==3: a=np.dstack([a,np.ones((h,w,1),np.float32)]); alpha=False
    else: alpha=True
    im=bpy.data.images.new(name,w,h,alpha=alpha,float_buffer=False); im.colorspace_settings.name='Non-Color'; im.alpha_mode='CHANNEL_PACKED' if alpha else 'NONE'
    im.pixels.foreach_set(a[::-1].ravel()); im.filepath_raw=f'{OUT}/{name}.{ext}'; im.file_format='PNG' if ext=='png' else 'JPEG'
    if ext=='jpg': bpy.context.scene.render.image_settings.quality=94
    im.save(); print('saved',name,w,h); bpy.data.images.remove(im)
def load(p):
    im=bpy.data.images.load(p); im.colorspace_settings.name='Non-Color'; w,h=im.size; a=np.empty(w*h*4,np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(h,w,4)[::-1,:,:3].copy()
def half(a): return (a[::2,::2]+a[1::2,::2]+a[::2,1::2]+a[1::2,1::2])/4
def spec(n,lo,H,seed,sx=1.,sy=1.,hi=None):
    """tileable noise: power falls by frequency; sx, sy > 1 stretch it along that axis"""
    r=np.random.default_rng(seed); f=np.fft.rfft2(r.standard_normal((n,n)).astype(np.float32)); fy=np.fft.fftfreq(n)[:,None]*n*sy; fx=np.fft.rfftfreq(n)[None,:]*n*sx; k=np.sqrt(fx*fx+fy*fy)
    a=np.where(k>0,np.maximum(k,lo)**-(1+H),0)*(1/(1+(lo/np.maximum(k,1e-3))**4))
    if hi: a=a*np.exp(-(k/hi)**2)
    x=np.fft.irfft2(f*a,s=(n,n)); return (x-x.mean())/x.std()
def rank(x):
    """even histogram: a threshold then equals the share of the surface it covers"""
    n=x.size; o=np.empty(n,np.float32); o[np.argsort(x,axis=None,kind='stable')]=np.linspace(0,1,n,dtype=np.float32); return o.reshape(x.shape)
def normal(h,px):
    """OpenGL normal from a height in pixels of rise"""
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))/2*px; dy=(np.roll(h,1,0)-np.roll(h,-1,0))/2*px; z=1/np.sqrt(dx*dx+dy*dy+1); return np.dstack([-dx*z*.5+.5,-dy*z*.5+.5,z*.5+.5])
def blur(x,s):
    n=x.shape[0]; k=np.fft.fftfreq(n)[:,None]**2+np.fft.rfftfreq(n)[None,:]**2; return np.fft.irfft2(np.fft.rfft2(x)*np.exp(-2*(np.pi*s)**2*k),s=x.shape)
def lines(n,count,seed,lmin,lmax,wmax=1.4):
    """fine scratches: short, nearly straight, fading at both ends"""
    r=np.random.default_rng(seed); a=np.zeros((n,n),np.float32)
    for _ in range(count):
        L=int(r.uniform(lmin,lmax)); x,y=r.uniform(0,n,2); t=r.normal(0,.5) if r.random()<.6 else r.uniform(0,np.pi); c=r.normal(0,.0006); s=np.arange(L); th=t+c*s; px=x+np.cumsum(np.cos(th)); py=y+np.cumsum(np.sin(th)); v=np.sin(np.pi*(s+.5)/L)**.5*r.uniform(.25,1)
        for o in range(-1,2): np.maximum.at(a,(np.mod(py.astype(int)+(o if abs(np.cos(t))>.7 else 0),n),np.mod(px.astype(int)+(o if abs(np.cos(t))<=.7 else 0),n)),v*(1 if o==0 else r.uniform(0,.5)))
    return a
N=2048
if want('wear'):      # 2 m tile. R chips, G speckle, B broad variation, A scratches
    f=spec(N,9,.55,11)+.35*spec(N,3,.8,12); save('Sta_Wear',np.dstack([rank(f),rank(spec(N,34,.45,13)),rank(spec(N,1.6,.9,14)),blur(lines(N,900,15,60,700),.6)]))
    save('Sta_WearN',normal(blur(rank(f),1.),150))
if want('streak'):    # 2 x 4 m tile. R long runs, G thin drips, B dust blotches, A smudges
    a=rank(spec(N,7,.45,21,1.,26.)); b=rank(spec(N,26,.5,22,1.,40.)); fade=rank(spec(N,2,.8,23)); c=rank(spec(N,4,.6,24,1,.7)+.4*spec(N,30,.4,25)); d=rank(spec(N,5,1.0,26,1.7,.8,60)); save('Sta_Streak',np.dstack([np.clip((a-.45)*1.9,0,1)*np.clip(fade*1.6-.3,0,1),np.clip((b-.72)*3.6,0,1)*np.clip((1-fade)*1.8-.4,0,1),c,d]))
if want('peel'):      # 0.25 m tile. sprayed paint and fine pits
    n=1024; h=spec(n,38,1.2,31,1,1,130)*.16+spec(n,180,.6,32)*.05; pit=rank(spec(n,60,.4,33)); h-=np.clip((pit-.985)*66,0,1)*.9; save('Sta_PeelN',normal(blur(h,.8),1.1))
if want('galv'):      # 1 m tile. zinc spangle
    n=N; g=34; r=np.random.default_rng(41); jx,jy=r.uniform(0,1,(2,g,g)); tone=r.uniform(0,1,(g,g)); yy,xx=np.mgrid[0:n,0:n].astype(np.float32)*g/n; wx=spec(n,20,.6,42)*.10; wy=spec(n,20,.6,43)*.10; xx=xx+wx; yy=yy+wy; ix,iy=np.floor(xx).astype(int),np.floor(yy).astype(int); best=np.full((n,n),9.,np.float32); sec=best.copy(); val=np.zeros((n,n),np.float32)
    for oy in (-1,0,1):
        for ox in (-1,0,1):
            cx,cy=(ix+ox)%g,(iy+oy)%g; d=np.hypot(ix+ox+jx[cy,cx]-xx,iy+oy+jy[cy,cx]-yy); m=d<best; sec=np.where(m,best,np.minimum(sec,d)); val=np.where(m,tone[cy,cx],val); best=np.where(m,d,best)
    edge=np.clip(1-(sec-best)*9,0,1); fine=rank(spec(n,60,.4,44)); cloud=rank(spec(n,2,.8,45)); ox=np.clip((rank(spec(n,10,.5,46))-.90)*9,0,1)
    t=.50+.13*(val-.5)+.05*(fine-.5)+.09*(cloud-.5)-.04*edge; col=np.dstack([t*.985,t,t*1.01]); col=col*(1-ox[...,None]*.6)+np.array([.62,.62,.60])*ox[...,None]*.6
    save('Sta_Galv_Color',col); save('Sta_Galv_Normal',normal(blur(val*.5+edge*-.25+fine*.12,1.2),.9)); save('Sta_Galv_Mask',np.dstack([1-ox*.7,1-edge*.12,val,np.clip(.62+.12*(val-.5)-.16*cloud-.32*ox+.05*(fine-.5),0,1)]))
if want('floor'):     # worn screed scan (Poly Haven concrete_floor_worn_001, CC0), 3 m
    p=DL+'/polyhaven/concrete_floor_worn_001/textures/concrete_floor_worn_001_'; c=load(p+'diff_4k.jpg'); r=load(p+'rough_4k.jpg')[...,0]; n=load(p+'nor_gl_4k.jpg'); L=c.mean(2); hi=np.clip((L-blur(L,24))*2.2+.5,0,1); save('Sta_Floor_Color',c,'jpg'); save('Sta_Floor_Normal',n,'jpg'); save('Sta_Floor_Mask',half(np.dstack([np.zeros_like(L),np.clip(.75+hi*.5,0,1),hi,1-r])))
if want('rust'):      # Rust001 (ambientCG, CC0)
    with tempfile.TemporaryDirectory() as td:
        z=zipfile.ZipFile(DL+'/ambientcg/Rust001_4K-JPG.zip'); names={k:n for n in z.namelist() for k in ('Color','NormalGL','Roughness') if n.endswith(k+'.jpg')}
        for n in names.values(): z.extract(n,td)
        c=half(load(td+'/'+names['Color'])); r=half(load(td+'/'+names['Roughness']))[...,0]; n=half(load(td+'/'+names['NormalGL'])); L=c.mean(2); save('Sta_Rust_Color',c,'jpg'); save('Sta_Rust_Normal',n,'jpg'); print('rust rough',r.mean())
if want('wall'):      # Concrete044D (ambientCG, CC0), 3.2 m
    with tempfile.TemporaryDirectory() as td:
        z=zipfile.ZipFile(DL+'/ambientcg/Concrete044D_4K-JPG.zip'); g=lambda k:(z.extract(f'Concrete044D_4K-JPG_{k}.jpg',td),load(f'{td}/Concrete044D_4K-JPG_{k}.jpg'))[1]
        save('Sta_Wall_Color',g('Color'),'jpg'); save('Sta_Wall_Normal',g('NormalGL'),'jpg'); d=g('Displacement')[...,0]; save('Sta_Wall_Mask',half(np.dstack([np.zeros_like(d),g('AmbientOcclusion')[...,0],(d-d.min())/(d.max()-d.min()),1-g('Roughness')[...,0]])))
if want('crack'):     # hairline cracks: branching walks. R crack, G stain around it. 4 cells, 2 x 2, 1.6 m each
    n=N; r=np.random.default_rng(77); m=np.zeros((n,n),np.float32); c=n//2
    def walk(x,y,t,w,L,ox,oy):
        jog=0.
        for s in range(int(L)):
            jog=.94*jog+r.normal(0,.055); t+=jog*.09+r.normal(0,.05); x+=np.cos(t); y+=np.sin(t); ww=w*(1-s/L)**.6*(1+.35*np.sin(s*.21+t*3)); R=int(ww+2)
            if not(6<x-ox<c-6 and 6<y-oy<c-6): return
            yy,xx=np.mgrid[int(y)-R:int(y)+R+1,int(x)-R:int(x)+R+1]; v=np.clip(ww+.5-np.hypot(xx-x,yy-y),0,1); q=m[int(y)-R:int(y)+R+1,int(x)-R:int(x)+R+1]; np.maximum(q,v,out=q)
            if r.random()<.0042 and w>.8: walk(x,y,t+r.choice((-1,1))*r.uniform(.5,1.1),w*.62,(L-s)*r.uniform(.3,.7),ox,oy)
    for k,(a,b) in enumerate(((0,0),(1,0),(0,1),(1,1))): walk(a*c+c*(.5+.1*r.normal()),b*c+30,np.pi/2+(.5 if k==3 else 0),2.6-.3*k,c*1.1,a*c,b*c)
    st=np.clip(blur(m,9)*7,0,1)*(.45+.55*rank(spec(n,30,.5,78))); h=blur(m,.8); save('Sta_Crack_Mask',np.dstack([np.clip(h*1.25,0,1),st,np.zeros_like(m)])); save('Sta_Crack_Normal',normal(-blur(m,1.2),2.2))
if want('decals'):    # colour + alpha for projected stains: four cracks, three leaks (ambientCG Leaking001/003/005, CC0), stencils cut from the lettering sheet
    c=load(OUT+'/Sta_Crack_Mask.png'); a=np.clip(c[...,0]*.92+c[...,1]*.34,0,1); k=np.clip(c[...,0]/np.maximum(a,1e-3),0,1)[...,None]; save('Sta_Crack_Color',np.dstack([np.array([.10,.085,.068])*(1-k)+np.array([.035,.031,.028])*k,a]))
    w=load(OUT+'/Sta_Wear.png')
    with tempfile.TemporaryDirectory() as td:
        for i,n in enumerate(('001','003','005')):
            z=zipfile.ZipFile(f'{DL}/ambientcg/Leaking{n}_4K-JPG.zip'); [z.extract(f'Leaking{n}_4K-JPG_{q}.jpg',td) for q in ('Color','Opacity')]
            col=half(load(f'{td}/Leaking{n}_4K-JPG_Color.jpg')); o=half(load(f'{td}/Leaking{n}_4K-JPG_Opacity.jpg'))[...,0]; h,ww=o.shape; e=np.minimum(np.arange(ww),np.arange(ww)[::-1])/(ww*.12); o=o*np.clip(e,0,1)[None]; g=col.mean(2,keepdims=True); col=np.clip(g*.75+col*.25,0,1)*np.array([1.,.93,.82]); save('Sta_Leak_'+'ABC'[i],np.dstack([col,np.clip(o*.9,0,1)])); print('leak',n,o.shape,'mean cover',o.mean().round(3))
    s=load(OUT+'/Sta_Labels.png'); l=s.mean(2); m=np.clip((.75-l)*3,0,1); m[1160:1460,1204:1604]=np.clip((.30-l[1160:1460,1204:1604])*8,0,1); wear=np.clip((w[...,0]*.7+w[...,1]*.3-.20)*9,0,1); save('Sta_Stencil',np.dstack([np.full((N,N,3),.80)*(.8+.2*w[...,2:3]),m*wear*.92]))
if want('flat'): save('Sta_Flat_Mask',np.dstack([np.zeros((8,8)),np.ones((8,8)),np.full((8,8),.5),np.ones((8,8))]))
if want('water'):     # the sump. 2 m tile. RG slope of small waves (0.5 = flat, 4 x the usual slope at the ends), B their height, A the light net they throw on the floor
    n=1024; h=spec(n,3,1.7,91,1,1,14); k=2j*np.pi*np.fft.fftfreq(n)[:,None]*n; q=2j*np.pi*np.fft.rfftfreq(n)[None,:]*n; H=np.fft.rfft2(h); gx=np.fft.irfft2(H*q,s=(n,n)); gy=np.fft.irfft2(H*k,s=(n,n)); r=np.sqrt((gx*gx+gy*gy).mean()/2); gx/=r; gy/=r
    c=np.zeros(n*n); g=np.arange(n)
    for e in np.linspace(0,1,9)[:-1]:      # light bent by the waves and counted where it lands
        for f in np.linspace(0,1,9)[:-1]: x=np.mod(g[None,:]+e-gx*11,n).astype(int); y=np.mod(g[:,None]+f-gy*11,n).astype(int); c+=np.bincount((y*n+x).ravel(),minlength=n*n)
    c=blur(c.reshape(n,n)/64,1.6); save('Sta_Water',np.dstack([gx/8+.5,-gy/8+.5,rank(h),np.clip(c/4,0,1)])); print('light net',c.mean().round(3),np.percentile(c,(5,50,95,99.5)).round(2))
    # 1.6 m tile. R oil thickness in swirls, G dust and scum in rafts, B small bubbles
    y,x=np.mgrid[0:n,0:n]; wx,wy=spec(n,2,1.1,92)*46,spec(n,2,1.1,93)*46; at=lambda a:a[np.mod(y+wy,n).astype(int),np.mod(x+wx,n).astype(int)]; oil=rank(blur(at(spec(n,2.5,.9,94)),2.)); raft=rank(blur(at(spec(n,3,.7,95)),1.5)); fine=rank(spec(n,120,.1,96)); mid=rank(spec(n,22,.4,98)); dust=np.clip(raft*.62+mid*.16+fine*.22,0,1); r=np.random.default_rng(97); b=np.zeros((n,n),np.float32)
    for _ in range(26):
        cx,cy=r.uniform(0,n,2)
        for _ in range(r.integers(4,26)):
            R=r.uniform(1.6,4.6); X,Y=cx+r.normal(0,13),cy+r.normal(0,13); i=np.arange(-6,7); d=np.hypot(i[None,:]-X%1,i[:,None]-Y%1); v=np.clip(1.1-abs(d-R)/.9,0,1)+np.clip(1-d/R,0,1)*.18; yy,xx=np.mod(int(Y)+i,n),np.mod(int(X)+i,n); b[np.ix_(yy,xx)]=np.maximum(b[np.ix_(yy,xx)],v)
    save('Sta_Water_Film',np.dstack([oil,dust,b]))
