"""pictures that the game only uses at 2048 are stored at 2048 (each pixel the mean of four)"""
import sys,os,numpy as np,OpenImageIO as o
D=sys.argv[1]+'/Assets/Facility/Textures/'
for f in sorted(os.listdir(D)):
    if f.endswith('.meta') or not os.path.exists(D+f+'.meta') or 'maxTextureSize: 4096' in open(D+f+'.meta',encoding='utf-8').read(): continue
    b=o.ImageInput.open(D+f); s=b.spec(); 
    if s.width<=2048: b.close(); continue
    a=np.asarray(b.read_image('float'),np.float32); n=s.nchannels; b.close(); a=a.reshape(s.height,s.width,n)
    if '_Color' in f: a=np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4)
    a=(a[::2,::2]+a[1::2,::2]+a[::2,1::2]+a[1::2,1::2])/4
    if '_Color' in f: a=np.where(a<=.0031308,a*12.92,1.055*a**(1/2.4)-.055)
    if '_Normal' in f: v=a*2-1; v/=np.maximum(1e-6,np.linalg.norm(v,axis=2,keepdims=True)); a=v*.5+.5
    was=os.path.getsize(D+f); q=(np.clip(a,0,1)*255+.5).astype(np.uint8); t=o.ImageSpec(q.shape[1],q.shape[0],n,'uint8')
    if f.endswith('.jpg'): t.attribute('Compression','jpeg:95'); t.attribute('jpeg:subsampling','4:4:4')
    w=o.ImageOutput.create(D+f); w.open(D+f,t); w.write_image(q); w.close(); print(f,s.width,'->',q.shape[1],round(was/1e6,1),'->',round(os.path.getsize(D+f)/1e6,1),'MB')
