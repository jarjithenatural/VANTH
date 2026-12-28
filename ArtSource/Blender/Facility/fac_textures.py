"""Research facility: brings the CC0 scans into the game's order (colour, normal, mask: R metal, G occlusion, B height, A smoothness). Same size as the source: a 2K scan stays 2K.
   python -I fac_textures.py <root>"""
import sys,os,shutil; import numpy as np, OpenImageIO as oiio
R=sys.argv[1]; CC=R+'/Blender Graphics/cc0_facility/'; O=R+'/Assets/Facility/Textures/'
def rd(p): b=oiio.ImageInput.open(p); a=b.read_image('float'); b.close(); return np.asarray(a,np.float32)
def wr(p,a): a=(np.clip(a,0,1)*255+.5).astype(np.uint8); s=oiio.ImageSpec(a.shape[1],a.shape[0],a.shape[2],'uint8'); s.attribute('png:compressionLevel',4); o=oiio.ImageOutput.create(p); o.open(p,s); o.write_image(a); o.close()
# The baked light sees only the picture itself. So the scan is brought to its real brightness and greyness here and not in the material: name: (mean reflectance, how much of its own colour stays)
GRADE={'Fac_Floor':((.182,.178,.168),.14),'Fac_Tiles':((.56,.57,.555),.35),'Fac_Ceiling':((.56,.555,.53),.2),'Fac_Plaster':((.50,.50,.475),.35),'Fac_P_industrial_pastic_container':(None,.08)}      # None: its own colours, only calmer and lighter
def grade(c,out,name):
    a=rd(c)[...,:3]; a=np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4); want,keep=GRADE[name]; a=a/a[::4,::4].mean((0,1)) if want else a*1.9; g=(a@np.array([.3,.59,.11],np.float32))[...,None]; a=(g+(a-g)*keep)*np.array(want or (.84,.97,1.08),np.float32); a=np.clip(a,0,1); a=np.where(a<=.0031308,a*12.92,1.055*a**(1/2.4)-.055)
    a=(a*255+.5).astype(np.uint8); s=oiio.ImageSpec(a.shape[1],a.shape[0],3,'uint8'); s.attribute('Compression','jpeg:95'); s.attribute('jpeg:subsampling','4:4:4'); o=oiio.ImageOutput.create(out); o.open(out,s); o.write_image(a); o.close(); return f'{name} graded, mean {np.round(a[::4,::4].mean((0,1))/255,3)}'
def one(j):
    src,name,kind=j
    if kind=='ph':
        d=CC+src+'/'; F=[os.path.join(r,f) for r,_,fs in os.walk(d) for f in fs if f.lower().endswith(('.jpg','.png'))]; q=lambda k:[f for f in F if k in os.path.basename(f).lower()]
        c=(q('_diff_')+q('diffuse'))[0]; n=q('nor_gl')[0]; a=rd(q('_arm')[0]); m=np.dstack([a[...,2],a[...,0],np.full(a.shape[:2],.5,np.float32),1-a[...,1]])
    else:
        d=f'{CC}{src}/{src}_4K-JPG_'; c=d+'Color.jpg'; n=d+'NormalGL.jpg'; r=rd(d+'Roughness.jpg')[...,0]; me=rd(d+'Metalness.jpg')[...,0] if os.path.exists(d+'Metalness.jpg') else np.zeros_like(r); h=rd(d+'Displacement.jpg')[...,0]; m=np.dstack([me,np.ones_like(r),h,1-r])
    grade(c,O+name+'_Color.jpg',name) if name in GRADE else shutil.copyfile(c,O+name+'_Color.jpg'); (wr(O+name+'_Normal.png',rd(n)[...,:3]) if n.endswith('.png') else shutil.copyfile(n,O+name+'_Normal.jpg')); wr(O+name+'_Mask.png',m); x=rd(c); return f'{name} {m.shape[1]}px mean colour {np.round(x.reshape(-1,x.shape[2]).mean(0),3)} smooth {m[...,3].mean():.2f} ({m[...,3].std():.2f}) metal {m[...,0].mean():.2f}'
J=[('smooth_concrete_floor','Fac_Floor','ph'),('long_white_tiles','Fac_Tiles','ph'),('white_plaster_02','Fac_Ceiling','ph'),('PaintedPlaster017','Fac_Plaster','ac')]+[(a,'Fac_P_'+a,'ph') for a in 'industrial_microscope industrial_storage_cart worn_metal_rack industrial_pastic_container medical_box binder_notebook bunsen_burner chemistry_set industrial_caged_sconce'.split()]
if __name__=='__main__':
    from concurrent.futures import ThreadPoolExecutor
    if 'grade' in sys.argv: [print(grade(CC+k[0]+'/'+next(os.path.relpath(os.path.join(r,f),CC+k[0]) for r,_,fs in os.walk(CC+k[0]) for f in fs if '_diff' in f.lower() or f.endswith('_Color.jpg')),O+k[1]+'_Color.jpg',k[1])) for k in J if k[1] in GRADE and (len(sys.argv)<4 or sys.argv[3] in k[1])]
    else:
        with ThreadPoolExecutor(3) as e: [print(l) for l in e.map(one,J)]
