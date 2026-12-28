"""Office of Public Health: its own surfaces, all made here from noise and geometry (no scans, no licences).
   blender -b --factory-startup --python health_textures.py -- <project root> [names]
Colour maps are written in display values. Mask: R metal, G occlusion, B height, A smoothness, as in the station.
Real resolution: terrazzo 2 m, glazed tile 1.2 m and linoleum 2 m on 4096 pixels each, so 0.3 to 0.5 mm a pixel."""
import sys,os
HERE=os.path.dirname(os.path.abspath(__file__)); src=open(HERE+'/../PostArtifact/station_textures.py',encoding='utf-8').read().split('\nN=2048')[0]; exec(src)
OUT=ROOT+'/Assets/HealthOffice/Textures'; os.makedirs(OUT,exist_ok=True)
C=lambda *a:np.array(a,np.float32)
def voro(n,g,seed,jit=1.,ax=1.,ay=1.):
    """nearest and second nearest distance in cells, and the id of the nearest cell; tiles without a seam"""
    r=np.random.default_rng(seed); gx,gy=int(g*ax),int(g*ay); jx=.5+(r.random((gy,gx),np.float32)-.5)*jit; jy=.5+(r.random((gy,gx),np.float32)-.5)*jit
    x=(np.arange(n,dtype=np.float32)+.5)/n*gx; y=(np.arange(n,dtype=np.float32)+.5)/n*gy; ix=np.floor(x).astype(np.int32)[None,:]; iy=np.floor(y).astype(np.int32)[:,None]; x=x[None,:]; y=y[:,None]
    b=np.full((n,n),9.,np.float32); s=b.copy(); who=np.zeros((n,n),np.int32)
    for oy in (-1,0,1):
        for ox in (-1,0,1):
            cx,cy=(ix+ox)%gx,(iy+oy)%gy; cx,cy=np.broadcast_arrays(cx,cy); d=np.hypot(ix+ox+jx[cy,cx]-x,iy+oy+jy[cy,cx]-y); m=d<b; s=np.where(m,b,np.minimum(s,d)); b=np.where(m,d,b); who=np.where(m,cy*gx+cx,who)
    return b,s,who
def put(name,col,nor,mask,jpg=True):
    save(name+'_Color',col,'jpg' if jpg else 'png'); save(name+'_Normal',nor,'png'); save(name+'_Mask',mask)
def mix(a,b,k): return a+(b-a)*k[...,None]
def ramp(v,a,b): return np.clip((v-a)/(b-a),0,1)
def sm(v,a,b): t=ramp(v,a,b); return t*t*(3-2*t)

if want('terrazzo'):      # 2 m, brass strips every metre
    n=4096; r=np.random.default_rng(3); cem=spec(n,6,.7,301)*.5+spec(n,90,.4,302)*.5; col=C(.555,.54,.495)*(1+.045*cem[...,None]); height=.5+.02*spec(n,120,.4,303); sm0=.60+.03*cem
    pal=np.array([[.74,.72,.66],[.69,.665,.60],[.27,.30,.275],[.38,.41,.37],[.50,.44,.35],[.61,.59,.54],[.19,.19,.18],[.49,.36,.29]],np.float32); odds=[.25,.22,.10,.12,.08,.18,.035,.015]
    for g,share,gap,seed in ((330,.55,.10,31),(150,.62,.13,32),(74,.42,.12,33)):
        b,s,w=voro(n,g,seed,.95); k=g*g; on=r.random(k)<share; ed=(s-b)-gap*(.7+.9*r.random(k).astype(np.float32))[w]; soft=g/n*1.3; m=np.clip(ed/soft+.5,0,1)*on[w]; c=pal[r.choice(len(pal),k,p=np.array(odds)/sum(odds))]*(1+.10*(r.random((k,1),np.float32)-.5)); vein=1+.05*spec(n,30,.6,seed+300)
        col=mix(col,c[w]*vein[...,None],m); sm0=sm0*(1-m)+(.80+.06*(r.random(k).astype(np.float32)-.5))[w]*m; height=height*(1-m)+(.5+.05*(r.random(k).astype(np.float32)-.5))[w]*m
    x=(np.arange(n)+.5)/n*2; d=np.abs((x+.5)%1-.5)*1000; ln=np.clip(2.6-d+.5,0,1).astype(np.float32); L=np.maximum(ln[None,:],ln[:,None]); gr=np.clip(3.3-d+.5,0,1); G=np.maximum(gr[None,:],gr[:,None]); col=mix(col,C(.16,.14,.11),np.clip(G-L,0,1)); col=mix(col,C(.50,.375,.185)*(1+.10*spec(n,50,.5,310)[...,None]),L)
    pit=rank(spec(n,150,.5,311)); pits=np.clip((pit-.985)*70,0,1)*(1-L); col*=(1-.45*pits)[...,None]; sm0=sm0*(1-.5*pits); height=height-.35*pits+.10*L
    put('Hea_Terrazzo',col,normal(blur(height,.7),1.1),np.dstack([L*.8,1-.3*pits,height,np.clip(sm0,0,1)])); print('terrazzo')
if want('tile'):      # 1.2 m, 8 x 8 glazed tiles of 15 cm, joints of 3 mm. White: the material gives the colour
    n=4096; q=n//8; r=np.random.default_rng(5); y,x=np.mgrid[0:n,0:n].astype(np.float32); ix,iy=(x//q).astype(int),(y//q).astype(int); mm=150/q; jx,jy=r.uniform(-.35,.35,(2,8,8)); u=(x%q+.5)*mm-75+jx[iy,ix]; v=(y%q+.5)*mm-75+jy[iy,ix]
    e=np.minimum(73.5-np.abs(u),73.5-np.abs(v)); cor=np.hypot(np.maximum(np.abs(u)-70.5,0),np.maximum(np.abs(v)-70.5,0)); e=np.where((np.abs(u)>70.5)&(np.abs(v)>70.5),3-cor,e)
    rag=spec(n,40,.6,51)*.12; tile=np.clip((e+rag)/.22+.5,0,1); pil=1-np.exp(-np.maximum(e,0)/1.5); wave=spec(n,16,1.1,52)
    tone=r.normal(1,.020,(8,8)).astype(np.float32); hue=r.normal(0,.0045,(8,8)).astype(np.float32); base=np.dstack([.80*tone[iy,ix]*(1+hue[iy,ix]),.80*tone[iy,ix],.77*tone[iy,ix]*(1-hue[iy,ix])]).astype(np.float32); base*=(1+.012*wave)[...,None]
    b,s,w=voro(n,150,53,1.); craze=np.clip(1-(s-b)*26,0,1); old=np.clip(r.random((8,8))*1.8-.8,0,1).astype(np.float32); cr=craze*old[iy,ix]*sm(spec(n,3,.9,54),-.3,1.); base=mix(base,C(.42,.36,.27),cr*.42)
    nk=rank(spec(n,22,.75,55)); chip=np.clip((nk-.955+.05*np.exp(-np.maximum(e,0)/2.5)-.02)*60,0,1)*(np.exp(-np.maximum(e,0)/6)>.25)*tile; base=mix(base,C(.60,.50,.39)*(1+.1*wave[...,None]),chip)
    gt=C(.42,.40,.35)*(1+.12*spec(n,60,.5,56)[...,None])*(1-.35*rank(spec(n,3,.9,57))[...,None]); col=mix(gt,base,tile); edge=np.exp(-np.maximum(e,0)/1.1)*tile; col*=(1-.18*edge)[...,None]
    tx,ty=r.normal(0,.0045,(2,8,8)); h=pil*tile*3.0+(u*tx[iy,ix]+v*ty[iy,ix])/mm*.9+wave*.10-chip*1.6-(1-tile)*1.2+(1-tile)*spec(n,120,.4,58)*.25
    put('Hea_Tile',col,normal(blur(h,.8),1.),np.dstack([np.zeros((n,n),np.float32),1-.45*(1-tile)-.15*edge,ramp(h,-2,4),np.clip(.90*tile+.18*(1-tile)-.5*chip-.10*cr,0,1)])); print('tile')
if want('lino'):      # 2 m sheet, one welded seam
    n=4096; w1,w2=spec(n,4,1.1,61),spec(n,9,.9,62); a=spec(n,5,.75,63,9.,1.1); fl=spec(n,26,.55,64,7.,1.2); y,x=np.mgrid[0:n,0:n]; sx=(x+(w1*26).astype(int))%n; sy=(y+(w2*30).astype(int))%n; m=rank(a[sy,sx]+.75*fl[sy,sx]); del sx,sy
    A,B,D=C(.255,.262,.205),C(.335,.330,.255),C(.165,.180,.150); col=mix(np.broadcast_to(A,(n,n,3)).copy(),B,sm(m,.62,.90)); col=mix(col,D,sm(m,.34,.08)); b,s,w=voro(n,520,65,1.); r=np.random.default_rng(6); f=(r.random(520*520)<.05)[w]*np.clip((.33-b)*9,0,1); col=mix(col,C(.47,.45,.36),f*.6); grit=spec(n,300,.3,66); col*=(1+.025*grit)[...,None]
    d=np.abs((np.arange(n)+.5)/n*2-1)*1000; seam=np.clip(1.6-d+.5,0,1)[:,None]*np.ones((1,n)); col=mix(col,C(.10,.10,.085),seam*.85); h=.10*grit+.16*spec(n,12,.9,67)-1.4*seam; tr=rank(spec(n,2.2,.9,68))
    put('Hea_Lino',col,normal(blur(h,.8),1.),np.dstack([np.zeros((n,n)),1-.4*seam,ramp(h,-2,2),np.clip(.58-.12*(tr-.5)+.02*grit-.3*seam,0,1)])); print('lino')
if want('ceil'):      # 1.2 m: 2 x 2 mineral tiles of 60 cm in a steel grid
    n=2048; r=np.random.default_rng(7); y,x=np.mgrid[0:n,0:n].astype(np.float32); mm=1200/n; u=np.abs((x+.5)*mm%600-300); v=np.abs((y+.5)*mm%600-300); e=288-np.maximum(u,v); bar=np.clip(-e/mm+.5,0,1); lip=np.exp(-np.maximum(e,0)/1.6)*(1-bar)
    p=np.zeros((n,n),np.float32)
    for g,sh,ra,seed in ((210,.40,.17,71),(120,.22,.19,72),(330,.40,.18,73)):
        b,s,w=voro(n,g,seed,1.); q=r.random(g*g).astype(np.float32); p=np.maximum(p,np.clip((ra*(.6+.6*q[w])-b)*n/g/1.6+.5,0,1)*(r.random(g*g)<sh)[w])
    cr=rank(spec(n,24,.55,74,1.,5.)); worm=np.clip((cr-.985)*60,0,1); p=np.maximum(p,worm)*np.clip(e/6,0,1)*(1-bar); fine=spec(n,130,.4,75); old=rank(spec(n,2.,.9,76)); col=C(.70,.685,.64)*(1+.022*fine-.07*(old-.5))[...,None]; col=mix(col,C(.12,.115,.10),p*.62); col=mix(col,C(.62,.62,.60)*(1+.015*fine[...,None]),bar); col*=(1-.45*lip)[...,None]
    h=.16*fine-2.2*p+bar*3.; put('Hea_Ceil',col,normal(blur(h,.6),.9),np.dstack([np.zeros((n,n)),1-.55*p-.45*lip,ramp(h,-3,3),np.clip(.16+.34*bar,0,1)])); print('ceil')
if want('wood'):      # 1.2 m veneer, grain along u
    n=2048; w=spec(n,1.6,1.3,81,9.,1.)*1.5+spec(n,5,1.,82,16.,1.)*.22; y=np.arange(n)[:,None]/n; ring=w*1.5+y*11; rr=ring-np.floor(ring); dark=np.exp(-((rr-.82)/.13)**2)*.8+.35*rr; fib=spec(n,120,.35,83,40.,1.); pore=np.clip((rank(spec(n,70,.5,84,34.,1.))-.90)*9,0,1)*(.4+.6*dark); fig=rank(spec(n,5,.8,85,.7,3.))
    col=mix(np.broadcast_to(C(.375,.225,.125),(n,n,3)).copy(),C(.185,.098,.050),np.clip(dark,0,1)); col*=(1+.05*fib+.10*(fig-.5))[...,None]; col=mix(col,C(.075,.040,.022),pore*.75); h=.05*fib-.55*pore
    put('Hea_Wood',col,normal(blur(h,.7),.8),np.dstack([np.zeros((n,n)),1-.2*pore,ramp(h,-1,1),np.clip(.62+.10*(fig-.5)-.22*pore,0,1)])); print('wood')
if want('mosaic'):      # 1.2 m, glass tesserae of 25 mm
    n=2048; g=48; r=np.random.default_rng(9); y,x=np.mgrid[0:n,0:n].astype(np.float32); q=n/g; ix,iy=(x//q).astype(int),(y//q).astype(int); mm=25/q; u=np.abs((x%q+.5)*mm-12.5+r.normal(0,.22,(g,g))[iy,ix]); v=np.abs((y%q+.5)*mm-12.5+r.normal(0,.22,(g,g))[iy,ix]); e=11.5-np.maximum(u,v)+spec(n,60,.5,91)*.10; t=np.clip(e/mm+.5,0,1); k=r.choice(5,(g,g),p=[.34,.27,.18,.14,.07]); pal=np.array([[.095,.170,.145],[.125,.205,.175],[.070,.120,.110],[.165,.235,.200],[.36,.36,.28]],np.float32); gone=r.random((g,g))<.012; tt=t*(1-gone[iy,ix])
    c=pal[k]*(1+r.normal(0,.10,(g,g,1))).astype(np.float32); col=mix(C(.30,.285,.25)*(1+.12*spec(n,60,.5,92)[...,None]),c[iy,ix]*(1+.10*spec(n,14,.8,93)[...,None]),tt); tx,ty=r.normal(0,.020,(2,g,g)); h=(1-np.exp(-np.maximum(e,0)/1.2))*1.6*tt+((x%q)*tx[iy,ix]+(y%q)*ty[iy,ix])*tt+.12*spec(n,30,.8,94)
    put('Hea_Mosaic',col,normal(blur(h,.6),1.),np.dstack([np.zeros((n,n)),1-.4*(1-tt),ramp(h,-1,3),np.clip(.88*tt+.18*(1-tt),0,1)])); print('mosaic')
