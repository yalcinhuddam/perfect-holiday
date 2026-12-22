"""My Perfect Holiday | Seven beach bars. Run Blender 5 --background --factory-startup --python build.py -- --render in a fresh folder. Each service prop has its own pivot. Export SunnyBars.sunbeds to Assets/Holiday/Resources."""
import bpy, math, struct, os, sys, collections
from math import sin,cos,pi,tau,sqrt,radians,exp
from mathutils import Vector as V, Quaternion, Euler
from pathlib import Path
from functools import lru_cache
out=Path(__file__).resolve().parent
if not bpy.app.background or bpy.data.filepath or (out/"SunnyBars.blend").exists():
    raise RuntimeError("Copy this generator to an empty directory and run Blender --background --factory-startup --python build.py")
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.view_settings.view_transform='Standard'
scene.render.engine='CYCLES'
scene.cycles.samples=14
scene.cycles.use_denoising=True
scene.render.resolution_x=2996
scene.render.resolution_y=595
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
        c=(['c47a37','d48742','da8c46'] if vip else ['f4ac60','fbb66a','f4a45c'])[k%3]
        box('Teak plank',(x,-.058,.144),(.276,length,.041),c,.096 if abs(k)==6 else .016,.011,3)

aqua="11cdc3"
def tassel(p):
    ball('Knot',p,(.041,)*3,gold,s=10,t=6)
    lathe('Tassel',p,[(-.175,.054),(-.161,.067),(-.094,.052),(-.045,.034),(-.022,.015)],gilt,12)
    rope('Ribbon',V(p)-Z*.06,.038,.009,gold,12)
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
def straw():
    if level==2:
        y=1.085



        layers=[(1.493,.734,2.302,2.63,28),(1.051,.32,2.639,3.082,22)]
        crown=3.105
    else:
        y=1.085
        layers=[(1.671,1.03,2.364,2.799,31),(1.381,.72,2.65,3.099,30),(1.005,.47,2.953,3.271,23)]
        crown=3.306
    for layer,(end,start,low,high,n) in enumerate(layers):
        # The front of the thatched cabana has a high arch to clear the head.
        def tuft(t,f,u,under=False):
            r=start+(end-start)*f
            wave=sqrt(max(.001,1-u*u))
            r+=f*f*.082*wave
            z=high-(high-low)*f**1.59+wave*.049-.061*f**4*wave
            if level==3:
                z+=.28*max(0,-sin(t))**5*f*f
                z-=.135*(abs(cos(t))**3)*f*f*(layer==0)
            return V((r*cos(t)*(1.095 if level==3 else 1.11),y+r*sin(t)*.48,z+(1.115 if level==2 else .923)-(.062 if under else 0)))
        for k in range(n):
            rows=[]
            for j in range(7):
                f=j/6
                arc=[(k+.5*layer+(i/3-1)*.537)*tau/n for i in range(7)]
                rows.append([tuft(t,f,i/3-1) for i,t in enumerate(arc)]+[tuft(arc[i],f,i/3-1,True) for i in [6,3,0]])
            grid('Thatched shingle',rows,['ffc055','f6a236','ffb342','ffbf51','ffac36'][k%5],cap=True,invert=True)
        # Solid inner liner closes small gaps between overlapping shingles.
        grid("Thatch lining",[[tuft(tau*i/64,j/5,0,True)-Z*.018 for i in range(64)] for j in range(6)],'df8526',cap=False,invert=True)
    crown+=1.115 if level==2 else .923
    ball("Crown support",(0,y,crown-.229),(.634,.495,.223),'ed9225')
    for k in range(12):
        rows=[]
        for i in range(11):
            t=i/10;th=k*tau/12+.135*sin(t*pi)
            r=.028+t*((1.043 if level==2 else 1.27) if k%2 else (.928 if level==2 else .974))
            w=.015+.265*sin(t*pi)**.62
            z=crown+.122+.108*sin(t*pi)-(.421 if k%2 else .334)*t*t
            row=[]
            for u in [-1,-.7,-.18,0,.18,.7,1]:
                p=direction(th)*r+direction(th+pi/2)*w*u
                row.append(V((p.x,y+p.y*.73,z-.091*abs(u)*sin(pi*t)**.6)))
            rows.append(row)
        grid('Palm leaf',rows,['85bd14','a3d62a','6aac11','95cf23'][k%4],False,invert=True)
    if level==2:
        disc("Crown ring",0,y,crown+.176,.15,.073,aqua)
        ball("Bamboo cap",(0,y,crown+.25),(.116,)*3,aqua)
berry='d21984'
jam='af0c63'
melon='ff5375'
orange='ff8b00'
canary='ffbe06'
def lime(y,z,r):
    for s in [-1,1]:
        ball('Orange leaf',(s*r*1.39,y+.057,z+.07),(r*.825,.074,r*.31),'80bd11',(0,-s*.4,0),12,6)
    rod('Rind',(0,y+.119,z),(0,y,z),r,orange,n=36)
    rod('Pith',(0,y+.02,z),(0,y-.018,z),r*.914,cream,n=36)
    for j in range(8):
        a=j*pi/4
        rows=[]
        for k in range(6):
            ang=a+(k/5-.5)*.69
            rows.append([V((cos(ang)*r*u,y+v,z+sin(ang)*r*u)) for u,v in [(.124,-.009),(.163,-.038),(.725,-.043),(.79,-.031),(.827,-.01)]])
        grid('Orange segment',rows,'ff9b05' if j%2 else canary,False)
    ball("Core",(0,y-.031,z),(.12*r,.019,.12*r),cream,s=10,t=5)
def pineapple(x,y,z,r):
    ball('Pineapple',(x,y,z),(.76*r,.72*r,r),'ffb409',s=12,t=7)
    for j in range(3):
        for k in range(7):
            a=(k+j*.5)*tau/7
            ball('Rind',V((x,y,z+(j-1)*r*.489))+direction(a)*r*(.69-.074*abs(j-1)),(.167*r,.283*r,.312*r),'ffc223' if j==1 else 'ffb10b',(.48,0,a),6,4)
    for k in range(7):
        a=k*tau/7
        ball('Spiked leaf',V((x,y,z+r*1.153))+direction(a)*r*.37,(.22*r,.22*r,r*(.64 if k%2 else .526)),'68ac07' if k%2 else '97ce08',(0,.48 if k%2 else .935,a),8,4)
def stool(x,y):
    z=base
    if lagoon:
        for k in range(4):
            a=(k+.5)*tau/4
            rod('Stool leg',V((x,y,z))+direction(a)*.256,V((x,y,.648))+direction(a)*.217,.059,honey,n=10)
        rope('Footrest',(x,y,.369),.243,.033,wood,18)
        for k in range(4):
            a=(k+.5)*tau/4
            p=V((x,y,.39))+direction(a)*.238
            disc('Binding',p.x,p.y,p.z,.067,.058,aqua,10)
    else:
        disc('Pedestal',x,y,z+.044,.279,.085,gold if vip else cream)
        disc('Stem',x,y,.411,.083,.633,gilt if vip else wood,14)
        if vip:rope('Footrest',(x,y,.32),.175,.021,gold,18)
    tint=berry if vip else aqua if lagoon or level==1 else melon if level==3 else red
    lathe('Seat rim',(x,y,0),[(.544,.235),(.566,.295),(.616,.324),(.705,.324),(.72,.306)],gold if vip else honey if lagoon else cream)
    lathe('Cushion',(x,y,0),[(.66,.271),(.68,.31),(.72,.32),(.802,.32),(.84,.295),(.853,.256),(.862,.03)],tint)
    if level==3 and vip:
        for ang in [-pi/4,pi/4]:
            for u in [-.095,.095]:
                v=direction(ang+pi/2)*u+V((x,y,.858))
                tube('Quilting',[v+direction(ang)*t-Z*.022*(t/.262)**2 for t in [-.262,-.19,0,.19,.262]],.006,jam,5)
def bar():
    if level>1:
        if level==2 or lagoon:circular()
        else:platform()
    box('Step',(0,.884,(base+.45)*.5),(1.87,.76,.45-base),wood,.043)
    w=1.493 if level==3 else 1.548
    if level==1:
        box('Core',(0,0,.585),(3.05,.96,1.166),teak,.13)
        for k in range(-6,7):
            box('Teak slat',(k*.231,-.492,.584),(.23,.107,1.148),['ee9b41','e88f2d','f9a642'][k%3],.044,n=2)
    else:
        tint=jam if vip else teak if lagoon or level==2 else melon
        box('Barrel',(0,0,.666),(w*2-.065,1.08,1.02),tint,.445,.044,8)
        for z in [.225,1.123]:
            box('Railing',(0,0,z),(w*2+.027,1.164,.118),gold if vip else honey if lagoon or level==2 else cream,.475,.042,7)
        if lagoon:
            # Weave a rounded, wide bamboo counter below the turquoise worktop.
            for j in range(7):
                for k in range(-5,6):
                    x=.242*k+.059*(-1)**j
                    y=-.544+max(0,abs(x)-1.06)**2
                    box('Reed' if level==2 else 'Tile',(x,y,.343+j*.112),(.234,.078,.108),
                        (['ffb33e','fc9e29','ffbf59'] if level==2 else ['14c7bc','029b9e','0fbbb2'])[(j+k)%3],.016,n=2,rot=(0,0,x*.167 if abs(k)==5 else 0))
            for side in [-1,1]:
                for k in range(3):
                    a=(k+.38)*.42
                    x=side*(w-.461+.452*sin(a))
                    y=-.091-.456*cos(a)
                    for row in range(7):
                        box('Corner binding',(x,y,.343+row*.112),(.194,.05,.108), ('fbb240' if row%2 else honey) if level==2 else ('12bbb6' if row%2 else '009ca0'),.017,n=1,rot=(0,0,side*a))
            if level==3:
                pineapple(0,-.658,.656,.274)
                for s in [-1,1]:plant(s*1.42,-.791)
            else:
                for j in range(3):
                    for side in [-1,1]:
                        ball('Monstera lobes',(side*(.146-j*.022),-.61,.578+j*.128),(.174-j*.017,.038,.079),'29af53',(0,-side*(.25+.16*j),0),10,5)
                rod('Stem',(-.04,-.644,.376),(.05,-.644,.918),.019,'158745')
        else:
            for k in range(-6,7):
                x=.205*k
                y=-.547+max(0,abs(x)-1.02)**2
                box('Fluting',(x,y,.667),(.202,.064,.803),berry if vip else wood if level==2 else melon,.024,n=2,rot=(0,0,x*.22 if abs(k)==6 else 0))
                if vip and level==3:rod('Gold inlay',(x,y-.04,.26),(x,y-.04,1.09),.019,gold,n=8)
            if vip:
                if level==2:
                    for x in [-1.269,1.269]:
                        corner_light(x,-.666)
                        rod('Hanger',(x,-.666,.68),(x,-.666,1.097),.024,gold)
                else:shell((0,-.682,.378),.717,gold)
            else:
                rows=[]
                for i in range(33):
                    x=(i-16)/14.8
                    z=.485+.421*(abs(x)**(.84 if level==3 else 2))
                    rows.append([V((x,y,h)) for y,h in [(-.565,1.12),(-.599,1.08),(-.6,z),(-.557,z)]])
                grid('Curved faceplate',rows,cream,cap=True)
                tube('Gold welt',[row[2] for row in rows],.025,gold)
                lime(-.699,.819,.301)
    box('Worktop',(0,0,1.204),(3.368 if level<3 else 3.209,1.194,.172),cream,.472,.067,9)
    if level>1:piping('Bar edge',(0,0,1.178),3.36 if level<3 else 3.2,1.197,.47,aqua if lagoon else gold,.038)

def roof():
    pole=1.525 if level==3 and lagoon else 1.597 if level==3 else 1.435
    for s in [-1,1]:
        x=pole*s
        y=.79 if level==3 else .954
        shaft=gold if vip and level==3 else melon if level==3 and not lagoon else honey
        top=(3.473 if level==2 else 3.262) if lagoon else 3.631 if level==1 or (level==3 and not vip) else 3.52 if level==2 else 3.518
        disc('Column',x,y,(base+top)*.5,.096,top-base,shaft,18)
        if level==3 and vip:
            for i in range(10):
                a=tau*i/10
                disc('Flute',x+.088*cos(a),y+.088*sin(a),1.849,.019,3.02,gilt,7)
        if lagoon:
            for z in [.42,1.13,1.84,2.55,3.075]:disc('Bamboo joint',x,y,z,.113,.058,honey,14)
            for k in range(3):rope('Lashing',(x,y,2.868+.052*k),.111,.026,aqua if level==3 else cream,14)
        elif level==3:
            for z in [.238,3.213]:
                disc('Flange',x,y,z,.159,.083,gold,18)
                disc('Column ring',x,y,z+.082,.136,.095,berry if vip else cream,18)
        elif level==2:
            for z in [.2,1.49,3.223]:disc('Post collar',x,y,z,.108,.056,gold,16)
    # Move the leading edge away from Rio's hairline at the 40 degree gameplay pitch.
    part('Roof',(0,0,0))
    if lagoon:
        straw()
        if level==3:
            for s in [-1,1]:blossom((s*.685,.603,4.195),.176)
            blossom((0,.338,4.109),.2)
        return
    if level==1 or level==3 and not vip:
        w=3.382 if level==1 else 3.623
        count=7 if level==1 else 11
        for j in range(count):
            x=w*((j+.5)/count-.5)
            c=cream if j%2 else canary if level==1 else melon
            box('Stripe',(x,.974,3.695),(w/count+.006,1.473,.127),c,.022,n=2,rot=(.246,0,0))
            box('Scallop',(x,.264,3.416),(w/count+.003,.119,.252),c,.027,n=2)
            ball('Valance',(x,.264,3.306),(w/count*.5,.059,.098),c,s=14,t=6,form=.715)
        if level==3:
            rod('Brass crossbar',(-1.805,.175,3.487),(1.805,.175,3.487),.034,gold)
            lime(.09,3.676,.391)
            for s in [-1,1]:
                for y,z in [(.239,3.567),(1.625,3.924)]:
                    ball('Corner finial',(s*1.68,y,z),(.128,)*3,gold)
        return
    if level==2 and not vip:
        for side in range(4):
            q=Quaternion(Z,side*pi/2)
            for j in range(7):
                rows=[]
                for v,d in [(.001,0),(.43,0),(.953,0),(.994,.016),(1,.055),(1,.245),(.995,.284)]:
                    row=[]
                    for k in range(7):
                        u=k/6
                        p=q@V((((j+u)/7*2-1)*v,-v,0))
                        row.append(V((p.x*1.735,1.06+p.y*.837,4.135-v*.619-d+(.029 if d<.05 else -.064)*sin(u*pi)**.48*v)))
                    rows.append(row)
                grid('Striped canvas',rows,red if j%2==0 else cream,False,invert=True)
        h=4.14
    elif level==2:
        for radius,h,drop,count in [(1.718,4.047,.522,12),(.884,4.31,.231,10)]:
            for j in range(count):
                rows=[]
                for k in range(10):
                    r=(k+.004)/9.004
                    rows.append([V((cos(a)*radius*r,1.08+sin(a)*radius*r*.523,h-drop*(1-sqrt(1-.947*r*r))*1.287)) for a in [tau*(j+l/6-.5)/count-pi/2 for l in range(7)]])
                grid('Velvet',rows,berry if j%2==0 else cream,False,invert=True)
                tube('Metal edging',rows[-1],.037,gold)
                for p in rows[-1][:-1]:
                    ball('Fringe',p-Z*.096,(.089 if radius>1 else .057,.057,.141 if radius>1 else .103),cream,s=8,t=4,form=.74)
    else:
        h=4.323
        box('Fascia',(0,1.093,3.51),(3.624,1.738,.244),berry,.164,.038)
        piping('Gold band',(0,1.093,3.612),3.622,1.738,.164,gold,.034)
        for s in [-1,1]:
            for y in [.347,1.85]:ball('Corner sphere',(s*1.68,y,3.779),(.146,)*3,gold)
        for side in range(4):
            q=Quaternion(Z,side*pi/2)
            for j in range(5):
                rows=[]
                for k in range(9):
                    v=(k+.005)/8.005
                    row=[]
                    for l in range(7):
                        p=q@V((((j+l/6)/5*2-1)*v,-v,0))
                        row.append(V((1.769*p.x,1.093+.839*p.y,h-.691*v**1.68+.052*v*sin(pi*l/6))))
                    rows.append(row)
                grid('Royal awning',rows,berry if j%2==0 else cream,False,invert=True)
                tube('Gold rib',[row[0] for row in rows],.019,gold)
        for i in range(7):
            x=(i-3)*.494
            ball('Arc',(x,.239,3.409),(.253,.063,.171),berry,s=16,t=6)
            tube('Binding',[V((x+.253*cos(a),.192,3.406-.171*sin(a))) for a in [pi*k/12 for k in range(13)]],.017,gold)
        for i in range(8):tassel(((i-3.5)*.494,.197,3.363))
        shell((0,.149,3.558),.679,gold)
    disc('Cap',0,1.071,h+.026,.174,.086,gold)
    ball('Finial',(0,1.071,h+.183),(.164,)*3,gold)
def service():
    for s in [-1,1]:
        x=1.077*s
        lathe('Basket',(x,0,1.293),[(0,.205),(.074,.276),(.211,.33)],wood,18)
        for j in range(3):rope('Wicker',(x,0,1.346+.073*j),.264+.033*j,.039,honey if j!=1 else 'ffc057',18)
        if s<0:
            pineapple(x-.105,0,1.632,.193)
            pineapple(x+.141,-.024,1.574,.144)
        else:
            for k in range(6):
                p=V((x,0,1.552 if k!=5 else 1.755))+direction(k*tau/5)*(.164 if k!=5 else 0)
                ball('Fresh fruit',p,(.131,)*3,red if k%2 else canary,s=10,t=6)
    x,y,z=-.51,-.175,1.295
    part('Blender',(x,y,z))
    lathe('Motor',(x,y,z),[(0,.16),(.026,.185),(.194,.185),(.221,.166)],'193960',18)
    lathe('Jug',(x,y,z),[(.211,.119),(.248,.132),(.608,.176),(.634,.15)],'87dbef',18)
    disc('Lid',x,y,z+.661,.195,.088,'00adc9',20)
    ball('Switch',(x,y-.185,z+.111),(.042,.036,.046),gold,s=10,t=6)
    tube('Handle',[(x+.139+.118*sin(k*pi/10),y,z+.423+.117*cos(k*pi/10)) for k in range(11)],.025,cream)
    x,y,z=.423,-.186,1.295
    part('Glass',(x,y,z))
    lathe('Drink',(x,y,z),[(0,.095),(.021,.103),(.359,.151),(.38,.148)],'ff493d',18)
    rope('Rim',(x,y,z+.381),.147,.017,white,20)
    rod('Straw',(x,y,z+.366),(x+.122,y,z+.608),.021,white,n=8)
    ball('Orange slice',(x-.114,y,z+.41),(.093,.032,.091),canary,s=12,t=6)


groups=collections.defaultdict(dict)
for i,variant in enumerate(['Level1','Level2','Lagoon2','Premium2','Level3','Lagoon3','Premium3']):
    level=int(variant[-1])
    vip=variant.startswith('Premium')
    lagoon=variant.startswith('Lagoon')
    group=bpy.data.collections.new(variant)
    scene.collection.children.link(group)
    root=empty(variant,((i-3)*4.10,0,0))
    base=.164 if level>1 else 0
    fabric=(purple if level==3 else violet) if vip else aqua if lagoon else pink if level==3 else red

    part("Counter")
    bar()
    part("Canopy")
    roof()
    anchor.location.y+=.345 if level!=3 or not lagoon else .14
    anchor.location.z+=.015
    part("Stock")
    service()
    for sign in (-1,1):
        part("Stool" if sign<0 else "Seat",(.855*sign,-1.023,base))
        stool(.855*sign,-1.023)
# Stage for the Blender contact sheet. Game mesh export ignores the studio collection.
group=bpy.data.collections.new('Studio | not exported')
scene.collection.children.link(group)
camera=bpy.data.cameras.new('Catalogue')
cam=bpy.data.objects.new('Catalogue',camera)
group.objects.link(cam);scene.camera=cam
camera.type='ORTHO';camera.ortho_scale=29.2
cam.rotation_euler=(radians(68),0,0)
cam.location=V((0,0,2.31))+cam.rotation_euler.to_quaternion()@Z*25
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
bpy.ops.wm.save_as_mainfile(filepath=str(out/'SunnyBars.blend'),compress=True)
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
        assert total<65535
        f.write(struct.pack('<ii?',total,len(indices),shape));f.write(data)
        f.write(struct.pack('<%di'%len(indices),*indices))
with open(out/'SunnyBars.sunbeds','wb') as f:
    f.write(b'SUN2'+bytes([len(groups)]))
    for key,parts in groups.items():write_model(f,key,parts)
if '--render' in sys.argv:
    if '--fast' in sys.argv:
        scene.render.resolution_percentage=66
        scene.cycles.samples=4
    scene.render.filepath=str(out/'Catalogue.png')
    bpy.ops.render.render(write_still=True)

