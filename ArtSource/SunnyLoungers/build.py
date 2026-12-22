"""Holiday / South Beach. Run with Blender 5 in background with --factory-startup.
Units in metres. -Y faces the camera. Each independently animated assembly is
parented to a named empty. Closed drapes use the 'Loose' shape key.
"""
import bpy, math, struct, os, sys, collections
from math import sin,cos,pi,tau,sqrt,radians,exp
from mathutils import Vector as V, Quaternion, Euler
from pathlib import Path
from functools import lru_cache
out=Path(__file__).resolve().parent
if not bpy.app.background or bpy.data.filepath or (out/"SunnyLoungers.blend").exists():
    raise RuntimeError("Copy this generator to an empty directory and run Blender --background --factory-startup --python build.py")
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.view_settings.view_transform='Standard'
scene.render.engine='CYCLES'
scene.cycles.samples=14
scene.cycles.use_denoising=True
scene.render.resolution_x=2996
scene.render.resolution_y=626
scene.render.resolution_percentage=100
scene.view_settings.exposure=-.145
scene.world=bpy.data.worlds.new('Warm sky')
scene.world.use_nodes=True
bg=scene.world.node_tree.nodes.get("Background")
bg.inputs[0].default_value=(1,.89,.78,1)
bg.inputs[1].default_value=.854
red='ff5144'; coral='ff697e'; pink='fc577d'; cream='fff1d8'; white='fffaf0'
gold='ffb52b'; gilt='e48a13'; honey='ef9c42'; teak='c06b2c'; wood='e38c3f'
royal='a52eaa'; violet='b637af'; plum='792173'; purple='ad30a5'

Z=V((0,0,1))
def direction(a):return V((cos(a),sin(a),0))
def linear(c):return [((x/255+.055)/1.055)**2.4 if x>10 else x/3294.6 for x in bytes.fromhex(c)]
@lru_cache(None)
def material(c):
    m=bpy.data.materials.new('Finish / '+c)
    m.diffuse_color=(*linear(c),1)
    m.use_nodes=True
    bs=m.node_tree.nodes.get("Principled BSDF")
    bs.inputs['Base Color'].default_value=m.diffuse_color
    metal=c in (gold,gilt)
    bs.inputs['Metallic'].default_value=.54 if metal else .0
    bs.inputs['Roughness'].default_value=.28 if metal else .52
    return m
def empty(name,xyz,parent=None):
    o=bpy.data.objects.new(name,None)
    group.objects.link(o);o.empty_display_size=.07
    o.parent=parent;o.location=xyz
    return o
def part(name,xyz=(0,0,0)):
    global anchor,origin
    anchor=empty(name,xyz,root)
    origin=V(xyz)
    groups[variant][name]=[]
def surface(name,points,faces,c,keys=None,flat=False):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([V(p)-origin for p in points],[],faces)
    colors=[c] if isinstance(c,str) else list(dict.fromkeys(c))
    for color in colors:mesh.materials.append(material(color))
    if len(colors)>1:mesh.polygons.foreach_set("material_index",[colors.index(v) for v in c])
    if not flat:mesh.polygons.foreach_set("use_smooth",[True]*len(faces))
    mesh.update()
    o=bpy.data.objects.new(name,mesh)
    group.objects.link(o)
    o.parent=anchor
    groups[variant][anchor.name.split('.')[0]].append((o,colors))
    if keys:
        o.shape_key_add(name='Basis')
        key=o.shape_key_add(name="Loose")
        key.value=0
        o.show_only_shape_key=False
        o.active_shape_key_index=0
        for v,p in zip(key.data,keys):v.co=V(p)-origin
    return o
def grid(name,rows,col,wrap=True,cap=False,invert=False,loose=None):
    n=len(rows[0]); faces=[];colors=[]
    for j in range(len(rows)-1):
        for k in range(n if wrap else n-1):
            a=n*j+k;b=n*j+(k+1)%n
            faces.append((a,b,b+n,a+n));colors.append(col(j,k) if callable(col) else col)
    if cap:
        m=(len(rows)-1)*n
        faces.extend([list(reversed(range(n))),list(range(m,m+n))])
        colors.extend([colors[0],colors[-1]])
    if invert:faces=[tuple(reversed(x)) for x in faces]
    return surface(name,sum(rows,[]),faces,colors,None if loose is None else sum(loose,[]))
def ringxy(x,y,r,steps=4):
    points=[]
    for i,(sx,sy) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))):
        for k in range(steps+1):
            a=(i+k/steps)*pi/2
            points.append(V((sx*(x-r)+r*cos(a),sy*(y-r)+r*sin(a),0)))
    return points
def box(name,p,size,c,r=.06,e=None,n=4,rot=(0,0,0)):
    x,y,z=[v*.5 for v in size]
    r=min(r,x*.996,y*.996);e=min(e if e!=None else r,z*.995,r*.997)
    rows=[];q=Euler(rot).to_quaternion()
    for k in range(8):
        a=(k-3 if k<4 else k-4)*pi/6
        u=e*(1-cos(a));h=(z-e)*(-1 if k<4 else 1)+e*sin(a)
        rows.append([V(p)+q@(v+Z*h) for v in ringxy(x-u,y-u,r-u,n)])
    return grid(name,rows,c,cap=True)
def ball(name,p,size,c,rot=(0,0,0),s=16,t=9,form=1):
    q=Euler(rot).to_quaternion()
    def powr(x):return math.copysign(abs(x)**form,x)
    rows=[]
    for k in range(t+1):
        el=(k/t-.5)*(pi-.003)
        rows.append([V(p)+q@V((size[0]*powr(cos(a)*cos(el)),size[1]*powr(sin(a)*cos(el)),size[2]*powr(sin(el)))) for a in [i*tau/s for i in range(s)]])
    return grid(name,rows,c,cap=True)
def lathe(name,p,profile,c,n=24,axis=(0,0,1)):
    q=Z.rotation_difference(V(axis).normalized())
    return grid(name,[[V(p)+q@(direction(tau*k/n)*radius+Z*h) for k in range(n)] for h,radius in profile],c,cap=True)
def rod(name,a,b,r,c,top=None,n=12):
    delta=V(b)-V(a);h=delta.length
    t=top or r;e=min(h*.26,r*.28,t*.28)
    return lathe(name,a,[(0,r-e),(e,r),(h-e,t),(h,t-e)],c,n,delta)
def disc(name,x,y,z,r,h,c,n=28):
    rod(name,(x,y,z-h/2),(x,y,z+h/2),r,c,n=n)
def tube(name,path,r,c,s=7,closed=False):
    p=list(map(V,path));rows=[];u=None
    for i,point in enumerate(p):
        a=p[i-1] if i or closed else p[i]
        b=p[(i+1)%len(p)] if i+1<len(p) or closed else point
        d=(b-a).normalized()
        if u is None:u=d.cross(Z if abs(d.z)<.86 else V((0,1,0))).normalized()
        else:u=(u-d*u.dot(d)).normalized()
        v=d.cross(u)
        rows.append([point+(u*cos(tau*k/s)+v*sin(tau*k/s))*r for k in range(s)])
    if closed:rows.append(rows[0])
    grid(name,rows,c,cap=not closed)
def rope(name,p,r,thick,c,n=32):
    tube(name,[V(p)+r*direction(tau*i/n) for i in range(n)],thick,c,8,True)
def piping(name,p,w,d,r,c,thick=.014):
    tube(name,[V(p)+v for v in ringxy(w/2,d/2,r,5)],thick,c,7,True)
def blossom(p,r):
    for i in range(5):
        a=i*tau/5
        ball('Hibiscus petal',V(p)+V((cos(a),sin(a)*.51,sin(a)*.82))*.54*r,(.405*r,.175*r,.625*r),'ff4366' if i%2==0 else 'ff6857',(radians(-28),pi/2-a,0),10,6)
    ball('Pollen',V(p)+V((0,-.052,.028)),(.047,)*3,gold,s=9,t=5)
def shell(p,r,c):
    for i in range(-2,3):
        q=Euler((-.3,i*.48,0)).to_quaternion()
        ball("Scallop",V(p)+q@V((0,0,.44*r)),(.239*r,.254*r,r*(.556-.049*abs(i))),c,(-.3,i*.48,0),14,8)
    ball("Hinge",p,(.28*r,.155*r,.085*r),c)
def corner_light(x,y):
    z=.16
    disc('Lantern base',x,y,z+.048,.175,.096,gilt)
    lathe('Frosted glass',(x,y,z),[(.087,.117),(.16,.129),(.38,.118),(.408,.084)],'fff8be',16)
    for i in range(5):
        a=i*tau/5
        rod('Brass strut',(x+.124*cos(a),y+.124*sin(a),z+.084),(x+.124*cos(a),y+.124*sin(a),z+.39),.014,gold,n=7)
    lathe('Lantern crown',(x,y,z),[(.38,.157),(.421,.158),(.49,.085),(.513,.037)],gold,18)
    ball('Finial',(x,y,z+.535),(.046,)*3,gold,s=10,t=6)
def plant(x,y):
    lathe('Woven planter',(x,y,.15),[(0,.102),(.046,.159),(.205,.195),(.306,.171),(.37,.14)],'f9c178',18)
    for i in range(6):rope('Basket reed',(x,y,.243+.04*i),.17+.019*sin(i*.71),.011,'ffdb99',18)
    for k in range(10):
        a=tau*k/10
        ball('Leaf',V((x,y,.553))+direction(a)*.157,(.18,.077,.046),'67b02c' if k%2==0 else 'a0d02d',(0,-.31-.43*(k%2),a),10,5)
    blossom((x,y-.06,.744),.186)

def platform():
    box('Rounded deck',(0,-.058,.074),(3.72,3.16,.148),teak,.247,.041,6)
    if vip:piping('Gold surround',(0,-.058,.11),3.717,3.158,.249,gold,.022)
    for k in range(-6,7):
        x=k*.282
        # Clip the boards to the rounded rim.
        length=3.119-(.083 if abs(k)==6 else 0)
        c=(['de9247','ea9b51','e6954e'] if vip else ['f4ac60','fbb66a','f4a45c'])[k%3]
        box('Teak plank',(x,-.058,.144),(.276,length,.041),c,.096 if abs(k)==6 else .016,.011,3)
def straight():
    if level>1:platform()
    for sign in [-1,1]:
        for end in [-1,1]:
            x=.55*sign;y=1.089*end
            rod('Chair leg',(x,y,base),(x,y,.318),.071,gilt if vip else wood,.092)
    box('Seat frame',(0,0,.337),(1.401,2.635,.151),gilt if vip else wood,.157,.043)
    box('Inset base',(0,0,.456),(1.346,2.584,.127),cream if not vip else plum,.147,.058)
    piping('Seat trim',(0,0,.393),1.392,2.619,.162,gold if vip else 'ffc56f',.017)
def side_table():
    tx,ty=table
    if level==3 and vip:
        lathe('Teak pedestal',(tx,ty,base),[(0,.171),(.032,.202),(.069,.176),(.103,.089),(.406,.089),(.452,.212),(.486,.225)],wood)
        rope('Foot ring',(tx,ty,.199),.185,.018,gold)
    elif lagoon or level==2 and not vip:
        disc('Table pedestal',tx,ty,.41,.266,.46,teak,18)
        wicker('Table cane',tx,ty,.272,.272,.224,.387,12,4)
        for h in [.206,.602]:rope('Table rim',(tx,ty,h),.267,.049,honey,24)
    else:
        for k in range(3):
            d=direction(tau*k/3+.54)
            rod('Table leg',V((tx,ty,base))+d*.305,V((tx,ty,.655))+d*.163,.068,gilt if vip else teak,.085)
    disc('Table top',tx,ty,.665,.369,.134,gold if vip else honey,32)
    disc('Tray',tx,ty,.732,.308,.024,'ffbe57' if vip else 'ffbe68',32)
    if vip:rope('Table rim',(tx,ty,.74),.345,.018,gold)
    if lagoon:
        part('Drink',(tx,ty,.744))
        coconut(tx,ty)
    elif level<3 or vip:
        part('Drink',(tx,ty,.744))
        lathe('Pineapple',(tx,ty,.744),[(0,.116),(.06,.161),(.188,.188),(.302,.165),(.367,.118)],'ffad07',20)
        for a in range(7):
            for side in [-1,1]:
                path=[V((tx,ty,.8+.042*k))+direction(a*tau/7+k*.271*side)*(.158+.034*sin(k*pi/6)) for k in range(7)]
                tube('Pineapple scales',path,.008,'ffd12e',5)
        disc('Ice',tx,ty,1.111,.116,.016,white,16)
        tube('Straw',[(tx+.044,ty,1.078),(tx+.128,ty,1.324),(tx+.239,ty,1.372)],.019,white if vip else gold)
        for i in range(4):
            ball('Pineapple leaves',(tx-.095,ty+i*.032,1.155),(.038,.029,.138),'6fbb1e',(0,-.55-i*.224,.44*i),8,5)
        blossom((tx-.048,ty-.069,1.186),.114)
def upholstery():
    part("Bed",(0,0,.68))
    plain=vip or level==3
    # Fabric bands run across the seat and fold down both sides.
    def band(j,k):return fabric if plain or j<3 or j>11 or j%2==0 else cream
    rows=[]
    for y,width,depth in [(-1.299,.558,.04),(-1.277,.622,.1),(-1.218,.667,.144),(-1.051,.67,.151),(-.858,.67,.151),(-.646,.67,.151),(-.45,.67,.151),(-.24,.67,.151),(-.045,.67,.151),(.167,.67,.151),(.36,.67,.151),(.571,.67,.151),(.765,.67,.151),(.94,.669,.15),(1.105,.65,.135),(1.18,.607,.08),(1.21,.561,.036)]:
        rows.append([V((v.x,y,.65-v.y)) for v in ringxy(width,depth,min(.119,depth-.001),5)])
    grid('Mattress',rows,band,cap=True)
    piping('Welt',(0,-.04,.703),1.34,2.518,.128,cream if not vip else 'ffd588',.012)
    if vip and level==3:
        quilt((0,-.202,.795),1.236,1.921,.349,(0,0,0))
    # Angled head cushion and its vertical bands.
    q=Euler((.63,0,0)).to_quaternion()
    center=V((0,1.012,.841))
    rows=[]
    for x,w,h in [(-.657,.264,.051),(-.634,.323,.114),(-.591,.37,.139),(-.48,.385,.144),(-.331,.385,.144),(-.17,.385,.144),(.17,.385,.144),(.331,.385,.144),(.48,.385,.144),(.591,.37,.139),(.634,.323,.114),(.657,.264,.051)]:
        rows.append([center+q@V((x,v.x,v.y)) for v in ringxy(w,h,min(.086,h-.001),4)])
    grid('Backrest',rows,lambda j,k:cream if not plain and j in [3,5,7] else fabric,cap=True)
    part("Pillow",(0,.817,.964))
    if level==1 and not vip:
        p=V((0,.787,1.011));axis=V((0,-.715,.699))
        lathe('Round button pillow',p,[(-.122,.046),(-.102,.25),(-.063,.316),(0,.347),(.064,.329),(.115,.264),(.137,.154),(.105,.067),(.084,.014)],white,36,axis)
        q=Z.rotation_difference(axis)
        tube('Ivory piping',[p+q@(direction(i*tau/40)*.348) for i in range(40)],.012,cream,7,True)
        ball('Tuft button',p+axis*.117,(.055,)*3,'ffe5c2')
    else:
        lathe('Bolster',(0,.785,1.006),[(-.532,.142),(-.505,.196),(-.448,.218),(-.361,.218),(-.293,.218),(-.052,.218),(.052,.218),(.293,.218),(.361,.218),(.448,.218),(.505,.196),(.532,.142)],lambda j,k:cream if j in [3,5,7] else fabric,24,(1,0,0))
def quilt(p,w,h,d,rot,z=0):
    q=Euler(rot).to_quaternion()
    count=48;depth=round(count*h/w)
    def point(x,y,height):return V(p)+q@V((x,y,z+height))
    rows=[]
    for j in range(depth+1):
        row=[]
        for k in range(count+1):
            x=w*(k/count-.5);y=h*(j/depth-.5)
            a=abs(sin(pi*(x-y)/d)*sin(pi*(x+y)/d))
            row.append(point(x,y,.004+.059*a**.51))
        rows.append(row)
    grid('Quilting',rows,fabric if level==3 else cream,False)
    for i in range(-6,7):
        for j in range(-4,5):
            x=j*d*.5;y=i*d*.5
            if (i+j)%2==0 and abs(x)<w*.47 and abs(y)<h*.47:ball('Gold tack',point(x,y,.023),(.025,)*3,gold,s=8,t=5)

def tassel(p):
    ball('Knot',p,(.041,)*3,gold,s=10,t=6)
    lathe('Tassel',p,[(-.175,.054),(-.161,.067),(-.094,.052),(-.045,.034),(-.022,.015)],gilt,12)
    rope('Ribbon',V(p)-Z*.06,.038,.009,gold,12)
def parasol():
    oy=1.82 if level==1 else 1.933
    part('Shade',(0,oy,0))
    apex=2.836 if level==1 else 3.015
    rod('Pole',(0,oy,0),(0,oy,apex),.061,gilt if vip else teak,n=18)
    def roundCanopy(R,h,H,count,fringe=False):
        for j in range(count):
            tint=fabric if j%2==0 else cream
            rows=[]
            for k in range(12):
                v=min(1,(k+.01)/9)
                row=[]
                for l in range(11):
                    u=l/10
                    a=-pi/2+tau*(j+u-.5)/count
                    curve=sqrt(max(0,1-(2*u-1)**2))
                    radius=R*(v+.016*v*curve-.009*max(0,k-10))
                    z=h-H*(1-sqrt(1-.884*v*v))+.036*curve*v
                    if k>=10:z-=.064
                    if k==11:z-=.144 if fringe else .028+.178*curve
                    row.append(V((0,oy,z))+direction(a)*radius)
                rows.append(row)
            grid('Parasol fabric',rows,tint,False,invert=True)
            if not fringe:
                tube('Rolled hem',rows[-1],.016,gold if vip else cream,6)
                if vip:
                    tube('Rib',[r[0] for r in rows],.016,gold,6)
                    tassel(rows[-1][0])
            else:
                for l in range(0,10):
                    p=rows[-1][l]
                    rod('Cotton fringe',p-Z*.037,p+Z*.145,.032,cream,n=6)
        if fringe:rope('Gold braid',(0,oy,h-H*.66-.026),R*1.008,.033,gold,64)
    if level==1:roundCanopy(1.355,apex,.696,10 if vip else 12)
    elif vip:
        roundCanopy(1.412,apex-.204,.623,12,True)
        roundCanopy(.734,apex+.078,.33,10,True)
        apex+=.078
    else:
        # One continuous strip per wedge: carry the roof seams through the fascia.
        for side in range(4):
            q=Quaternion(Z,side*pi/2)
            for j in range(3):
                rows=[]
                for v,drop in [(.001,0),(.47,0),(.93,0),(.993,.015),(1,.054),(1,.289),(.991,.314)]:
                    row=[]
                    for u in range(5):
                        x=((j+u/4)/3*2-1)
                        p=q@V((1.343*x*v,-1.343*v,0))
                        p+=V((0,oy,apex-.561*v-drop-.155*p.y+.017*sin(pi*u/4)*v))
                        row.append(p)
                    rows.append(row)
                grid('Continuous square canopy',rows,cream if j==1 else red,False,invert=True)
    disc('Crown collar',0,oy,apex+.026,.168,.085,gold)
    ball('Golden finial',(0,oy,apex+.152),(.127,)*3,gold,s=20,t=12)
def cabana():
    part('Shade')
    start=anchor
    if vip:pearl_roof()
    else:
        for s in [-1,1]:
            for y in [.185,1.39]:
                rod('Cabana post',(1.473*s,y,0),(1.473*s,y,2.08 if lagoon else 2.291),.081,wood,n=16)
                if lagoon:continue
                ball('Finial',(s*1.473,y,2.325),(.096,)*3,gold,s=12,t=8)
                rope('Binding',(s*1.473,y,2.09),.091,.031,cream,16)
        if lagoon:straw()
        else:
            for i in range(-4,5):
                x=i*.322
                c=cream if i%2 else pink
                box('Canvas awning',(x,.942,2.312),(.324,1.783,.093),c,.043,.039,3,(.105,0,0))
                box('Valance',(x,.071,2.078),(.324,.102,.283),c,.047,n=3)
            for o in start.children:
                for point in o.data.vertices:
                    if point.co.z>1.79:point.co.z+=.641
                o.data.update()
    for sign in [-1,1]:
        part('DrapeL' if sign<0 else 'DrapeR')
        def panels(dirty):
            rows=[]
            for j in range(19):
                v=j/18
                row=[]
                gather=abs(v-.535)**1.41
                for k in range(33):
                    u=k/32
                    inner=u if sign<0 else 1-u
                    a=u*4*tau
                    if dirty:
                        a+=v*(1.35 if sign<0 else -1.44)
                        x=sign*(.868 if sign<0 else .919)+(u-.5)*(1.24 if sign<0 else 1.117)+sin(v*pi*1.66)*inner*.081
                        y=.158-.072*cos(a)-v*(.178+.429*inner)
                        t=max(0,min(1,(inner-.34)*2.9))
                        z=(2.31 if lagoon else 2.685)-(2.145 if lagoon else 2.52)*v+(.043+.713*t*t*(3-2*t)+.036*sin(a))*v*v
                    else:
                        x=sign*(1.339-.493*gather*(1-v))+(u-.5)*(.302+gather*(1.476-.568*v))
                        y=.072-(.026+.068*gather)*cos(a)+.117*gather
                        z=(2.31 if lagoon else 2.685)-v*(2.131 if lagoon else 2.506)+.018*sin(a)*v
                    if vip:
                        # Follow the arch at the top and let the hems fall in front of the wider bed.
                        z+=max(0,1-6*v)*(-.017+.267*exp(-((abs(x)-.497)/.391)**2)+.07*exp(-((abs(x)-1.52)/.27)**2))
                        if dirty:
                            # Sweep loose cloth over the curled arms and keep the table clear.
                            y-=(inner*.402+.569*min(1,inner*5))*sin(v*pi*.69)+.139*max(0,1-v*6)
                            z-=.024*v
                        else:
                            x+=sign*(.044*max(0,2*v-1)-.041*max(0,1-2*v))
                            y+=.049*max(0,1-2*v)+.019
                            z-=.023*v
                    row.append((x,y+max(0,1-7*v)*.122,z))
                rows.append(row)
            return rows
        grid('Gathered voile',panels(False),lambda j,k:'ffdfa1' if j==17 else white,False,invert=True,loose=panels(True))
        part('TieL' if sign<0 else 'TieR',(sign*1.34,.105,1.078))
        if vip:
            lathe('Polished cuff',(sign*1.34,.105,1.078),[(-.098,.166),(-.08,.197),(-.04,.209),(.046,.209),(.08,.199),(.095,.168)],gold)
            continue
        for h in (1.02,1.081):rope('Woven cord',(sign*1.34,.105,h),.186,.038,aqua if lagoon else gold,24)
        if lagoon:continue
        tube('Cord',[(sign*1.404,-.068,1.072),(sign*1.353,-.108,.934),(sign*1.29,-.104,.89)],.021,gilt)
        tassel(V((sign*1.29,-.104,.885)))
aqua="16cbc1"
mid="f5aa49"
def circular():
    # Round planked platform, clipped at the rim.
    disc('Underdeck',0,0,.083,1.84,.136,teak,64)
    rope('Bullnose',(0,0,.115),1.811,.052,gold if vip else honey,72)
    for i in range(-7,8):
        rows=[]
        for j in range(9):
            x=(i+(j/8-.5)*.972)*.234
            half=sqrt(1.785**2-x*x)
            rows.append([V((x,y,z)) for y,z in [(-half,.105),(half,.105),(half,.16),(half-.015,.169),(-half+.015,.169),(-half,.16)]])
        grid('Teak boards',rows,(['d78a40','e7994e','df8841'] if vip else ['f8ae56','f5a452','ffb664'])[i%3],cap=True)
def wicker(name,x,y,w,d,z,h,n,layers):
    # Interleave bands around the seat and the matching table.
    for b in range(layers):
        for u in range(n):
            start=(u+.5*(b%2))*tau/n
            rows=[]
            for k in range(5):
                t=start+(.017+k*.241)*tau/n
                poly=[]
                for offset,az in [(-.054,.04),(-.053,.97),(-.008,.994),(.012,.924),(.015,.1),(-.008,.015)]:
                    r=offset+.014*sin(k*pi/4)
                    poly.append(V((x+(w+r)*cos(t),y+(d+r)*sin(t),z+h*(b+az)/layers)))
                rows.append(poly)
            grid(name,rows,['ee9e3f','ffb955','f6aa4d'][(u+b)%3],cap=True)
def oval(p,w,d,z,h,c,r=.59):
    # Superellipse with a round-over at both lips.
    x,y=p
    def sp(a):return math.copysign(abs(a)**r,a)
    def ring(reduction,ht):
        return [V((x+(w-reduction)*sp(cos(i*tau/56)),y+(d-reduction)*sp(sin(i*tau/56)),z+ht)) for i in range(56)]
    grid('Carved plinth',[ring(off,t*h) for off,t in [(.082,0),(.019,.054),(0,.18),(.002,.81),(.018,.95),(.061,1)]],c,cap=True)
def chaise():
    global cx,cy,rx,ry,power
    cx=-.104 if level==2 else -.091
    cy=-.052;rx=.973 if level==2 else 1.192 if lagoon else 1.069
    ry=1.263 if level==2 else 1.264
    power=.98 if lagoon and level==3 else .75
    frame=gold if vip else honey
    def sp(v):return math.copysign(abs(v)**power,v)
    def pos(t,rad,z):
        return V((cx+(rx+rad)*sp(cos(t)),cy+(ry+rad)*sp(sin(t)),z))
    oval((cx,cy),rx-.043,ry-.043,.17,.138,gilt if vip else teak,power)
    oval((cx,cy),rx,ry,.218,.37,wood if not lagoon else teak,power)
    if lagoon:
        # Weave follows the same oval shell.
        for b in range(3):
            for u in range(22):
                rows=[]
                for k in range(6):
                    t=(u+.5*(b%2)+.016+.194*k)*tau/22
                    rows.append([pos(t,r+.012*sin(k*pi/5),.237+.116*(b+f)) for r,f in [(-.025,.06),(-.025,.989),(.018,.986),(.036,.86),(.036,.145),(.018,.015)]])
                grid("Rattan weave",rows,['ed9939','ffb452','f8aa46'][(b+u)%3],cap=True)
    for h,r in [(.235,.029),(.548,.051)]:
        tube("Seat rim",[pos(i*tau/64,0,h) for i in range(64)],r,frame,8,True)
    # Raised continuous horseshoe, softly rolled arm caps.
    def top(t):return .79+.578*((sin(t)+.54)/1.54)**1.34
    arcs=[-.414+(pi+.828)*k/52 for k in range(53)]
    rows=[]
    for t in arcs:
        rows.append([pos(t,r,h) for r,h in [(-.113,.49),(-.112,top(t)),(-.056,top(t)+.052),(.016,top(t)),(.015,.51)]])
    grid('Crescent back',rows,gilt if vip else 'db8230' if lagoon else wood,cap=True)
    if lagoon:
        for b in range(5):
            for u in range(15):
                rows=[]
                for k in range(5):
                    t=-.410+(pi+.820)*(u+.018+.24*k)/15
                    rows.append([pos(t,r,.547+(top(t)-.562)*(b+f)/5) for r,f in [(-.115,.04),(-.127,.22),(-.126,.88),(-.114,.96),(.026,.96),(.037,.82),(.037,.19),(.025,.04)]])
                grid('Woven backrest',rows,[mid,'ffc162','ee9635'][(b+u//2)%3],cap=True)
    edge=[pos(t,-.044,top(t)) for t in arcs]
    tube('Curved arms',edge,.112 if not lagoon else .102,frame,14)
    for side,p in enumerate([edge[0],edge[-1]]):
        ball('Arm end',p,(.111,.113,.11),frame,s=12,t=6)
        if vip:tube('Scroll',[p+V((.091*cos(i*.27)*(1-i/33),-.107,.091*sin(i*.27)*(1-i/33))) for i in range(29)],.016,gilt)
    if lagoon:
        for t in arcs[1:-1:2]:
            p=pos(t,-.044,top(t))
            rod("Cane binding",p-V((-.011*sin(t),.011*cos(t),0)),p+V((-.011*sin(t),.011*cos(t),0)),.108,mid,n=10)
    if vip:
        for s in (-1,1):corner_light(s*1.331,-.967)
def pillow(x,y,z,w,h,angle,leaf=0):
    p=V((x,y,z))
    q=Euler((angle,0,0)).to_quaternion()
    def point(u,v,r):
        return p+q@V((w*u*.5*(1-.072*(1-v*v)),h*v*.5*(1-.10*(1-u*u)),r))
    rows=[]
    for j in range(13):
        v=j/6-1
        row=[]
        for k in range(24):
            u=cos(k*pi/12)
            row.append(point(u,v,.152*math.copysign(abs(sin(pi*k/12))**.59,sin(pi*k/12))*max(.012,1-v*v)**.4))
        rows.append(row)
    grid("Linen pillow",rows,cream,cap=True,invert=True)
    if leaf:
        def decal(a,b):
            u=leaf*(a*.81+b*.52);v=b*.74-a*.57
            return point(u,v,.014+.152*(max(.001,1-u*u)**.295)*max(.012,1-v*v)**.4)
        for s in [-1,1]:
            for b in range(4):
                rows=[]
                for j in range(8):
                    t=j/7
                    a=t*(.66-.05*abs(1-b)-.161*(b==3))
                    midY=-.556+b*.309+.39*t-.066*t*t
                    dy=.147*(1-t**3)**.5+.014
                    rows.append([decal(s*a,midY+dy*v) for v in [-1,0,1]])
                grid("Monstera",rows,'10c7b1',False,invert=s*leaf>0)
        tube('Leaf stem',[decal(0,u/10) for u in range(-8,7)],.012,aqua)
def cushions():
    part('Bed',(cx,cy,.676))
    # Continuous horizontal bands wrap under the cushion.
    rows=[]
    for j in range(37):
        v=(j-18)/18 if level==2 and not lagoon and not vip else sin((j-18)*pi/36)
        y=v*(ry-.141)
        w=(rx-.121)*max(.003,1-abs(v)**(2/power))**(power*.5)
        h=.152*max(.003,1-v**12)**.45
        row=[]
        for k in range(80):
            a=tau*k/80
            x=w*math.copysign(abs(cos(a))**.44,cos(a))
            z=.656-h*math.copysign(abs(sin(a))**.54,sin(a))
            if level==3 and not lagoon and z>.71:
                z+=.028*abs(cos(x*pi/.303))**.69
            row.append(V((cx+x,cy+y,z)))
        rows.append(row)
    grid('Cushion',rows,lambda j,k:cream if level==2 and not vip and not lagoon and j//4%2==1 else fabric,cap=True)
    for z in ([.632,.681] if level==3 and not lagoon else [.658]):
        tube('Piped seam',[r[k]+Z*(z-.656) for r in rows for k in (0,)]+[r[40]+Z*(z-.656) for r in reversed(rows)],.023 if not vip else .014,'ffce66' if vip else cream,7,True)
    if level==3 and not lagoon:
        for i in [-1.5,-.5,.5,1.5]:
            xx=i*.303
            path=[]
            for j in range(28):
                yy=(j/27*2-1)*1.006
                v=yy/(ry-.141)
                width=(rx-.121)*max(.003,1-abs(v)**(2/power))**(power*.5)
                z=.656+.152*max(.003,1-v**12)**.45*(1-(abs(xx)/width)**(2/.44))**.27
                path.append((cx+xx,cy+yy,z+.022))
            tube('Needle seam',path,.010,'ee476c',7)
    part('Pillow',(cx,.8,1))
    if vip:
        box("Velvet pillow",(cx,.756,1.014),(.98,.607,.319),cream,.154,.133,6,(.70,0,0))
        quilt((cx,.756,1.014),.776,.411,.275,(.70,0,0),.158)
    elif level==2:
        pillow(cx,.735,1.02,.96,.705,.814,1 if lagoon else 0)
    else:
        for s in [-1,1]:pillow(cx+s*.375,.748,1.04,.783,.668,.913,s if lagoon else 0)
        if not lagoon:
            lathe('Candy bolster',(cx,.424,.943),[(-.425,.086),(-.402,.152),(-.361,.16),(-.286,.16),(-.227,.16),(-.044,.16),(.044,.16),(.227,.16),(.286,.16),(.361,.16),(.402,.152),(.425,.086)],lambda j,k:cream if j in [3,5,7] else 'fb5066',20,(1,0,0))


def straw():
    if level==2:
        y=1.963
        part("Shade",(0,y,0))
        rod("Bamboo pole",(0,y,0),(0,y,2.75),.074,wood)
        for i in range(3):rope("Lashing",(0,y,1.456+i*.056),.081,.024,aqua,14)
        layers=[(1.493,.734,2.302,2.63,28),(1.051,.32,2.639,3.082,22)]
        crown=3.105
    else:
        y=.965
        layers=[(1.671,1.03,2.293,2.899,31),(1.381,.72,2.568,3.099,30),(1.005,.47,2.822,3.271,23)]
        crown=3.306
    for layer,(end,start,low,high,n) in enumerate(layers):
        # The front of the thatched cabana has a high arch to clear the head.
        def tuft(t,f,u,under=False):
            r=start+(end-start)*f
            wave=sqrt(max(.001,1-u*u))
            r+=f*f*.082*wave
            z=high-(high-low)*f**1.59+wave*.049-.061*f**4*wave
            if level==3:
                z+=.49*max(0,-sin(t))**5*f*f
                z-=.273*(abs(cos(t))**3)*f*f*(layer==0)
            return V((r*cos(t),y+r*sin(t)*(.618 if level==3 else .874),z-(.062 if under else 0)))
        for k in range(n):
            rows=[]
            for j in range(7):
                f=j/6
                arc=[(k+.5*layer+(i/3-1)*.537)*tau/n for i in range(7)]
                rows.append([tuft(t,f,i/3-1) for i,t in enumerate(arc)]+[tuft(arc[i],f,i/3-1,True) for i in [6,3,0]])
            grid('Thatched shingle',rows,['ffc055','f6a236','ffb342','ffbf51','ffac36'][k%5],cap=True,invert=True)
        # Solid inner liner closes small gaps between overlapping shingles.
        grid("Thatch lining",[[tuft(tau*i/64,j/5,0,True)-Z*.018 for i in range(64)] for j in range(6)],'df8526',cap=False,invert=True)
    ball("Crown support",(0,y,crown-.229),(.634,.495,.223),'ed9225')
    for k in range(12):
        rows=[]
        for i in range(11):
            t=i/10;th=k*tau/12+.135*sin(t*pi)
            r=.028+t*((1.043 if level==2 else 1.11) if k%2 else (.928 if level==2 else .974))
            w=.015+.265*sin(t*pi)**.62
            z=crown+.122+.108*sin(t*pi)-(.421 if k%2 else .334)*t*t
            row=[]
            for u in [-1,-.7,-.18,0,.18,.7,1]:
                p=direction(th)*r+direction(th+pi/2)*w*u
                row.append(V((p.x,y+p.y*.863,z-.091*abs(u)*sin(pi*t)**.6)))
            rows.append(row)
        grid('Palm leaf',rows,['85bd14','a3d62a','6aac11','95cf23'][k%4],False,invert=True)
    if level==2:
        disc("Crown ring",0,y,crown+.176,.15,.073,aqua)
        ball("Bamboo cap",(0,y,crown+.25),(.116,)*3,aqua)
def coconut(x,y):
    lathe("Coconut",(x,y,.741),[(0,.119),(.061,.177),(.228,.211),(.31,.173),(.353,.117)],"a4bd19",20)
    disc('Milk',x,y,1.094,.126,.019,cream)
    tube('Bendy straw',[(x+.037,y,1.093),(x+.11,y,1.262),(x+.222,y,1.318)],.021,white)
    blossom((x-.102,y-.067,1.113),.125)


def pearl_frame():
    # Use the same deck outline as the Level 3 walkable area.
    platform()
    piping('Polished deck rim',(0,-.058,.152),3.68,3.113,.224,gold,.039)
    def oval(a,rx,ry,z):
        def curve(t):return math.copysign(abs(t)**.855,t)
        return V((rx*curve(cos(a)),-.058+ry*curve(sin(a)),z))
    rows=[[oval(i*tau/72,rx,ry,z) for i in range(72)] for rx,ry,z in [
        (1.048,1.272,.158),(1.095,1.337,.183),(1.106,1.349,.226),
        (1.106,1.349,.421),(1.146,1.388,.444),(1.147,1.389,.497),
        (1.119,1.361,.526),(1.062,1.314,.532)]]
    grid('Teak oval plinth',rows,lambda j,k:gold if j>=3 or j==0 else ['da8837','d58230','e08f3a'][k//2%3],cap=True)
    tube('Gilded lip',rows[5],.038,gold,10,True)
    # Padded scroll back. Fade the two arm ends into the base at the foot.
    rails=[]
    for i in range(65):
        t=(i/64-.5)*3.83
        u=abs(t)/1.915
        height=1.536-.212*u*u-.354*exp(-((u-.82)/.24)**2)-.372*u**14
        p=oval(t+pi/2,1.111,1.205,0)
        normal=V((-sin(t),cos(t),0))
        profile=[(-.075,.47),(.061,.472),(.088,.517),(.088,height-.092),
                 (.068,height-.036),(.028,height),(-.033,height),(-.076,height-.045),(-.096,height-.111)]
        rails.append([p+normal*x+Z*z for x,z in profile])
    grid('Velvet back and arms',rails,lambda j,k:gold if 3<=k<=6 else 'a42093',cap=True,invert=True)
    for end in (rails[0],rails[-1]):
        ball('Arm cap',end[5]-Z*.05,(.091,.088,.108),gold)
    # Small hibiscus planter clear of the moving drapes.
    x,y=-1.467,-.913
    lathe('Teak planter',(x,y,base),[(0,.172),(.04,.216),(.247,.258),(.292,.235),(.315,.195)],honey)
    for z,r in [(.235,.227),(.383,.254),(.45,.246)]:rope('Planter band',(x,y,z),r,.016,'ffba50',24)
    for i in range(9):
        a=tau*i/9
        ball('Leaf',V((x,y,.51))+direction(a)*.161,(.21,.098,.055),['50981a','7ebb15','aed323'][i%3],(0,-.39-.36*(i%2),a),12,6)
    blossom((x,y-.073,.735),.242)

def pearl_mattress():
    part('Bed',(0,-.058,.666))
    # Geometry follows the diamond stitching, with five deeply recessed buttons.
    def top(x,y):
        u=(x/.57+(y+.232)/.549)*pi
        v=(x/.57-(y+.232)/.549)*pi
        return .736+.135*(abs(sin(u*.5)*sin(v*.5))**.51)-.035*exp(-5*(2-cos(u)-cos(v)))
    def edge(a):
        def curve(t):return math.copysign(abs(t)**.855,t)
        return V((1.104*curve(cos(a)),1.331*curve(sin(a)),0))
    # Use concentric contours so the piping follows the entire rounded edge.
    rows=[]
    for r,z in [(.902,.477),(.966,.505),(1,.572),(1.005,.621),(.993,.687),(.965,.736),(.939,.76)]:
        rows.append([V((0,-.058,z))+edge(i*tau/144)*r for i in range(144)])
    tube('Ivory welt',rows[3],.021,cream,7,True)
    for k in range(51):
        r=.922-.921*k/50
        row=[]
        for i in range(144):
            p=edge(i*tau/144)*r
            p.y-=.058
            p.z=.76+(top(p.x,p.y)-.76)*min(1,(.94-r)*8)
            row.append(p)
        rows.append(row)
    grid('Diamond quilt',rows,'b929a6',cap=True)
    for i in [-1,0,1]:
        for j in ([0] if not i else [-1,1]):
            x,y=j*.57,i*.549-.232
            ball('Tuft stud',(x,y,.761),(.057,.057,.053),gold,s=14,t=8)

def pearl_pillows():
    part('Pillow',(0,.8,1))
    for side in [-1,1]:
        center=V((side*.389,.722,1.066))
        q=Euler((.94,side*.056,-side*.065)).to_quaternion()
        def linen(u,v,z):
            return center+q@V((.399*u*(.938+.062*v*v),.325*v*(.915+.085*u*u),z))
        rows=[]
        for j in range(17):
            v=j/8-1
            row=[]
            for k in range(32):
                a=k*pi/16
                u=math.copysign(abs(cos(a))**.66,cos(a))
                h=.162*math.copysign(abs(sin(a))**.63,sin(a))*max(.004,1-v*v)**.40
                row.append(linen(u,v,h))
            rows.append(row)
        grid('Linen pillow',rows,cream,cap=True,invert=True)
        path=[]
        for i in range(4):
            for k in range(12):
                a=k/6-1
                u,v=[(a,-1),(1,a),(-a,1),(-1,-a)][i]
                path.append(linen(u*.995,v*.997,.023))
        tube('Pillow cord',path,.023,gold,7,True)
    lathe('Raspberry bolster',(0,.434,.968),[(-.418,.089),(-.404,.15),(-.367,.17),(-.295,.172),(-.265,.172),(.265,.172),(.295,.172),(.367,.17),(.404,.15),(.418,.089)],lambda j,k:gold if j in [3,5] else 'df2263',28,(1,0,0))

def pearl_roof():
    # Seven convex shell flutes. Front seam is arched to keep the face visible.
    for side in (-1,1):
        x=1.337*side
        rod('Gilt post',(x,.347,.163),(x,.347,2.748),.042,cream,n=16)
        lathe('Post shoe',(side*1.437,.108,.159),[(0,.156),(.031,.189),(.096,.19),(.12,.157)],gold)
    # Join the lower edge to a scalloped Bezier outline with shared gold ribs.
    def arch(x):
        return V((x,.091+.059*abs(x),2.691+.267*exp(-((abs(x)-.497)/.391)**2)+.07*exp(-((abs(x)-1.52)/.27)**2)))
    def outside(k,u):
        if k<3:
            p=outside(6-k,1-u)
            p.x=-p.x
            return p
        a,b,c,d=[
            [(-.396,1.391,3.378),(-.342,1.706,3.736),(.342,1.706,3.736),(.396,1.391,3.378)],
            [(.396,1.391,3.378),(.68,1.665,3.633),(1.097,1.449,3.461),(1.058,1.051,3.265)],
            [(1.058,1.051,3.265),(1.462,1.299,3.285),(1.677,.94,3.132),(1.523,.679,3.072)],
            [(1.523,.679,3.072),(1.925,.821,3.176),(1.868,.151,2.63),arch(1.564)]
        ][k-3]
        p=V(a)*(1-u)**3+V(b)*(3*u*(1-u)**2)+V(c)*(3*u*u*(1-u))+V(d)*u**3
        p.z-=.218*max(0,p.y-.23)
        return p
    rim=[]
    for i in range(7):
        rows=[]
        for j in range(11):
            t=j/10
            row=[]
            for k in range(13):
                u=k/12
                x=((i+u)/7*2-1)
                x=1.564*x*(.18+.82*x*x)
                p=arch(x).lerp(outside(i,u),t)
                p+=V((0,-.035,.104))*sin(pi*t)*sin(pi*u)**.7
                row.append(p)
            rows.append(row)
        grid('Shell flute',rows,'bd2cae' if i%2==0 else cream,False)
        grid('Canopy lining',[[p-Z*.044 for p in row] for row in rows],plum,False,invert=True)
        if i:tube('Gilded rib',[row[0] for row in rows],.037,gold,9)
        rim.extend(rows[-1][:-1])
    rim.append(outside(6,1))
    tube('Scalloped rim',rim,.052,gold,10)
    tube('Arched valance',[arch((i/36-1)*1.564) for i in range(73)],.079,gold,12)
    for side in [-1,1]:ball("Arch end",arch(side*1.564),(.078,)*3,gold)
    shell((0,.016,2.887),.449,gold)
    ball('South Sea pearl',(0,-.093,2.922),(.126,)*3,'fff7ed',s=24,t=16)



groups=collections.defaultdict(dict)
for i,variant in enumerate(['Level1','Level2','Lagoon2','Premium2','Level3','Lagoon3','Premium3']):
    level=int(variant[-1])
    vip=variant.startswith('Premium')
    lagoon=variant.startswith('Lagoon')
    group=bpy.data.collections.new(variant)
    scene.collection.children.link(group)
    root=empty(variant,((i-3)*4.06,0,0))
    base=.164 if level>1 else 0
    fabric=(purple if level==3 else violet) if vip else aqua if lagoon else pink if level==3 else red
    table=(1.113,-.263) if level==1 else (1.337,-.219) if level==2 else (1.307,-.59)
    part('Frame')
    if level==3 and vip:
        table=(1.435,-.867)
        pearl_frame()
        pearl_mattress()
        pearl_pillows()
    elif level==1:
        straight()
        upholstery()
    else:
        if level==2 or lagoon:circular()
        else:platform()
        chaise()
        cushions()
    part('Table',(*table,.744))
    side_table()
    if level==3:cabana()
    elif lagoon:straw()
    else:parasol()

# Stage for the Blender contact sheet. Game mesh export ignores the studio collection.
group=bpy.data.collections.new('Studio | not exported')
scene.collection.children.link(group)
camera=bpy.data.cameras.new('Catalogue')
cam=bpy.data.objects.new('Catalogue',camera)
group.objects.link(cam);scene.camera=cam
camera.type='ORTHO';camera.ortho_scale=28.74
cam.rotation_euler=(radians(50),0,0)
cam.location=V((0,0,1.761))+cam.rotation_euler.to_quaternion()@Z*25
bpy.ops.mesh.primitive_plane_add(size=60,location=(0,0,-.007))
floor=bpy.context.object
floor.name='Sand | preview'
floor.data.materials.append(material('ffd39a'))
for name,pos,power,radius in [('Key',(-6,-8,15),1070,8),('Edge',(5,4,11),721,7)]:
    light=bpy.data.lights.new(name,'AREA');light.energy=power;light.shape='DISK';light.size=radius
    ob=bpy.data.objects.new(name,light);group.objects.link(ob);ob.location=pos
    ob.rotation_euler=(-V(pos)).to_track_quat('-Z','Y').to_euler()
for a in bpy.context.screen.areas:
    if a.type=='VIEW_3D':
        a.spaces.active.region_3d.view_perspective='CAMERA'
        a.spaces.active.overlay.show_overlays=False
        a.spaces.active.shading.color_type='MATERIAL'
        a.spaces.active.shading.show_cavity=True
        a.spaces.active.shading.cavity_type='BOTH'
bpy.ops.object.select_all(action='DESELECT')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'SunnyLoungers.blend'),compress=True)
# Pack the evaluated Blender data by animated assembly, in Unity coordinates.
from mathutils.bvhtree import BVHTree
def pack(v):return struct.pack('<3f',v.x,v.z,v.y)
def byte(x):return max(0,min(255,round(x)))
def label(s):return s.encode('ascii')+b'\0'
def write_model(f,key,parts):
    points=[];faces=[]
    for objects in parts.values():
        for o,cols in objects:
            m=o.data;n=len(points)
            points.extend(v.co+o.parent.location for v in m.vertices)
            faces.extend(tuple(n+j for j in t.vertices) for t in m.loop_triangles)
    tree=BVHTree.FromPolygons(points,faces,all_triangles=True)
    rays=[V((cos(k*2.4)*sqrt((k+.5)/16),sin(k*2.4)*sqrt((k+.5)/16),sqrt(1-(k+.5)/16))) for k in range(16)]
    print(key,len(points),len(faces),flush=True)
    f.write(label(key));f.write(struct.pack('<I',len(parts)))
    for name,objects in parts.items():
        data=bytearray();indices=[];total=0
        shape=name.startswith('Drape')
        f.write(label(name));f.write(pack(objects[0][0].parent.location))
        for o,cols in objects:
            mesh=o.data;unique={}
            for tri in mesh.loop_triangles:
                color=cols[tri.material_index]
                rgb=bytes.fromhex(color)
                finish=2 if color in [gold,gilt] else 3 if 'Teak' in o.name else 1 if color in (wood,teak,honey) else 0
                for i in reversed(tri.vertices):
                    uid=(i,color)
                    if uid not in unique:
                        unique[uid]=total;total+=1
                        v=mesh.vertices[i];p=v.co;normal=v.normal.normalized()
                        pos=o.parent.location+p+normal*.006
                        ao=1.
                        if not shape and not o.name.startswith(('Linen pillow','Monstera','Needle seam')) and '--fast' not in sys.argv:
                            q=Z.rotation_difference(normal)
                            for ray in rays:
                                hit,_,_,d=tree.ray_cast(pos,q@ray,.48)
                                if hit is not None:ao-=.024*(1-d/.48)
                        data.extend(pack(p)+pack(normal))
                        data.extend(bytes([byte(c*ao) for c in rgb]+[finish]))
                        if shape:data.extend(pack(mesh.shape_keys.key_blocks['Loose'].data[i].co-p))
                    indices.append(unique[uid])
        f.write(struct.pack('<ii?',total,len(indices),shape));f.write(data)
        f.write(struct.pack('<%di'%len(indices),*indices))
with open(out/'SunnyLoungers.meshdata','wb') as f:
    f.write(b'SUN2'+bytes([len(groups)]))
    for key,parts in groups.items():write_model(f,key,parts)
if '--render' in sys.argv:
    if '--fast' in sys.argv:
        scene.render.resolution_percentage=66
        scene.cycles.samples=4
    scene.render.filepath=str(out/'Catalogue.png')
    bpy.ops.render.render(write_still=True)

