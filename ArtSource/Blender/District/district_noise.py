"""One tiling noise picture for the district's shaders. R slow clouds, G patches with firm edges, B streaks that run down, A fine grain. python -I district_noise.py out.png"""
import sys,numpy as np,OpenImageIO as o
n=1024; r=np.random.default_rng(4); f=np.fft.fftfreq(n)*n; X,Y=np.meshgrid(f,f); K=np.hypot(X,Y); K[0,0]=1
def field(pw,lo=0,hi=1e9,sx=1,sy=1):
    k=np.hypot(X*sx,Y*sy); k[0,0]=1; a=np.fft.fft2(r.standard_normal((n,n)))*k**-pw*((K>=lo)&(K<=hi)); a[0,0]=0; q=np.real(np.fft.ifft2(a)); i=q.ravel().argsort().argsort().reshape(n,n)/(n*n); return i.astype(np.float32)      # evened: every value is equally frequent
A=np.stack([field(1.9,1),field(1.35,3)*.8+field(1.8,6)*.2,field(1.25,2,400,1,9),field(.35,20)],2); s=o.ImageSpec(n,n,4,'uint8'); g=o.ImageOutput.create(sys.argv[1]); g.open(sys.argv[1],s); g.write_image(A.astype(np.float32)); g.close()
