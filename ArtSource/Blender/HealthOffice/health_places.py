"""Office of Public Health: where everything stands. Plan metres, yaw in degrees counter-clockwise seen from above; at yaw 0 a part looks to -y (down on the plan).
   python -I health_places.py <project root>     writes Hea_Places.json for HealthBuilder"""
import json,sys,random,math
ROOT=sys.argv[1]; P=json.load(open(ROOT+'/Assets/HealthOffice/Models/Hea_Plan.json')); K=json.load(open(ROOT+'/ArtSource/Blender/HealthOffice/hparts.json')); MAP=set(K['mapped']); BOX={p['name']:(p['lo'],p['hi']) for p in K['parts']}
R={r['name']:r for r in P['rooms']}; I=[]; L=[]; D=[]; S=[]; C=[]; G=[]; A=[]; rnd=random.Random(1914)
S_,N_,W_,E_=180,0,90,270        # a wall's name: the side of the room it stands on; what hangs on it looks into the room
def put(part,x,y,z=0.,yaw=0.,solid=0,name='',gi='',pitch=0.,roll=0.,scale=1.,group='Things'): I.append(dict(part=part,name=name or part,x=round(x,3),y=round(y,3),z=round(z,3),yaw=yaw,pitch=pitch,roll=roll,scale=scale,solid=solid,gi=gi or ('map' if part in MAP else 'probe'),group=group)); return I[-1]
def wall(part,room,side,at,z=0.,off=0.,**k):
    r=R[room]; x,y=dict(S=(at,r['y0']+off),N=(at,r['y1']-off),W=(r['x0']+off,at),E=(r['x1']-off,at))[side]; return put(part,x,y,z,dict(S=S_,N=N_,W=W_,E=E_)[side],**k)
def lamp(kind,x,y,z,yaw,wing,room,power=1.,on=1,name='',tone=0,part=1): L.append(dict(kind=kind,name=name or f'{room}_{len(L)}',x=x,y=y,z=z,yaw=yaw,wing=wing,room=room,power=power,on=on,tone=tone))
def solid(n,x0,x1,y0,y1,z0,z1): S.append(dict(name=n,x0=x0,x1=x1,y0=y0,y1=y1,z0=z0,z1=z1))
def decal(mat,x,y,z,dx,dy,dz,w,h,rot=0.,fade=1.,cell='',depth=.4):
    if dz: depth=.03      # a mark on the floor must not climb the wall beside it
    C.append(dict(mat=mat,x=x,y=y,z=z,dx=dx,dy=dy,dz=dz,w=w,h=h,rot=rot,fade=fade,cell=cell,depth=depth))
O=.034       # thickness of the hall's cladding
# ================================================================ A, the hall
put('Lift_Front@Sta',4,7,0,W_,name='Lift_Front',gi='map'); wall('Letters_Name','Hall','E',7.0,3.36); wall('Letters_Motto','Hall','E',7.0,2.90)
wall('Plan_Board','Hall','E',7.45,0,O,name='Plan_Board'); wall('Plan_Tube','Hall','E',7.45,0,O,name='Plan_Tube',gi='none')
wall('Wing_B','Hall','E',10.5,2.62); wall('Wing_C','Hall','E',3.0,2.62); wall('Sign_WayOut','Hall','E',9.25,1.62,O); wall('Notice_last','Hall','W',4.35,1.50,O)
wall('Directory','Hall','W',2.6,0,O); wall('Poster_1','Hall','W',11.0,0,O); wall('Poster_2','Hall','W',12.4,0,O); wall('Poster_2','Hall','S',6.0,0,O); wall('Name_LIFT','Hall','W',9.75,1.75,O); wall('Name_MAIN_STAIR','Hall','S',7.3,1.75,O)
put('Reception',12,11.2,0,0,solid=1); wall('Clock','Hall','N',12,2.95,.10,name='Clock_Hall'); wall('Clock_Hands','Hall','N',12,2.95,.10,gi='probe'); wall('Staff_Board','Hall','N',9.4,0,.075); put('Book',11.35,11.02,1.10,0,name='Visitors_Book'); put('Bell',12.1,10.98,1.10,name='Bell'); put('Phone',13.35,11.10,1.10,-14); put('Lamp_Desk',12.75,11.05,1.10,8); put('Paper_Pile',10.35,11.05,1.10,12); put('Work_Chair_LOD0@Sta',12.2,12.55,0,155,solid=2); put('Work_Chair_LOD0@Sta',10.2,12.7,0,200,solid=2)
wall('Card_Cabinet','Hall','N',14.6,0,.075,solid=1); wall('Work_File_LOD0@Sta','Hall','N',16.1,0,.42,solid=1); wall('Work_File_LOD0@Sta','Hall','N',16.6,0,.42,solid=1); put('Litter_1',13.4,12.7)
put('Gate',12,-.10,0,0); solid('Gate',8,16,-.2,0,0,3.1)
wall('Bench','Hall','S',17.6,0,.40,solid=1); wall('Bench','Hall','S',5.7,0,.40,solid=1); put('Bench',8.6,8.2,0,0,solid=1,name='Bench_Mid'); put('Work_Chair_LOD0@Sta',15.2,6.9,0,271,solid=2)      # one chair in the middle of the hall, turned to the lift
# the queue: cases that stand in one line from the desk to the lift, and nobody with them
q=[('SA',10.9,10.05),('Suitcase_1',10.25,9.45),('SB',9.6,8.9+.45),('Suitcase_2',8.95,8.95),('SA2',8.05,7.55),('SB2',7.3,7.35),('Suitcase_1',6.5,7.2),('Suitcase_2',5.75,7.05)]
Q={'SA':'Loose_SuitcaseA_33@Dis','SA2':'Loose_SuitcaseA_147@Dis','SB':'Loose_SuitcaseB_35@Dis','SB2':'Loose_SuitcaseB_145@Dis'}
for i,(p,x,y) in enumerate(q): put(Q.get(p,p),x,y+(.0 if i else 0),0,dict(Suitcase_1=62,Suitcase_2=70).get(p,8*(i%3)),name=f'Queue_{i}',solid=3)
put('Loose_Wheelchair_140@Dis',12.6,1.35,0,12,name='Wheelchair',solid=3); put('Litter_3',5.0,12.8); put('Loose_SuitcaseA_36@Dis',18.6,12.6,.115,20,solid=3); wall('Prop_Extinguisher@Sta','Hall','S',16.4,0,.30)
for i,(x,y,p) in enumerate(((6.6,2.1,0),(10.3,2.1,0),(13.7,2.1,.42),(17.4,2.1,0),(6.6,5.3,0),(10.3,5.3,0),(13.7,5.3,0),(17.4,5.3,.72),(6.6,8.7,.85),(10.3,8.7,0),(13.7,8.7,0),(17.4,8.7,0),(6.6,11.9,0),(10.3,11.9,0),(13.7,11.9,.60),(17.4,11.9,0))): lamp('opal',x,y,5.19,0,'A','Hall',p or 1.,1 if p else 0,tone=1)     # four of sixteen still burn: light at the lift, the desk, the board and the stair, dark between them
lamp('plan',19.72,7.45,2.52,E_,'A','Hall',.6); lamp('desk',12.75,11.05,1.42,8,'A','Hall',.5); lamp('cage',15.7,-3.9,3.0,S_,'A','Stair',.55,tone=1); lamp('cage',19.95,3.0,3.12,E_,'A','Hall',.9,name='Lamp_Red',tone=1)     # over the red doors: the way in
# ================================================================ B, administration
B='CorrB'; wall('Wing_A',B,'W',10.5,2.56); wall('Wing_E',B,'E',10.5,2.56); wall('Wing_D',B,'S',42,2.56)
for x,n in ((23.7,'REGISTRY'),(30.5,'SECRETARY'),(37.2,'DIRECTOR'),(46.9,'CONFERENCE'),(51.2,'TUBE_POST')): wall('Name_'+n,B,'N',x-.82,1.62)
for n,x in (('D_Registry',23.7),('D_Director',37.2),('D_Conf',46.9)): put('Door_WoodFrame',x,12,0,0,name='Frame_'+n)
put('Door_WoodFrame',41,15.4,0,270,name='Frame_D_DirConf'); wall('Shut_Wood',B,'N',30.5,name='Locked_Secretary'); wall('Shut_Wood',B,'N',51.2,name='Locked_Tube'); solid('TubeShut',50.6,51.8,12.0,12.3,0,2.3); wall('Shut_Wood',B,'S',26.0,name='Locked_Washroom'); wall('Name_WASHROOM',B,'S',26.82,1.62); wall('Shut_Wood',B,'S',34.4,name='Locked_StoreB'); wall('Name_STORE',B,'S',35.22,1.62)
wall('Bench',B,'N',27.6+.0,0,.40,solid=1); wall('Bench',B,'N',33.0,0,.40,solid=1); wall('Notice_knock',B,'S',23.1,1.75); wall('Poster_1',B,'S',30.4,0,.012); wall('Prop_Extinguisher@Sta',B,'N',39.4,0,.2); wall('Clock',B,'S',38.2,2.12,name='Clock_B'); wall('Clock_Hands',B,'S',38.2,2.12)
put('Litter_1',29.2,10.6); put('Litter_3',36.0,10.9); put('Loose_SuitcaseB_34@Dis',40.0,11.2,.12,40,solid=3); wall('Fuse_Box',B,'S',53.2,0,name='Fuse_Box'); solid('FuseBox',52.92,53.48,9.0,9.15,1.1,1.8); wall('Lamp_Exit',B,'N',49.2,2.28,name='Exit'); wall('Trolley',B,'N',54.3,0,.36,solid=1)
# where the ceiling came down
put('Duct_TornA',45.75,9.36,2.42,180,name='Fallen_A'); put('Duct_TornC',45.9,10.35,.05,168,pitch=0,name='Fallen_B'); put('Rubble_2',44.4,10.5); put('Rubble_1',45.2,11.2); put('Rubble_1',43.8,9.9,0,90); put('Rubble_3',42.9,10.7); put('Rubble_3',46.4,10.0); put('Work_Locker_LOD0@Sta',44.3,11.3,.46,4,roll=90); put('Table_Read',44.6,9.75,.86,8,roll=74); put('Ceil_Bar',44.8,10.6,1.2,40,roll=20); put('Ceil_Bar',44.1,10.9,1.7,-30,roll=-25)
for i in range(9): put('Ceil_Tile',rnd.uniform(42.6,46.8),rnd.uniform(9.5,11.6),.02+.02*i,rnd.uniform(0,90),roll=rnd.uniform(-12,12))
put('Card_Cabinet',44.95,10.95,.02,100,pitch=0); solid('Blocked',43.35,45.75,9,12,0,2.85)
for x,on in ((22.8,1),(27.2,1),(31.6,0),(36.0,1),(40.4,1),(48.4,1),(52.8,1)): lamp('tube',x,10.9,2.85,0,'B',B,1.,on)
# registry
Rm='Registry'; put('Prop_Desk@Sta',22.6,15.6,0,90,solid=1,gi='map'); put('Typewriter',22.55,15.55,.79,92); put('Work_Chair_LOD0@Sta',23.55,15.7,0,250,solid=2); put('Lamp_Desk',22.5,16.35,.79,100); put('Paper_Pile',22.74,15.12,.79,96); put('Fan_Base',22.42,14.98,.79,90,name='Fan_Registry')
for i in range(5): wall('Work_File_LOD0@Sta' if i!=3 else 'Work_FileOpen_LOD0@Sta',Rm,'N',24.7+i*.48,0,.36,solid=1)
wall('Card_Cabinet',Rm,'E',14.6,0,solid=1); put('Rack_1',21.42,13.55,0,0,solid=1); put('Litter_2',24.6,14.6); wall('Clock',Rm,'N',23.0,2.1); wall('Clock_Hands',Rm,'N',23.0,2.1); lamp('tube',23.7,15.1,2.85,0,'B',Rm,1.); lamp('desk',22.5,16.35,1.11,100,'B',Rm,.45)
# director
Rm='Director'; put('Desk_Director',37.4,15.7,0,0,solid=1); put('Chair_Leather',37.3,16.75,0,8,solid=2); [wall('Shelf_Books',Rm,'N',x,0,solid=1) for x in (35.0,36.22,37.44,38.66)]; put('Lamp_Desk',36.75,15.75,.765,-8); put('Phone',38.1,15.75,.765,-20); put('Paper_Pile',36.95,15.42,.765,18)
put('Chair_Leather',36.6,14.1,0,190,solid=2); put('Chair_Leather',38.3,14.2,0,168,solid=2); wall('Clock',Rm,'W',15.2,1.95,name='Clock_Director'); wall('Clock_Hands',Rm,'W',15.2,1.95); wall('Work_Cabinet_LOD0@Sta',Rm,'W',13.4,0,.30,solid=1); put('Suitcase_1',39.7,12.9,0,30,solid=3); lamp('tube',37.5,14.6,2.85,0,'B',Rm,.75); lamp('desk',36.75,15.75,1.085,-8,'B',Rm,.6)
# conference: the ceiling came down here
Rm='Conf'; put('Table_Conf',44.9,15.1,0,86,solid=0); solid('Table',44.2,45.6,13.6,16.6,0,.62); put('Duct_TornA',46.0,14.9,2.35,196,name='Sag'); put('Rubble_2',44.9,15.0,0,0); put('Rubble_1',46.3,14.0); put('Rubble_3',43.4,16.4); [put('Ceil_Tile',rnd.uniform(42.6,47.0),rnd.uniform(13.2,17.2),.012+.015*i,rnd.uniform(0,90),roll=rnd.uniform(-6,6)) for i in range(8)]
for x,y,a,p,z in ((41.95,12.95,-45,0,0),(44.9,17.3,6,0,0),(46.9,16.3,250,90,.30),(43.4,17.2,20,90,.30),(46.4,17.1,-60,0,0)): put('Chair_Leather',x,y,z,a,pitch=p,solid=2)
wall('Work_Board_LOD0@Sta',Rm,'N',44.6,1.5); put('Litter_2',45.6,16.4); put('Door_WoodFallen',47.1,12.9,.024,20); put('Ceil_Bar',45.6,15.6,1.5,70,roll=-32); lamp('tube',42.8,16.9,2.85,90,'B',Rm,1.25,1); lamp('tube',47.1,13.6,2.85,90,'B',Rm,1.,0)
# ================================================================ C, records
Rm='Archive'; wall('Return_Open',Rm,'N',28.6,0); put('Return_Grille',28.35,4.75,0,-24); wall('Return_Open',Rm,'S',29.4,0); wall('Wing_A',Rm,'W',3.0,2.62); wall('Wing_C',Rm,'W',5.1,1.9); wall('Name_READING_ROOM',Rm,'E',4.3,1.62);
for i,x in enumerate((22.9,24.75,26.6,28.45,30.3,32.15)):
    for j,y in enumerate((-5.05,-3.28,-1.51,.26)):
        if (i,j)==(4,3): continue
        put(f'Rack_{(i*2+j*3)%3+1}',x,y,0,90,solid=1)
    if i not in(3,): put(f'Rack_{(i+1)%3+1}',x,5.05,0,90,solid=1)
put('Rack_3',30.55,.55,.10,74,roll=0,pitch=0,solid=1); put('Litter_2',29.4,1.9); put('Litter_1',31.4,2.6); put('Litter_1',23.9,2.4); put('Prop_Ladder@Sta',25.7,1.35,0,12); put('Prop_CardBox@Sta',27.55,4.2,0,30,solid=3); put('Prop_CardBox@Sta',27.4,4.25,.34,12); put('Prop_HandTruck@Sta',21.3,4.7,0,200); put('Work_Box_A@Sta',29.6,4.4,0,10,solid=3); put('Work_Box_C@Sta',33.3,1.2,0,60,solid=3)
for x,y,on in ((23.8,3.0,1),(29.4,3.0,1),(23.8,-1.8,0),(27.5,-2.2,1),(31.2,-3.4,0),(33.1,3.0,0)): lamp('tube',x,y,3.4,0 if y>2 else 90,'C',Rm,.95,on)
lamp('cage',23.85,-5.93,2.6,S_,'C',Rm,.55); lamp('cage',31.2,5.93,2.6,N_,'C',Rm,.45)     # the outer aisles: weak, but not black
Rm='Reading'; [put('Table_Read',37.0,y,0,90,solid=1) for y in (3.4,-3.4)]; [put('Work_Chair_LOD0@Sta',x,y,0,a,solid=2) for x,y,a in ((36.1,3.8,-88),(37.95,2.9,95),(36.0,-3.0,-70),(38.2,-3.9,60))]; put('Lamp_Desk',37.05,3.95,.765,90); put('Lamp_Desk',37.0,-2.8,.765,95); wall('Card_Cabinet',Rm,'N',36.2,0,solid=1); wall('Card_Cabinet',Rm,'S',36.4,0,solid=1); wall('Work_Shelf_LOD0@Sta',Rm,'N',38.6,0,.26,solid=1); [wall(f'Work_Row_{c}_LOD0@Sta',Rm,'N',38.6,z,.26) for c,z in (('A',1.04),('B',1.50),('D',.58))]
put('Fan_Base',37.0,3.28,.765,262,name='Fan_Reading'); put('Paper_Pile',37.1,2.8,.765,80); put('Litter_3',38.4,.9); wall('Clock',Rm,'W',-1.4,2.1); wall('Clock_Hands',Rm,'W',-1.4,2.1); wall('Wing_D',Rm,'E',-.5,2.62); lamp('tube',37.0,2.6,3.0,90,'C',Rm,1.2); lamp('tube',37.0,-3.2,3.0,90,'C',Rm,.38); lamp('desk',37.05,3.95,1.085,90,'C',Rm,.5)
# ================================================================ D, plant
Rm='CorrD'; wall('Wing_C',Rm,'W',-.5,2.62); [wall('Conduit_Run',Rm,'N',x+2,1.25) for x in (44,46,48,50,52)]; [wall('Conduit_Run',Rm,'S',x,2.45) for x in (48.3,50.3)]; wall('Name_PLANT_ROOM',Rm,'S',47.0,1.62); wall('Shut_Steel',Rm,'S',53,name='Locked_Electrical'); wall('Name_ELECTRICAL',Rm,'S',53.8,1.62); put('Prop_Cart@Sta',54.6,.2,0,90,solid=1); put('Prop_Barrel@Sta',55.4,-1.4,0,40,solid=2); wall('Prop_Extinguisher@Sta',Rm,'E',.6,0,.2); put('Steam_Pipe_A',43.6,1.0,0,0,name='Steam_A'); put('Steam_Pipe_B',47.55,-2.0,0,0,name='Steam_B'); solid('SteamPipe',47.44,47.66,-10,-9.77,0,2.4)
for x in (46.0,51.5): lamp('cage',x,.93,2.35,N_,'D',Rm,1.)
Rm='PassD'; wall('Wing_B',Rm,'N',42,2.62); wall('Prop_UtilityBox1@Sta',Rm,'W',5.4,0,.24,solid=1); wall('Prop_ToolCart@Sta',Rm,'W',3.2,0,.42,solid=1); lamp('cage',43.55,4.6,2.08,E_,'D',Rm,1.0)
Rm='Plant'; put('Header',44.6,-9.45,0,180,solid=1)
for i,w in enumerate('FEDCBA'): put('Riser_'+w,42.85+i*.70,-9.45,0,180,name='Riser_'+w)
put('Blower',49.35,-5.4,0,270,solid=0); solid('Blower',48.8,49.95,-7.9,-4.2,0,2.2); put('Duct_Up',49.32,-6.14,2.16,0); wall('Poster_Air',Rm,'W',-7.6); put('Work_Bench_LOD0@Sta',41.0,-4.6,0,90,gi='map'); solid('Workbench',40.62,41.37,-5.65,-3.55,0,.90); solid('Workboard',40.62,40.74,-5.65,-3.55,.90,1.88); put('Sheet_log',41.05,-4.45,.903,96,name='Read_Log'); put('Prop_Thermos@Sta',41.1,-3.95,.900,20); put('Lamp_Desk',40.95,-5.2,.900,100); put('Work_Chair_LOD0@Sta',42.0,-4.5,0,262,solid=2); put('Prop_Toolbox@Sta',42.4,-3.0,0,30,solid=3); put('Prop_OilCan@Sta',48.4,-8.6,0,70); wall('Clock',Rm,'N',43.4,2.2); wall('Clock_Hands',Rm,'N',43.4,2.2); wall('Prop_Broom@Sta',Rm,'N',50.4,0,.25); put('Prop_Barrel@Sta',50.4,-9.3,0,0,solid=2); put('Prop_Barrel@Sta',49.7,-9.45,0,70,solid=2); wall('Name_NO_ENTRY',Rm,'E',-8.8,1.6)
lamp('tube',43.2,-6.6,4.4,0,'D',Rm,1.1); lamp('tube',46.6,-6.6,4.4,0,'D',Rm,1.1); lamp('cage',46.9,-9.93,3.3,S_,'D',Rm,.8); lamp('desk',40.95,-5.2,1.220,100,'D',Rm,.6)
# ================================================================ E, laboratories
wall('Lamp_Exit','Conf','W',15.4,2.30,name='Exit_Conf'); wall('Lamp_Exit','Director','S',37.2,2.33,name='Exit_Director'); wall('Lamp_Exit','CorrB','N',32.3,2.28,name='Exit_West')
Rm='CorrE'; wall('Wing_E',Rm,'S',58.95,1.75); wall('Wing_F',Rm,'S',74.85,1.75); wall('Wing_B',Rm,'W',10.5,2.56); wall('Wing_F',Rm,'E',10.5,2.56); wall('Air_Cabinet',Rm,'S',58.3,0,name='Cabinet_E',solid=1); wall('Air_Cabinet',Rm,'S',74.2,0,name='Cabinet_F',solid=1); wall('Shut_Steel',Rm,'S',62.4,name='Locked_StoreE'); wall('Name_STORE',Rm,'S',63.22,1.62); wall('Shut_Steel',Rm,'N',74.0,name='Locked_LabStore'); wall('Name_STAFF_ONLY',Rm,'N',73.2,1.62); wall('Name_PIPES',Rm,'S',70.0,1.62)
for n,x in (('D_Lab1',60),('D_Lab2',68.2)): put('Door_SteelFrame',x,12,0,0,name='Frame_'+n)
wall('Name_LABORATORY_1',Rm,'N',59.2,1.62); wall('Name_LABORATORY_2',Rm,'N',67.4,1.62); wall('Trolley',Rm,'N',62.9,0,.36,solid=1); wall('Poster_2',Rm,'N',65.4,0,.012); wall('Notice_door',Rm,'S',73.3,1.5); wall('Prop_Extinguisher@Sta',Rm,'S',60.3,0,.2); wall('Lamp_Exit',Rm,'N',57.4,2.28,name='Exit'); wall('Lamp_Exit',Rm,'N',71.5,2.28,name='Exit')
put('Loose_Wheelchair_38@Dis',71.9,11.1,0,60,name='Wheelchair_E',solid=3)
for x,on in ((58.4,1),(62.8,1),(67.2,1),(71.6,1),(74.9,1)): lamp('tube',x,10.9,2.85,0,'E',Rm,1.1,on,tone=2)
Rm='Lab1'; wall('Bench_Lab',Rm,'N',61.4,0,.42,solid=1); put('Bench_Lab2',60.1,14.6,0,180,solid=1); wall('Lab_Board',Rm,'W',15.2); wall('Fridge',Rm,'E',13.3,0,.36,solid=1); put('Microscope',59.6,14.5,.90,170); put('Microscope',60.4,14.45,.90,200); [put('Prop_Stool@Sta',x,y,0,a,solid=2) for x,y,a in ((59.6,13.75,10),(60.7,13.8,70),(61.2,16.6,30))]; put('Work_Papers_A_LOD0@Sta',61.1,14.6,.90,190); wall('Clock',Rm,'E',15.6,2.1); wall('Clock_Hands',Rm,'E',15.6,2.1); wall('Shelf_Books',Rm,'W',17.2,0,solid=1); lamp('tube',58.6,15.2,2.85,0,'E',Rm,1.1,tone=2); lamp('tube',61.8,15.2,2.85,0,'E',Rm,1.1,tone=2)
Rm='Lab2'; put('Bench_Lab2',66.1,13.6,.40,20,roll=64,solid=0); solid('BenchDown',64.7,67.4,12.9,14.4,0,.8); wall('Bench_Lab',Rm,'N',69.8,0,.42,solid=1); put('Rubble_2',68.3,15.3); put('Rubble_1',67.0,16.2); put('Duct_TornA',69.6,15.35,2.38,186); put('Fridge',65.0,16.9,.36,20,pitch=-90,solid=0); solid('FridgeDown',64.4,65.8,15.8,18,0,.7); [put('Ceil_Tile',rnd.uniform(66,70.4),rnd.uniform(13.4,16.8),.012+.014*i,rnd.uniform(0,90),roll=rnd.uniform(-6,6)) for i in range(7)]; put('Prop_Stool@Sta',69.0,13.6,.18,40,roll=90,solid=3); put('Prop_Stool@Sta',70.9,14.9,0,40,solid=2); put('Litter_1',69.4,14.0); put('Ceil_Bar',68.0,15.6,1.4,20,roll=-36); lamp('tube',70.9,13.6,2.85,90,'E',Rm,1.,1,tone=2,name='Lab2_Sick')
Rm='Niche'; put('Riser_B_low',69.0,4.42,0,180,name='Riser_B_low'); put('Riser_D',67.55,4.35,-1.56,180); put('Conduit_Run',67.0,6.0,1.4,90); put('Conduit_Run',71.0,8.2,1.7,270); put('Prop_Toolbox@Sta',70.5,4.7,0,120,solid=3); lamp('cage',70.9,5.6,2.2,E_,'E',Rm,.9)
# ================================================================ F, isolation
Rm='CorrF'; wall('Wing_E',Rm,'W',10.5,2.50); 
for side,y,n in (('E',.4,2),('W',.4,1),('E',-4.6,4),('W',-4.6,3),('E',-9.6,5)): wall('Door_Iso',Rm,side,y,name=f'Iso_{n}',gi='probe' if n==4 else ''); wall(f'Room_{n}',Rm,side,y+(.88 if side=='W' else -.88),1.62)
wall('Room_6',Rm,'W',-8.72,1.62); wall('Shut_Steel',Rm,'E',9.6,name='Locked_Linen'); wall('Name_LINEN',Rm,'E',8.75,1.62); wall('Shut_Steel',Rm,'W',6.4,name='Locked_StaffF'); wall('Name_STAFF_ONLY',Rm,'W',7.25,1.62); wall('Name_COLD_STORE',Rm,'S',76.85,1.75); put('Shutter_Guide',77.9,3,0,180); put('Shutter_SignBack',77.9,2.785,2.46,0); wall('Poster_2',Rm,'E',6.0,0,.012); put('Trolley',78.95,-1.7,0,90,solid=1); wall('Bench',Rm,'W',-2.1,0,.40,solid=1); put('Drip',76.75,-6.4,-.03); wall('Lamp_Exit',Rm,'W',4.4,2.25,name='Exit'); wall('Lamp_Exit',Rm,'W',-6.9,2.25,name='Exit'); put('Litter_3',78.0,-7.6); put('Loose_SuitcaseB_145@Dis',76.8,1.7,0,20,solid=3)
for y,on in ((10.4,1),(6.0,1),(.9,1),(-3.4,0),(-7.6,1),(-11.6,1)): lamp('tube',77.7,y,2.6,90,'F',Rm,.9,on,tone=2)
Rm='Room6'; put('Bed',71.75,-10.7,0,0,solid=1); put('Drip',72.55,-9.6,-.03); put('Prop_Stool@Sta',73.6,-7.8,0,0,solid=2); put('Duct_TornB',74.6,-8.4,2.18,196,name='Torn_6'); put('Rubble_1',72.9,-9.5); put('Rubble_3',73.9,-8.6); put('Trolley',75.4,-11.5,0,0,solid=1); put('Door_SteelFrame',76.4,-9.6,0,90,name='Frame_D_Room6'); lamp('tube',74.3,-10.4,2.6,90,'F',Rm,.8,1,tone=2)
Rm='Cold'; 
for x in (73.6,75.0,80.6,82.0): wall('Cold_Shelf',Rm,'S',x,0,.30,solid=1)
wall('Cold_Shelf',Rm,'S',77.8,0,.30,solid=1,name='Cold_Shelf_Case'); [wall('Cold_Shelf',Rm,s,y,0,.30,solid=1) for s in 'WE' for y in (-18.4,-16.9,-15.4)]; put('Vaccine_Case',77.8,-20.02,.76,180,name='Vaccine_Case'); put('Cold_Unit',75.4,-20.4,2.95,180); put('Cold_Unit',80.2,-20.4,2.95,180)
for i,(x,y,z) in enumerate(((73.5,-20.05,.76),(75.2,-20.1,1.26),(80.4,-20.05,.26),(82.65,-17.0,.76))): put('Prop_CardBox@Sta',x,y,z,rnd.uniform(-12,12),scale=.8)
lamp('tube',76.0,-16.8,3.0,0,'F',Rm,1.2,1,tone=3); lamp('tube',79.6,-16.8,3.0,0,'F',Rm,1.2,1,tone=3); lamp('tube',77.8,-19.3,3.0,0,'F',Rm,1.,1,tone=3)
# ================================================================ ducts: straight runs with a grille every few metres
def run(wing,x0,y0,x1,y1,z,gr,end=(1,1)):
    ln=math.hypot(x1-x0,y1-y0); a=math.degrees(math.atan2(y1-y0,x1-x0)); ux,uy=(x1-x0)/ln,(y1-y0)/ln; t=0.
    while t<ln-.45:
        n=2 if ln-t>1.9 else 1; put('Duct_2' if n==2 else 'Duct_1',x0+ux*t,y0+uy*t,z,a,group='Ducts',scale=1.); t+=n
    for on,(x,y) in zip(end,((x0,y0),(x1,y1))):
        if on: put('Duct_End',x,y,z,a if (x,y)==(x1,y1) else a+180,group='Ducts')
    for name,t in gr: x,y=x0+ux*t,y0+uy*t; G.append(dict(name=name,wing=wing,x=x,y=y,z=z,yaw=a)); put('Duct_Grille',x,y,z-.001,a,group='Ducts'); put('Strips',x,y,z-.03,a,name='Strips_'+wing,group='Ducts',gi='probe')
Z=2.43; run('B',20.4,9.36,43.4,9.36,Z,[('B-1',2.0),('B-2',6.6),('B-3',12.0),('B-4',17.0),('B-5',21.4)],(0,0)); run('B',45.8,9.36,55.8,9.36,Z,[('B-6',2.6),('B-7',8.4)],(0,0)); run('C',20.4,2.2,34.0,2.2,2.96,[('C-1',2.4),('C-2',6.2),('C-3',10.2)],(0,0)); run('C',34.3,2.2,40.0,2.2,2.57,[('C-4',2.6)],(0,0)); run('D',40.4,-1.55,56.0,-1.55,2.66,[('D-1',3.4),('D-2',7.6),('D-3',12.4)],(0,0)); run('D',40.78,1.0,40.78,8.6,2.66,[('D-4',4.6)],(0,0)); run('E',56.2,9.36,76.0,9.36,Z,[('E-1',2.8),('E-2',7.0),('E-3',10.6),('E-4',14.8),('E-5',18.0)],(0,0)); run('F',79.05,12.0,79.05,3.2,2.18,[('F-1',2.2),('F-2',6.6)],(0,0)); run('F',79.05,2.8,79.05,-13.0,2.18,[('F-3',1.6),('F-4',5.4),('F-5',9.0),('F-6',13.6)],(0,0))
for g in G: s=1 if g['wing'] in 'BCDE' and g['name']!='D-4' else 0; a=math.radians(g['yaw']); nx,ny=(0,1) if s else ((1,0) if g['name']=='D-4' else (-1,0)); put('Grille_'+g['name'],g['x']+nx*.262,g['y']+ny*.262,g['z']+.18,180 if s else (90 if g['name']=='D-4' else 270),group='Ducts')
[put('Duct_Grille',x,y,z,a,group='Ducts') for x,y,z,a in ((6.6,7.0,4.71,0),(13.7,7.0,4.71,0))]
# ================================================================ dirt that is laid over things
decal('dust',9.2,5.2,.0,0,0,-1,5.5,5.5,20,.55,'dust'); decal('dust',28.5,10.6,.0,0,0,-1,3.,3.,100,.6,'dust'); decal('dust',36.6,1.0,.0,0,0,-1,4.,4.,10,.6,'dust'); decal('dust',77.9,-8.4,.0,0,0,-1,3.,3.,40,.8,'dust')
decal('scrape',74.6,-7.95,0.0,0,0,-1,2.6,1.4,160,.9,'scrape'); decal('scrape',76.2,-8.9,.0,0,0,-1,2.2,1.2,250,.9,'scrape'); decal('tally',73.7,-12.0,1.40,0,-1,0,2.1,1.05,0,.95,'tally')
for x,y,z,dx,dy,w,h in ((22.5,12,2.0,0,1,.7,1.5),(48.6,9,1.9,0,-1,.8,1.7),(39.8,12,2.0,0,1,.6,1.3),(59.0,12,2.0,0,1,.6,1.5),(76.4,-7.0,1.8,-1,0,.8,1.5),(79.4,4.9,1.8,1,0,.7,1.5),(35.8,18,2.0,0,1,.9,1.6),(40.0,-2.4,2.0,1,0,.9,1.8),(20,13.2,3.6,1,0,1.2,2.2),(4,1.4,3.6,-1,0,1.0,2.0),(16.6,0,3.8,0,-1,1.1,2.2),(71.6,-12,1.8,0,-1,.6,1.4)): decal('smoke',x,y,z,dx,dy,0,w,h,0,.75,'smoke')
decal('Sta_D_LeakA',30.0,12,1.9,0,1,0,.8,1.5,0,.8); decal('Sta_D_LeakB',47.6,18,1.9,0,1,0,1.1,1.9,0,.9); decal('Sta_D_LeakC',40.4,-7.9,2.6,-1,0,0,1.6,2.6,0,.9); decal('Sta_D_LeakA',71,6.4,1.6,1,0,0,1.0,1.9,0,.9); decal('Sta_D_Crack',42.6,18,1.6,0,1,0,1.7,1.7,0,.9); decal('Sta_D_Crack',72.6,-9,1.5,-1,0,0,1.4,1.4,40,.9); decal('Sta_D_Crack',20.4,-3,1.7,-1,0,0,1.9,1.9,0,.8)
for t in I:            # fallen ceiling tiles: the lowest edge lies on the floor, the rest leans on the rubble
    if t['part']=='Ceil_Tile' and t['z']<.3: t['z']=round(.004+.295*abs(math.sin(math.radians(t['roll']))),3)
json.dump(dict(items=I,lamps=L,solids=S,decals=C,grilles=G),open(ROOT+'/Assets/HealthOffice/Models/Hea_Places.json','w'),indent=0)
miss=sorted({i['part'] for i in I if '@' not in i['part'] and i['part'] not in BOX}); print(len(I),'things',len(L),'lamps',sum(l['on'] for l in L),'lit',len(G),'grilles','MISSING '+str(miss) if miss else '')
