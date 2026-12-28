# Flat rusted metal, 2K, made from noise only (tileable): colour, normal, mask. Colour is light: the material's tint decides whether it is raw rust,
# burnt sheet or dirty iron. Run: python -I district_rust.py <out dir>
import numpy as np,sys,OpenImageIO as oi
S=2048; r=np.random.default_rng(5); fx=np.fft.fftfreq(S)[:,None]*S; fy=np.fft.rfftfreq(S)[None,:]*S; F=np.sqrt(fx*fx+fy*fy)
def band(lo,hi,p,seed):
    g=np.random.default_rng(seed); q=np.fft.irfft2((g.normal(size=(S,S//2+1))+1j*g.normal(size=(S,S//2+1)))*np.where((F>=lo)&(F<=hi),1/np.maximum(F,1)**p,0),s=(S,S)); q-=q.min(); a,b=np.percentile(q,(1,99)); return np.clip((q-a)/(b-a),0,1)
big=band(2,90,1.5,1); mid=band(8,400,1.2,2); fin=band(120,1000,.55,3); pit=band(40,500,.7,4); flake=np.clip((mid*.6+pit*.4-.52)*9,0,1); pits=np.clip((pit*.7+fin*.3-.66)*7,0,1)
A=np.array([.30,.155,.085]); Bc=np.array([.50,.255,.125]); D=np.array([.13,.085,.065]); G=np.array([.27,.235,.21])
c=A+(Bc-A)*np.clip(big*1.3-.2,0,1)[...,None]; c=c+(D-c)*(flake*.62)[...,None]; c=c+(G-c)*(np.clip((band(3,60,1.3,7)-.62)*4,0,1)*.6)[...,None]; c*=(1-.55*pits)[...,None]; c*=(.72+.56*fin)[...,None]
h=.5*mid+.22*fin-.45*pits+.35*flake+.2*big; k=9.; dx=(np.roll(h,-1,1)-np.roll(h,1,1))*k; dy=(np.roll(h,-1,0)-np.roll(h,1,0))*k; n=np.stack([-dx,dy,np.ones_like(h)],-1); n/=np.linalg.norm(n,axis=2,keepdims=True)
hn=(h-h.min())/(h.max()-h.min()); m=np.stack([1-.55*pits,np.clip(.74+.2*fin-.10*flake,0,1),hn],-1); srgb=lambda x:np.where(x<=.0031308,12.92*x,1.055*np.clip(x,0,1)**(1/2.4)-.055)
for nm,a in(('Color',srgb(c)),('Normal',n*.5+.5),('Mask',m)):
    s=oi.ImageSpec(S,S,3,'uint8'); s.attribute('Compression','jpeg:93'); s.attribute('jpeg:subsampling','4:4:4'); f=oi.ImageOutput.create('a.jpg'); f.open(f'{sys.argv[1]}/Dis_RustFlat_{nm}.jpg',s); f.write_image(np.ascontiguousarray(np.clip(a,0,1).astype(np.float32))); f.close()
print('ok',c.mean((0,1)))
