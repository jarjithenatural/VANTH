"""Surface sets for the district from Poly Haven scans (CC0). Colour: large-scale brightness evened out, less colour. Normal: the scan's own.
Mask: R occlusion, G roughness, B height. Real 4K where the scan is seen close, nothing is enlarged.
python -I district_textures.py <folder with the scans> <out folder> <part> <parts>"""
import sys,os,shutil,glob,numpy as np,OpenImageIO as o
SRC,OUT,PART,PARTS=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4])
# name: scan, size of colour and normal, how much of the uneven brightness is taken out, saturation kept
SETS=dict(Asphalt=('asphalt_04',4096,.5,.6),RoadBroken=('road_damaged',4096,.6,.45),Pavers=('square_concrete_pavers',4096,.6,.55),PaversGrey=('concrete_pavers',2048,.6,.5),Debris=('concrete_debris',4096,.6,.7),
 Mud=('brown_mud_leaves_01',2048,.6,.55),Grass=('sparse_grass',4096,.5,.6),Litter=('forest_leaves_04',2048,.5,.6),Brick=('brick_wall_09',4096,.75,.8),BrickDark=('dark_brick_wall',4096,.6,.6),
 Plaster=('painted_plaster_wall',4096,.5,.8),PlasterOld=('damaged_plaster',4096,.35,.75),Slate=('grey_roof_tiles_02',4096,.6,.6),Rust=('rusty_painted_metal',2048,.5,.7),Shutter=('painted_metal_shutter',2048,.3,.7),
 PaintedWood=('wood_peeling_paint_weathered',2048,.4,.6),Planks=('weathered_planks',2048,.5,.7),Bark=('bark_brown_02',2048,.6,.6),Tiles=('worn_tile_floor',2048,.6,.8))
def read(p,n):
    b=o.ImageBuf(p); s=b.spec().width
    if s!=n: b=o.ImageBufAlgo.resize(b,'box',0,roi=o.ROI(0,n,0,n,0,1,0,b.nchannels)) if s==2*n else o.ImageBufAlgo.resize(b,'lanczos3',0,roi=o.ROI(0,n,0,n,0,1,0,b.nchannels))
    return b.get_pixels(o.FLOAT)
def write(p,a,q=94):
    s=o.ImageSpec(a.shape[1],a.shape[0],a.shape[2],'uint8'); s.attribute('Compression','jpeg:%d'%q); s.attribute('jpeg:subsampling','4:4:4'); f=o.ImageOutput.create(p); f.open(p,s); f.write_image(np.clip(a,0,1).astype(np.float32)); f.close()
def low(a,k=8):                     # the slow part of the picture, tiling
    n=a.shape[0]; b=a.reshape(k,n//k,k,n//k).mean((1,3)); i=(np.arange(n)+.5)/n*k-.5; i0=np.floor(i).astype(int); f=(i-i0).astype(np.float32); f=f*f*(3-2*f); A=b[i0%k]*(1-f[:,None])+b[(i0+1)%k]*f[:,None]; return (A[:,i0%k]*(1-f)+A[:,(i0+1)%k]*f).astype(np.float32)
for i,(n,(d,size,even,sat)) in enumerate(SETS.items()):
    if i%PARTS!=PART: continue
    F=lambda k:glob.glob(os.path.join(SRC,d,f'*{k}*.jpg'))[0]
    c=read(F('_diff'),size)[:,:,:3]; y=c@np.array([.2126,.7152,.0722],np.float32); l=low(y); g=(y.mean()/np.maximum(l,.02))**even; c=c*g[:,:,None]; y=(y*g)[:,:,None]; c=y+(c-y)*sat; write(f'{OUT}/Dis_{n}_Color.jpg',c)
    nor=F('_nor_gl'); shutil.copyfile(nor,f'{OUT}/Dis_{n}_Normal.jpg') if size==4096 else write(f'{OUT}/Dis_{n}_Normal.jpg',read(nor,size)[:,:,:3],95)
    a=read(F('_arm'),2048); h=read(F('_disp'),2048)[:,:,:1]; lo,hi=np.percentile(h[::4,::4],(1,99)); h=(h-lo)/max(hi-lo,1e-3); write(f'{OUT}/Dis_{n}_Mask.jpg',np.concatenate([a[:,:,:2],h],2),92); print(n,size,'mean',np.round(c[::8,::8].mean((0,1)),3),'rough',round(float(a[:,:,1].mean()),2),flush=True)
