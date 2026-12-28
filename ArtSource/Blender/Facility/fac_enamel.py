"""the burner and the tripod came in toy blue: only that enamel is made a dark grey-blue, everything else in the pictures stays"""
import sys,numpy as np,OpenImageIO as o
D=sys.argv[1]+'/Assets/Facility/Textures/'
for n in ('Fac_P_bunsen_burner_Color.jpg','Fac_P_chemistry_set_Color.jpg'):
    b=o.ImageInput.open(D+n); s=b.spec(); a=np.asarray(b.read_image('float'),np.float32).reshape(s.height,s.width,s.nchannels)[...,:3]; b.close()
    hi,lo=a.max(2),a.min(2); sat=(hi-lo)/np.maximum(hi,1e-4); w=np.clip((sat-.35)/.2,0,1)*np.clip((a[...,2]-np.maximum(a[...,0],a[...,1]))/.08,0,1)
    g=(a@np.array([.3,.4,.3],np.float32))[...,None]; want=g*np.array([.78,.92,1.05],np.float32)*1.05; q=a+(want-a)*w[...,None]; print(n,s.width,'changed share',round(float((w>.5).mean()),3),'mean before',np.round(a[w>.5].mean(0),2) if (w>.5).any() else '-','after',np.round(q[w>.5].mean(0),2) if (w>.5).any() else '-')
    t=o.ImageSpec(s.width,s.height,3,'uint8'); t.attribute('Compression','jpeg:95'); t.attribute('jpeg:subsampling','4:4:4'); f=o.ImageOutput.create(D+n); f.open(D+n,t); f.write_image((np.clip(q,0,1)*255+.5).astype(np.uint8)); f.close()
