"""The suitcases and the wheelchair of the district (Poly Haven, CC0) keep their pictures; only their masks are put into the order this chapter's shader reads.
   python -I health_masks.py <project root>"""
import sys,numpy as np,OpenImageIO as oi
R=sys.argv[1]; D=R+'/Assets/District/Textures/Dis_P_'; O=R+'/Assets/HealthOffice/Textures/Hea_P_'
for n in ('vintage_suitcase_01','vintage_suitcase_02','wheelchair_01'):
    b=oi.ImageBuf(D+n+'_Mask.jpg'); a=b.get_pixels(oi.FLOAT)[:,:,:3]; h,w=a.shape[:2]; o=np.stack([a[:,:,2],a[:,:,0],np.full((h,w),.5,np.float32),1-a[:,:,1]],2)
    s=oi.ImageSpec(w,h,4,oi.UINT8); q=oi.ImageBuf(s); q.set_pixels(s.roi,o.astype(np.float32)); q.write(O+n+'_Mask.png'); print(n,w,h,[round(float(o[:,:,i].mean()),2) for i in range(4)])
