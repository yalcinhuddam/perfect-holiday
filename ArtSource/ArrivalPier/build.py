"""My Perfect Holiday | Arrival pier. Blender 5 --background --factory-startup --python build.py -- --render (use --replace to rebuild). Copy ArrivalPier.sunbeds into Assets/Holiday/Resources."""
import bpy, math, struct, os, sys, collections
from math import sin,cos,pi,tau,sqrt,radians,exp
from mathutils import Vector as V, Quaternion, Euler
from pathlib import Path
from functools import lru_cache
out=Path(__file__).resolve().parent
if not bpy.app.background or bpy.data.filepath or ((out/"ArrivalPier.blend").exists() and "--replace" not in sys.argv):
    raise RuntimeError("Copy this generator to an empty directory and run Blender --background --factory-startup --python build.py")
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.view_settings.view_transform='Standard'
scene.render.engine='CYCLES'
scene.cycles.samples=24
scene.cycles.use_denoising=True
scene.render.resolution_x=1600
scene.render.resolution_y=1060
scene.render.resolution_percentage=100
scene.view_settings.exposure=-.69
scene.world=bpy.data.worlds.new('Warm sky')
scene.world.use_nodes=True
bg=scene.world.node_tree.nodes.get("Background")
bg.inputs[0].default_value=(1,.89,.78,1)
bg.inputs[1].default_value=.51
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
    bs.inputs['Metallic'].default_value= .68 if metal else .0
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
def rope(name,p,r,thick,c,n=32):
    tube(name,[V(p)+r*direction(tau*i/n) for i in range(n)],thick,c,8,True)
def piping(name,p,w,d,r,c,thick=.014):
    tube(name,[V(p)+v for v in ringxy(w/2,d/2,r,5)],thick,c,7,True)
variant='Level1'
groups={variant:{}}
group=bpy.data.collections.new('Arrival Pier')
scene.collection.children.link(group)
root=empty(variant,(0,0,0))
aqua='05bda9';teal='009e98';pearl='fff6dd'; navy='193854';dark='984728'
# Coordinates are in metres relative to the centre of the shell plaza.
part("Jetty")
def board(x,y,w,d,c):
    box('Deck board',(x,y,-.047),(w,d-.006,.128),c,.025,.018,1)
planks=['ed9a57','e69550','efa45c','e99652','ef9f5e']
for i in range(16):
    # Four full-width courses carry the starboard apron onto dry sand.
    right=5.55 if i<4 else 1.52
    board((right-1.52)*.5,2.16+(i+.5)*.335,right+1.52,.335,planks[i%5])
box('Apron base',(0,-.22,-.202),(11.28,4.98,.293),teak,.91,.041,8)
for i in range(16):
    y=-2.70+(i+.5)*.31
    w=4.72+sqrt(max(0,.86**2-max(0,abs(y+.22)-1.62)**2))
    # Flush joint with the new boards on the right, rounded ferry edge on the left.
    right=5.55 if i>=14 else w
    board((right-w)*.5,y,right+w,.31,planks[(i*3)%5])
# No raised trim in the through lane. The inner edge resumes at the sand.
for x,start,end in [(-1.5,2.145,7.315),(1.5,3.50,7.315),(5.53,1.62,3.50)]:
    mid=(start+end)*.5
    box('Side rail',(x,mid,-.062),(.161,end-start,.22),cream,.068,.039,2)
    box('Pier girder',(x,mid,-.206),(.179,end-start,.18),wood,.045,n=2)
box('Starboard footing',(3.53,2.79,-.181),(4.02,1.40,.235),teak,.085,.024,2)
box('Shore sill',(3.52,3.48,-.06),(4.07,.096,.16),cream,.034,.02,2)
# End the rubbing strake at the outer starboard edge.
edge=ringxy(5.56,2.42,.80,10)
edge=edge[11:]+edge[:2]
tube('Ivory rubbing strake',[( -1.5,2.2,0)]+[V((0,-.22,-.007))+v for v in edge]+[(5.53,1.68,0)],.09,pearl,9)
piping('Teak fascia',(0,-.22,-.16),11.12,4.84,.80,wood,.094)
for x in (-4.75,-3,-1.35,0,1.35,3,4.75):
    rod('Support',(x,-2.48,-1.07),(x,-2.48,-.12),.157,teak)
# Inlaid shell crest
def crest(x,y,z,size,tilt=0):
    q=Euler((tilt,0,0)).to_quaternion()
    for i in range(-2,3):
        a=i*.512
        p=V((x,y,z))+q@V((.52*sin(a)*size,(.52*cos(a)-.435)*size,.02*size))
        ball('Shell fluting',p,(.198*size,.56*size,.036*size),cream,(q@Euler((0,0,-a)).to_quaternion()).to_euler(),12,6,.8)
    box('Shell hinge',V((x,y,z))+q@V((0,-.53*size,.03*size)),(.53*size,.16*size,.062*size),cream,.074*size,n=2,rot=(tilt,0,0))
disc('Pearl bezel',0,-.35,.019,1.53,.019,cream,72)
disc('Lagoon medallion',0,-.35,.028,1.391,.014,aqua,72)
crest(0,-.35,.036,1.14)
part("Railings")
def post(x,y):
    lathe('Teak post',(x,y,0),[(-.18,.13),(.03,.145),(.103,.145),(.136,.121),(.72,.121),(.745,.11)],wood,12)
    disc('Ivory cap',x,y,.77,.13,.105,pearl,14)
    for h in [.164,.54,.594]:rope('Wrap',(x,y,h),.124,.028,cream,12)
def rail(ps):
    for x,y in ps:post(x,y)
    for a,b in zip(ps,ps[1:]):
        tube('Hawser',[(a[0]+(b[0]-a[0])*t/10,a[1]+(b[1]-a[1])*t/10,.562-.16*sin(pi*t/10)) for t in range(11)],.054,cream,7)
def buoy(x,y,angle=0):
    q=Euler((1.12,0,angle)).to_quaternion()
    def point(a):return V((x,y,.493))+q@direction(a)*.373
    for i in range(8):
        l=i//2*pi/2+(0 if i%2==0 else 1.11)
        h=(i//2+1)*pi/2 if i%2 else l+1.11
        tube('Lifebuoy',[point(l-.012+(h-l+.024)*j/7) for j in range(8)],.123,pearl if i%2 else red,10)
rail([(-5.43,-1.16),(-4.98,-2.26),(-3.41,-2.46),(-1.74,-2.46),(0,-2.46),(1.74,-2.46),(3.41,-2.46),(4.98,-2.26),(5.43,-1.16),(5.43,.48),(5.43,1.49),(5.43,2.54)])
# Keep the ferry side protected, with an open crosswalk between supply and WC.
rail([(-1.44,2.47),(-2.01,1.98),(-3.72,1.98),(-5.15,1.72),(-5.43,1.12)])
for m in (-1,1):buoy(m*3.44,-2.665,m*.12)
buoy(-2.55,1.94,0)
buoy(5.53,2.02,1.47)
stern=-5.645
part("Launch",(stern,0,0))
# Hull tapers to the bow. The open transom meets the walkway at deck level.
def B(x,y,z):return V((stern+x,y,z))
def outline(length,w,bow):
    pts=[(-2.769 if bow else -.24,w)]
    for k in range(19):
        a=k*pi/18
        pts.append((-length*.614-length*.386*sin(a),w*cos(a)))
    if bow:return pts+[(-2.769,-w)]
    for m in [-1,1]:
        for k in range(6):
            a=m*(pi/2-k*pi/10)
            pts.append((-.24+.24*cos(a),m*(w-.24)+.24*sin(a)))
    return pts[:-1]
def hull(n,sections,c):
    grid(n,[[B(x,y,z) for x,y in outline(l,w,n in ("Prow","Painted waterline","Foredeck"))] for z,l,w in sections],c,cap=True)
hull('Deep turquoise hull',[(-.81,4.48,.944),(-.39,4.975,1.248),(-.11,5.065,1.296),(-.035,5.09,1.293)],aqua)
hull('Ivory deck',[(-.081,5.095,1.301),(-.046,5.121,1.331),(.026,5.12,1.32),(.042,5.09,1.29)],pearl)
box('Boarding step',B(-1.231,0,.045),(2.45,1.92,.041),wood,.13,.018)
for i in range(6):box('Teak floor',B(-.17-.361*i,0,.071),(.349,1.917,.025),honey,.034,.01,1)
for m in [-1,1]:
    box('Transom side',B(-1.5,m*1.144,.32),(2.968,.362,.62),pearl,.166,.086)
    box('Transom stripe',B(-1.49,m*1.156,.27),(2.995,.372,.23),red,.15,.044)
    box('Rail cap',B(-1.498,m*1.143,.63),(2.998,.38,.093),white,.152,.04)
    for i in [-2.632,-.631]:
        tube('Fender cord',[B(i,m*1.036,.676),B(i,m*1.337,.694),B(i,m*1.458,.46)],.021,wood)
        lathe('Fender',B(i,m*1.421,-.143),[(0,.044),(.07,.133),(.44,.133),(.53,.085),(.636,.047)],white,12)
hull('Prow',[(.03,4.958,1.21),(.52,5.061,1.282),(.63,5.078,1.301)],pearl)
hull('Painted waterline',[(.126,5.06,1.292),(.355,5.102,1.325)],red)
hull('Foredeck',[(.557,5.093,1.316),(.65,5.126,1.346),(.694,5.092,1.32)],white)
for m in [-1,1]:
    box('Pilot seat',B(-2.57,m*.593,.784),(.48,.67,.707),'ebbc82',.14,.116)
    box('Seat pad',B(-2.36,m*.593,.633),(.426,.666,.195),cream,.094)
    rod('Rear pillar',B(-2.32,m*1.11,.614),B(-2.32,m*1.11,1.875),.061,teak)
    rod('Windscreen frame',B(-4.36,m*.862,.642),B(-3.986,m*.822,1.895),.059,cream)
    box('Tinted glass',B(-3.56,m*.861,1.232),(1.145,.078,1.133),'386580',.034,rot=(0,.297,0))
    box('Glass glint',B(-3.735,m*.912,1.24),(.135,.018,.914),'6193a4',.008,rot=(0,.419,0))
box('Bent windshield',B(-4.178,0,1.252),(.149,1.713,1.225),'376681',.067,rot=(0,.297,0))
box('Cabin hardtop',B(-3.233,0,1.94),(2.44,2.644,.246),pearl,.461,.116)
box('Coral stripe',B(-3.233,.083,2.061),(2.349,.624,.04),red,.08,.017)
lathe('Beacon',B(-3.537,.543,2.056),[(0,.154),(.084,.152),(.111,.093),(.439,.065)],pearl)
disc('Band',stern-3.537,.543,2.3,.102,.138,red)
ball('Beacon lamp',B(-3.537,.543,2.539),(.111,.111,.112),gold)
# A short wake, scaled down by Unity as the launch docks.
part('Wake',(stern-.05,0,-.289))
for m in [-1,1]:
    for k in range(3):
        tube('Foam',[B(-3.85+i*.364,m*(1.15+k*.085+.057*i+.076*sin(i*.71+k)),-.282-.008*k) for i in range(16)],.042-.008*k,'b6ffff' if k==1 else 'e6ffff',6)
group=bpy.data.collections.new('Studio | not exported')
scene.collection.children.link(group)
camera=bpy.data.cameras.new('Catalogue')
cam=bpy.data.objects.new('Catalogue',camera)
group.objects.link(cam);scene.camera=cam
camera.type='ORTHO';camera.ortho_scale=18.2
cam.rotation_euler=(radians(46),0,0)
cam.location=V((-2.15,1.79,.64))+cam.rotation_euler.to_quaternion()@Z*25
bpy.ops.mesh.primitive_plane_add(size=60,location=(0,0,-.322))
floor=bpy.context.object
floor.name='Water | preview'
floor.data.materials.append(material('21beda'))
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
bpy.ops.wm.save_as_mainfile(filepath=str(out/'ArrivalPier.blend'),compress=True)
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
                        if not shape and not o.name.startswith("Deck board") and '--fast' not in sys.argv:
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
with open(out/'ArrivalPier.sunbeds','wb') as f:
    f.write(b'SUN2'+bytes([len(groups)]))
    for key,parts in groups.items():write_model(f,key,parts)

if '--render' in sys.argv:
    scene.render.filepath=str(out/'ArrivalPier.png')
    bpy.ops.render.render(write_still=True)
