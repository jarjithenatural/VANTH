"""Office of Public Health: common ground of its model scripts. Uses the station's kit (read only) and gives every material its own name (Hea_...).
Plan metres: x to the right from behind the lift, y up, z height. Unity turns the whole plan half a turn (HealthBuilder.Root)."""
import sys,os; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE+'/../PostArtifact'); sys.path.insert(0,HERE)
from stkit import *
ARG=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['.']; ROOT=ARG[0]; OUT=ROOT+'/Assets/HealthOffice/Models'; PI=math.pi
TR=Matrix.Translation; RX=lambda a:Matrix.Rotation(a,4,'X'); RY=lambda a:Matrix.Rotation(a,4,'Y'); RZ=lambda a:Matrix.Rotation(a,4,'Z')
def names():
    for m in bpy.data.materials:
        if m.name.startswith('Sta_'): m.name='Hea_'+m.name[4:]
def write(objs,path): names(); save(objs,path); print('wrote',os.path.basename(path),len(objs),'parts',sum(tris(o) for o in objs),'triangles')
