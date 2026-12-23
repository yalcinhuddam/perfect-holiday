"""My Perfect Holiday | sand rides. Blender --background --factory-startup --python buildRides.py -- --render --replace
Copy BeachRides.sunbeds into Assets/Holiday/Resources.
"""
import bpy, math, struct, os, sys, collections
from math import sin,cos,pi,tau,sqrt,radians,exp
from mathutils import Vector as V, Quaternion, Euler
from pathlib import Path
from functools import lru_cache
out=Path(__file__).resolve().parent
if not bpy.app.background or bpy.data.filepath or ((out/"BeachRides.blend").exists() and "--replace" not in sys.argv):
    raise RuntimeError("Copy this generator to an empty directory and run Blender --background --factory-startup --python buildRides.py")
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.view_settings.view_transform='Standard'
scene.render.engine='CYCLES'
scene.cycles.samples=16
scene.cycles.use_denoising=True
scene.render.resolution_x=1880
scene.render.resolution_y=590
scene.render.resolution_percentage=100
scene.view_settings.exposure=-.62
scene.world=bpy.data.worlds.new('Warm sky')
scene.world.use_nodes=True
bg=scene.world.node_tree.nodes.get("Background")
bg.inputs[0].default_value=(1,.89,.78,1)
bg.inputs[1].default_value=.51
red='ff5144'; coral='ff697e'; pink='fc577d'; cream='fff1d8'; white='fffaf0'
gold='ffb413'; gilt='e48a13'; honey='00878f'; teak='c06b2c'; wood='00a4b0'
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
    bs.inputs['Metallic'].default_value= .44 if metal else .0
    bs.inputs['Roughness'].default_value=.23 if metal else .52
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
ivory='fff0ce';pearl='fff7e7';sea='04bda7';deep='00988e';mango='fc6536'
navy='233e5e';ink='132c44';butter='ffe12b'
groups={}
aqua='04ab9a'; jade='088a7e'; fir='046c6b'; stamp='005860'
foam='fff1d5'; biscuit='ffd694'; paper='fffaf2'; reed='cb782c'
def model(id,x):
    global variant,group,root
    variant=id
    groups[id]={}
    group=bpy.data.collections.new(id)
    scene.collection.children.link(group)
    root=empty(id,(x,0,0))
    part('Structure')
# +Y is the direction of travel. Dimensions in metres, axles parented at their centres.
tile='02afa9';turq='08c9bd';ice='94fbef';marine='096475';rubber='273146';dash='131a2d';silver='b8d7de'
sun='ffb40b';sunset='ff7e09';pink='ff4a91';rose='ed2971';blush='ff96c0';milk='fff7dc'
def tires(x,y,r,width,skin,hub):
    for side in (-1,1):
        for fore in (-1,1):
            rod('axle',(0,y*fore,r),(x*side,y*fore,r),.22*r,marine)
    for i,(side,fore) in enumerate([(-1,1),(1,1),(-1,-1),(1,-1)]):
        p=V((side*x,fore*y,r))
        part('Wheel'+str(i),p)
        axis=V((side,0,0))
        lathe('Balloon tire',p,[(a*width,b*r) for a,b in [(-.49,.65),(-.46,.83),(-.3,.96),(0,1),(.33,.96),(.48,.8),(.49,.62)]],skin,32,axis)
        for j in range(12):
            a=tau*j/12
            q=Euler((a,0,.22*side)).to_quaternion()
            center=p+V((0,-sin(a),cos(a)))*r*.984
            grid('Tread',[[center+q@V((k*width*wx,l*r*.09,r*h)) for k,l in [(1,1),(-1,1),(-1,-1),(1,-1)]] for wx,h in [(.38,-.061),(.282,.04),(.22,.045)]],skin,cap=True)
        for a,b,d,c in [(.455,.54,.61,marine if skin!=rubber else dash),(.52,.61,.48,hub),(.58,.635,.285,sunset if hub==sun else sun)]:
            rod('Rim',p+axis*a*width,p+axis*b*width,d*r,c,n=20)
        ball('Valve',p+axis*width*.64,(r*.035,r*.065,r*.065),milk,s=8,t=5)
def board(fly):
    length=2.05 if fly else 1.52
    top=.305 if fly else .37
    def h(y):
        u=y*2/length
        return top+(.144 if fly else .051)*max(0,u)**5+.029*min(0,u)**6
    # continuously curved deck, two pinstripes on the cruiser, raised orange rail on the jet
    def outline(u):
        if fly:return .434*(1-.18*u)*sqrt(max(.00001,1-abs(u)**(1.72 if u>=0 else 6)))*(.94-.32*max(0,u)**2)
        return .342*sqrt(max(.0001,1-u**4))*(1-.06*u)
    rows=[]
    for j in range(49):
        u=sin((j/48-.5)*(pi-.003));y=u*length/2;w=outline(u)
        # inner stripes keep a constant beam
        xy=[(w*sin(k*pi/32),y) for k in range(-16,17)]
        rows.append([(x,y,h(y)) for x,y in xy])
    def paint(j,k):
        x=abs(rows[j][k][0]+rows[j][k+1][0])*.5
        return tile if fly else (red if x<.115 or x>.21 else milk)
    if not fly:
        for row in rows:
            w=row[-1][0]
            for i in range(33):
                d=i-16
                row[i]=(math.copysign(min(w*i0/16,.115*i0/6) if (i0:=abs(d))<=6 else min(w*i0/16,.115+(.095*(i0-6)/5) if i0<=11 else .21+(max(0,w-.21)*(i0-11)/5)),d),*row[i][1:])
        def paint(j,k):
            return red if k<5 or 10<=k<22 or k>=27 else milk
    grid('Deck',rows,paint,wrap=False)
    edge=[a[-1] for a in rows]+[a[0] for a in reversed(rows)]
    grid('Rails',[[(x*k,y*k,z-t) for x,y,z in edge] for k,t in [(.965,.107),(1.018,.09),(1.045,.052),(1.04,.024),(1,0)]],
      lambda j,k:([sunset,sunset,sunset,milk] if fly else ['b05b20','e98928','ffd06a',milk])[j],cap=False)
    surface('Keel',[(x*.965,y*.965,z-.107) for x,y,z in edge],[tuple(reversed(range(len(edge))))],marine if fly else 'dd8831')
    def stripe(path,c,widthheight):
        rows=[]
        for i in range(len(path)-1):
            a,b,d,e=[V(path[max(0,min(j,len(path)-1))]) for j in range(i-1,i+3)]
            for k in range(8):
                t=k/8
                x,y,w=(2*b+(d-a)*t+(2*a-5*b+4*d-e)*t*t+(3*b-3*d+e-a)*t*t*t)*.5
                w=max(.0003,w)
                rows.append([(x-w,y,h(y)+widthheight),(x+w,y,h(y)+widthheight)])
        grid('Inlay',rows,c,wrap=False)
    if fly:
        stripe([(-.266,-.596,.002),(-.113,-.48,.069),(.018,-.3,.096),(.076,-.13,.099),(.064,.02,.091),(-.012,.165,.077),(-.127,.253,.034),(-.205,.27,.003)],milk,.007)
        stripe([(-.10,.067,.001),(-.103,.175,.063),(-.058,.267,.09),(.021,.325,.087),(.132,.354,.001)],milk,.012)
        stripe([(.109,-.383,.002),(.159,-.295,.026),(.193,-.2,.034),(.208,-.08,.022),(.192,.062,.002)],milk,.005)
    else:
        # palm on a cream painted nose medallion
        ball('Medallion',(0,.485,h(.485)+.002),(.152,.164,.007),milk,(.056,0,0),s=30)
        def pt(x,y):return (x,.49+y,h(.49+y)+.014)
        tube('Palm trunk',[pt(-.022,-.12),pt(-.012,-.05),pt(.016,.035)],.014,tile)
        for i in range(5):
            a=(i-2)*1.035
            tube('Palm leaf',[pt(.016+sin(a)*.10*j/6,.035+cos(a)*.083*j/6-.043*(j/6)**2) for j in range(7)],.017,tile)
model('Skate',-3.55)
board(False)
for k in (-1,1):box('Truck',(0,.46*k,.224),(.24,.18,.115),marine,.03)
tires(.326,.46,.166,.215,tile,sun)

model('Flamingo',-1.31)
lathe('Pedestal',(0,0,0),[(.231,.498),(.242,.555),(.291,.58),(.333,.57),(.351,.53)],tile,44)
disc('Foot mat',0,0,.354,.493,.016,marine,36)
for j in (-1,1):rod('Support',(j*.5,0,.31),(j*.5,0,.85),.075,deep)
def float_ring():
    rows=[]
    for j in range(17):
        a=tau*j/16
        rows.append([(cos(tau*k/56)*(.581+.216*cos(a)),sin(tau*k/56)*(.637+.238*cos(a)),.903+.246*sin(a)) for k in range(56)])
    grid('Inflatable tube',rows,pink)
    tube('Vinyl seam',[(.796*cos(tau*k/56),.874*sin(tau*k/56),.903) for k in range(56)],.008,rose,closed=True)
float_ring()
tube('Neck',[(0,y,z) for y,z in [(.625,.93),(.669,1.09),(.673,1.21),(.628,1.345),(.598,1.45),(.61,1.553),(.65,1.63),(.71,1.69),(.81,1.73)]],.139,pink,24)
ball('Head',(0,.822,1.688),(.224,.249,.227),pink,s=28,t=16)
for k in (-1,1):
    tube('Smile',[(k*(.217-.010*cos(i*pi/10)),.864+.057*cos(i*pi/10),1.7+.038*sin(i*pi/10)) for i in range(11)],.014,dash)
    ball('Cheek',(k*.211,.824,1.62),(.011,.061,.031),blush)
    ball('Cream wing',(k*.752,0,.911),(.105,.337,.128),milk,(.28,0,0),s=20)
    ball('Pink wing',(k*.773,.043,.965),(.095,.307,.126),'ff77a8',(.32,0,0),s=20)
for j in range(-1,2):
    ball('Plume',(j*.092,-.699,1.211-abs(j)*.054),(.119,.115,.228),pink, (.45,.45*j,0))
grid('Curved beak',[[ (r*cos(tau*k/24),y,z-r*sin(tau*k/24)) for k in range(24)] for y,z,r in [(.949,1.68,.14),(1.038,1.66,.143),(1.102,1.612,.128),(1.152,1.55,.105),(1.187,1.49,.069),(1.199,1.433,.008)]],lambda j,k:milk if j<2 else dash,cap=True)
tires(.381,.384,.153,.157,rubber,sun)
model('Surf',1.29)
board(True)
for j in (-1,1):
    lathe('Jet pod',(j*.205,-.731,.153),[(-.292,.088),(-.267,.117),(-.212,.13),(.195,.128),(.292,.082),(.33,.022)],sun,28,(0,1,0))
    rod('Nozzle',(j*.205,-1.04,.153),(j*.205,-1.006,.153),.098,marine,n=24)
    rod('Light',(j*.205,-1.048,.153),(j*.205,-1.032,.153),.075,ice,n=24)
    rod('Belt',(j*.205,-.907,.153),(j*.205,-.881,.153),.133,sunset,n=24)
    part('Jet'+str((j+1)//2),(j*.205,-1.045,.153))
    lathe('Foam',(j*.205,-1.045,.153),[(-.005,.07),(.086,.064),(.28,.031),(.41,.001)],lambda l,k:milk if l<1 else ice,16,(0,-1,0))
    part('Mount'+str((j+1)//2))
    box('Pylon',(j*.205,-.707,.205),(.115,.325,.108),marine,.025)

model('Cooler',3.65)
box('Chassis',(0,0,.25),(.65,1.32,.163),marine,.073)
box('Insulated body',(0,0,.521),(.759,1.437,.595),sun,.113)
box('Seal',(0,0,.759),(.78,1.466,.07),sunset,.08,.018)
box('Lid',(0,0,.837),(.796,1.487,.154),'fff5df',.086,.05)
box('Seat panel',(0,0,.911),(.674,1.294,.019),milk,.067)
for j in (-1,1):
    box('Clasp',(j*.391,-.292,.757),(.068,.168,.133),tile,.031)
    box('Step',(j*.475,.23,.367),(.238,.39,.069),tile,.034)
    box('Rubber grip',(j*.486,.23,.403),(.202,.317,.023),marine,.021)
    rod('Lamp rim',(j*.233,-.708,.507),(j*.233,-.756,.507),.068,marine)
    rod('Lamp',(j*.233,-.742,.507),(j*.233,-.777,.507),.057,red)
    for k in range(6):
        a=k*pi/3
        def p(d,b):return (j*.384,.018+d*sin(a)+b*cos(a),.589+d*cos(a)-b*sin(a))
        rod('Snow',p(0,0),p(.111,0),.0115,deep,n=8)
        for side in (-1,1):rod('Snow',p(.071,0),p(.045,side*.032),.01,deep,n=7)
    for i in range(4):
        rod('Vent',(j*.387,.216+.037*i,.49),(j*.387,.216+.037*i,.59),.01,sunset,n=7)
for k in range(7):
    x=-.346+.099*k
    rod('Towel stripe',(x,-.563,1.019),(x+.102,-.563,1.019),.119,turq if k%2==0 else milk,n=24)
for j in (-1,1):
    tube('Swirl',[(j*.352,-.563+.094*(1-k/28)*cos(k*.418),1.019+.094*(1-k/28)*sin(k*.418)) for k in range(28)],.013,milk)
    tube('Towel strap',[(j*.206,-.563+.122*cos(k*pi/16),1.019+.122*sin(k*pi/16)) for k in range(32)],.016,'b76a25',closed=True)
part('Steering',(0,.507,.909))
rod('Post',(0,.507,.884),(0,.507,1.433),.038,silver,n=20)
rod('Lock',(0,.507,.887),(0,.507,1.012),.059,marine)
rod('Handlebar',(-.402,.507,1.416),(.402,.507,1.416),.036,'b2c5cc',n=24)
for j in (-1,1):
    rod('Grip',(j*.194,.507,1.416),(j*.415,.507,1.416),.056,red,n=24)
    rod('Cap',(j*.388,.507,1.416),(j*.431,.507,1.416),.062,'db2a15',n=24)
part('Transmission')
tires(.436,.526,.213,.186,rubber,sunset)
# Studio turntables and per-model alpha UI renders.
group=bpy.data.collections.new('Studio')
scene.collection.children.link(group)
for ob in [bpy.data.objects[x] for x in groups]:ob.rotation_euler.z=radians(135 if ob.name=="Flamingo" else -38)

camera=bpy.data.cameras.new('Catalogue')
cam=bpy.data.objects.new('Catalogue',camera)
group.objects.link(cam);scene.camera=cam
camera.type='ORTHO';camera.ortho_scale=9.9
cam.rotation_euler=(radians(57),0,0)
cam.location=V((0,0,.736))+cam.rotation_euler.to_quaternion()@Z*25
bpy.ops.mesh.primitive_plane_add(size=60,location=(0,0,-.007))
floor=bpy.context.object
floor.name='Sand | preview'
floor.data.materials.append(material('ffcf91'))
for name,pos,power,radius in [('Key',(-6,-8,15),1490,7),('Softbox',(1,-4,2.8),80,2.3),('Edge',(5,4,11),1260,5)]:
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
bpy.ops.wm.save_as_mainfile(filepath=str(out/'BeachRides.blend'),compress=True)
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
        shape=False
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
                        if name=='Structure' and p.z<.7 and '--fast' not in sys.argv:
                            q=Z.rotation_difference(normal)
                            for ray in rays:
                                hit,_,_,d=tree.ray_cast(pos,q@ray,.48)
                                if hit is not None:ao-=.024*(1-d/.48)
                        data.extend(pack(p)+pack(normal))
                        data.extend(bytes([byte(c*ao) for c in rgb]+[finish]))

                    indices.append(unique[uid])
        assert total<65535
        f.write(struct.pack('<ii?',total,len(indices),shape));f.write(data)
        f.write(struct.pack('<%di'%len(indices),*indices))
with open(out/'BeachRides.sunbeds','wb') as f:
    f.write(b'SUN2'+bytes([len(groups)]))
    for key,parts in groups.items():write_model(f,key,parts)

scene.cycles.samples=8 if '--fast' in sys.argv else 32
def render(n):
    scene.render.filepath=str(out/(n+'.png'))
    bpy.ops.render.render(write_still=True)
render('Lineup')
scene.render.film_transparent=True
floor.hide_render=True
scene.render.resolution_x=scene.render.resolution_y=480
for i,key in enumerate(groups):
    ob=bpy.data.objects[key]
    ob.rotation_euler.z=radians(131 if i in (1,3) else -48)
    camera.ortho_scale=[2.04,2.65,2.88,2.51][i]
    cam.location=V((ob.location.x-(.15 if i==2 else 0),0,[.215,.864,.18,.66][i]))+cam.rotation_euler.to_quaternion()@Z*25
    for name in groups:bpy.data.collections[name].hide_render=name!=key
    render('RideCard'+str(i+1))
