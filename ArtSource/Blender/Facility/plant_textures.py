"""The Plant: its CC0 scans in the game's order, graded to believable brightness. Same method as fac_textures.py.
   python -I plant_textures.py <root> [part of a name]"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); import fac_textures as T
T.O=sys.argv[1]+'/Assets/Facility/Plant/Textures/'
# mean reflectance, share of its own colour that stays
T.GRADE.update({'Pla_Board':((.245,.238,.222),.45),'Pla_Cast':((.285,.278,.262),.45),'Pla_Brick':((.44,.435,.385),.42),'Pla_Tread':((.27,.268,.262),.16),'Pla_Rubber':((.046,.047,.047),.2),'Pla_Alu':((.60,.605,.61),.3),'Pla_Iron':((.30,.295,.285),.5)})
J=[('concrete_layers_02','Pla_Board','ph'),('concrete_wall_008','Pla_Cast','ph'),('painted_worn_brick','Pla_Brick','ph'),('metal_plate','Pla_Tread','ph'),('rubber_tiles','Pla_Rubber','ph'),('Metal032','Pla_Alu','ac'),('Metal041A','Pla_Iron','ac'),('mounted_fluorescent_lights','Pla_P_tubes','ph')]
if __name__=='__main__':
    from concurrent.futures import ThreadPoolExecutor
    with ThreadPoolExecutor(2) as e: [print(l,flush=True) for l in e.map(T.one,[j for j in J if len(sys.argv)<3 or sys.argv[2] in j[1]])]
