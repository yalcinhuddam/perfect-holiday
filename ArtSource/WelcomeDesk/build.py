"""My Perfect Holiday | Welcome desk. Blender 5 --background --factory-startup --python build.py -- --render (use --replace to rebuild). Copy WelcomeDesk.sunbeds into Assets/Holiday/Resources."""
import bpy, math, struct, os, sys, collections
from math import sin,cos,pi,tau,sqrt,radians,exp
from mathutils import Vector as V, Quaternion, Euler
from pathlib import Path
from functools import lru_cache
out=Path(__file__).resolve().parent
if not bpy.app.background or bpy.data.filepath or ((out/"WelcomeDesk.blend").exists() and "--replace" not in sys.argv):
    raise RuntimeError("Copy this generator to an empty directory and run Blender --background --factory-startup --python build.py")
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.view_settings.view_transform='Standard'
scene.render.engine='CYCLES'
scene.cycles.samples=24
scene.cycles.use_denoising=True
scene.render.resolution_x=1152
scene.render.resolution_y=864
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
group=bpy.data.collections.new('Welcome Desk')
scene.collection.children.link(group)
root=empty(variant,(0,0,0))
part('Counter')
ivory='fff0ce';pearl='fff7e7';sea='04bda7';deep='00988e';mango='fc6536'
navy='233e5e';ink='132c44';butter='ffe12b'
# Fine maple grain for the Blender studio. Unity uses the beach shader finish.
for pigment in (wood,honey):
    m=material(pigment)
    nodes=m.node_tree.nodes
    link=m.node_tree.links.new
    coords=nodes.new('ShaderNodeTexCoord')
    scale=nodes.new('ShaderNodeVectorMath')
    scale.operation='MULTIPLY'
    scale.inputs[1].default_value=(1.7,61,42)
    link(coords.outputs['Object'],scale.inputs[0])
    noise=nodes.new('ShaderNodeTexNoise')
    link(scale.outputs[0],noise.inputs[0])
    noise.inputs['Scale'].default_value=1.7
    noise.inputs['Detail'].default_value=2.
    ramp=nodes.new('ShaderNodeValToRGB')
    link(noise.outputs['Fac'],ramp.inputs[0])
    for i,f in enumerate((.745,1.255)):
        ramp.color_ramp.elements[i].color=(*[f*a for a in linear(pigment)],1)
    link(ramp.outputs[0],nodes.get('Principled BSDF').inputs['Base Color'])
    for i,o in enumerate((coords,scale,noise,ramp)):o.location=(-1110+245*i,100)
def spline(pts,t):
    i=min(len(pts)-2,int(t));v=t-i
    a,b,c,d=[V(pts[min(len(pts)-1,max(0,k))]) for k in (i-1,i,i+1,i+2)]
    return b+.5*v*(c-a+v*(2*a-5*b+4*c-d+v*(3*(b-c)+d-a)))
def signed(x,a):return math.copysign(abs(x)**a,x)
def outline(t,w,d,z):
    x=signed(cos(t),.78)
    # The rear is a concave service bay. Evaluate its radius in metres
    # so the plinth, stave wall and trim follow the same inner curve.
    px=x*w
    y=-.101+.314*x*x+signed(sin(t),.91)*d
    if sin(t)>0:
        y+=sin(t)**.91*(.706-1.036*exp(-(abs(px)/.809)**2.85))
    return V((px,y,z))
def rail(name,w,d,b,h,r,c):
    steps=144
    rows=[]
    for k in range(8):
        a=(k-3 if k<4 else k-4)*pi/6
        u=r*(1-cos(a));z=b+(r if k<4 else h-r)+r*sin(a)
        rows.append([outline(i*tau/steps,w-u,d-u,z) for i in range(steps)])
    grid(name,rows,c,cap=True)
rail('Maple | plinth',1.229,.454,.005,.14,.029,wood)
rail('Plinth | piping',1.212,.451,.124,.024,.01,honey)
rail('Apron | rolled ivory rim',1.337,.487,.923,.13,.022,ivory)
rail('Brass reveal',1.358,.499,1.016,.042,.013,gold)
rail('Maple | crescent counter',1.373,.511,1.052,.089,.021,honey)
# Tapered staves in two sea tones. Relief on both faces.
def wall(t,z,u=0):
    return outline(t,1.18+z*.122+u,.422+z*.048+u,z)
def wave(t):
    x=cos(t)
    if t>pi and -.46<x<0: return .263+.096*(x/.46)**2
    return .269+.255*exp(-((x+.563)/.29)**2)+.322*exp(-((x-.675)/.366)**2)-.006*exp(-(x/.34)**2)
# Equal arc length spacing for the panel joints
samples=[wall(i*tau/960,.6) for i in range(961)]
lengths=[0]
for a,b in zip(samples,samples[1:]):lengths.append(lengths[-1]+(b-a).length)
import bisect
def angle(frac):
    dist=frac*lengths[-1]
    j=max(1,min(960,bisect.bisect_left(lengths,dist)))
    return tau*(j-1+(dist-lengths[j-1])/(lengths[j]-lengths[j-1]))/960
staves=40
lines=[angle((i+f)/staves) for i in range(staves) for f in (0,.048,.11,.5,.89,.952)]
grid('Lagoon | lower skirt',[[wall(t,z) for t in lines] for z in (.13,.19,.42,.74,.94)],deep)
start=math.acos(.773)+pi
end=math.acos(.116)+pi
def joint(t):
    h=wave(t)
    if start<t<end:
        x=1.23*abs(cos(t))**.78
        if x>.63:h=.565-.83*(x-.671)**2
        elif x>.577:h=.54-(.63-x)*3.83
        else:h=.252+.117*(x/.58)**2
    return h
grid('Lagoon | fluted panels',[[wall(t,joint(t)*(1-a)+.95*a, [.001,.013,.016,.016,.016,.013][i%6]) for i,t in enumerate(lines)] for a in (0,.28,.69,1)],lambda j,k:'00a290' if k%6 in (0,5) else (sea if k//6%2 else '03b8a4'))
def band(name,path):
    rows=[]
    for i,p in enumerate(path):
        v=(path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized()
        w=V((v.y,-v.x,0)).normalized()
        if p.y<-.28 and -.8<p.x<-.35:
            w=V((p.x*.77,-1,0)).normalized()
            v=(v-w*v.dot(w)).normalized()
        u=v.cross(w)
        sz=.052-.023*exp(-((p.x+.564)/.088)**2-((p.z-.407)/.089)**2)
        rows.append([p+math.copysign(abs(cos(a))**.58,cos(a))*.026*w+math.copysign(abs(sin(a))**.58,sin(a))*sz*u for a in [j*tau/12 for j in range(12)]])
    grid(name,rows,ivory)
# The front wave breaks in a curl, then rejoins below the crest.
path=[wall(t,wave(t),.022) for t in (end+(start+tau-end)*k/186 for k in range(187))]
def front(x,z,offset=0):
    a=x/(1.18+z*.122)
    return V((x,-.101+.314*a*a-(1-abs(a)**(2/.78))**.455*(.422+z*.048)-offset,z))
curlpath=[(path[-1].x,path[-1].z),(-.95,.477),(-.84,.534),(-.73,.57),(-.609,.572),(-.504,.541),(-.462,.485),(-.48,.43),(-.531,.418),(-.578,.433),(-.611,.404),(-.579,.36),(-.468,.322),(-.342,.286),(path[0].x,path[0].z)]
path.extend(front(*spline(curlpath,i/6),.026) for i in range(1,6*(len(curlpath)-1)))
path.append(path[0])
band('Undertow | ivory ribbon',path)
for sign in (-1,1):
    ball('Brass rivet',front(1.066*sign,.795,.02),(.054,.031,.058),gold,(0,0,sign*.65))
# Cast scallop shells, aligned in local XZ with the front at -Y
def shell(p,h,body,edge=None,rot=(0,0,0),large=False):
    q=Euler(rot).to_quaternion()
    def at(x,y,z):return V(p)+q@V((h*x,h*y,h*z))
    for i in range(-2,3):
        a=i*.396;L=1-.092*abs(i)
        for border in ([True,False] if edge else [False]):
            r=.188-.013*abs(i)+(.018 if border else 0)
            length=L+(.018 if border else 0)
            profile=[(-.015,.15),(.06,.34),(length*.61,.822),(length-r,1)]
            profile.extend([(length-r+r*sin(t),cos(t)) for t in (pi/8,pi/4,3*pi/8,1.55)])
            rows=[];n=24 if large else 8
            for u,f in profile:
                def tip(t):
                    x=cos(t)*f*r
                    return at(sin(a)*u+cos(a)*x+.028*i,(.009 if border else -.015)+.018*abs(i)-f*r*(.26 if border else .53)*sin(t),cos(a)*u-sin(a)*x)
                rows.append([tip(j*tau/n) for j in range(n)])
            grid('Gilded bevel' if border else 'Shell lobe',rows,edge if border else body,cap=True,invert=True)
    if large:
        ball('Shell foot | rim',at(0,-.026,.045),(.152,.033,.054),edge,rot,24,10,.84)
    ball('Shell foot',at(0,-.071,.042),(.259*h,.065*h,.085*h),body,rot,16,7,.8)
badge=(0,-.531,.571)
lathe('Sunrise | gold bezel',badge,[(-.036,.357),(-.023,.38),(.036,.392),(.063,.391),(.078,.38),(.082,.361),(.074,.347),(.062,.345)],gold,64,(0,-1,0))
lathe('Sunrise | coral enamel',badge,[(.052,.34),(.065,.352),(.071,.347),(.075,.287)],mango,56,(0,-1,0))
shell((0,-.646,.344),.484,pearl,gold,large=True)
# Service bell
p=(-.967,.202,1.14)
lathe('Bell | foot',p,[(0,.178),(.006,.202),(.024,.205),(.063,.198),(.076,.179),(.077,.146)],'173c41',40)
lathe('Bell | rolled skirt',p,[(.067,.144),(.076,.171),(.083,.18),(.096,.181),(.103,.166)],gold,40)
lathe('Bell | spun brass',p,[(.098,.156),(.103,.16)]+[(.111+.155*sin(i*pi/22),.159*cos(i*pi/22)) for i in range(11)],gold,40)
disc('Bell | post',p[0],p[1],1.416,.028,.058,gilt)
ball('Bell | push button',(-.967,.202,1.448),(.044,.044,.04),gold,s=22,t=12)
# Dispenser and the two printed passes
d=V((-.534,-.021,1.14))
def local(o,yaw):
    return lambda x,y,z:V(o)+Euler((0,0,yaw)).to_quaternion()@V((x,y,z))
yaw=.29
D=local(d,yaw)
def drum(width,diameter,c):
    rows=[]
    for x in (-1,-.97,-.92,.92,.97,1):
        r=diameter-(.012 if abs(x)==1 else .003 if abs(x)>.95 else 0)
        rows.append([D(width*x,-r,.003),D(width*x,r,.003)]+[D(width*x,r*cos(t*pi/18),.078+r*sin(t*pi/18)) for t in range(19)])
    grid('Pass machine | rolled cover',rows,c,cap=True)
drum(.167,.15,mango)
drum(.124,.154,'ff794a')
for c,w,h,u in [(gold,.204,.073,.004),('873710',.168,.041,.011)]:
    box('Brass ticket slot',D(0,-.112-u,.186+u),(w,h,.017),c,.012,.005,3,(.81,0,yaw))
box('Pass well',D(0,.021,.229),(.252,.056,.012),'a23119',.015,.005,rot=(-.115,0,yaw))
part('Passes',D(0,.02,.209))
for i in (-1,1):
    center=D(.071*i,.016*i,.317-.009*i)
    rot=(-.135,i*.245,.155)
    Q=Euler(rot).to_quaternion()
    def ticket(x,y,z):return center+Q@V((x,y,z))
    box('Pass | edge',center,(.168,.238,.022),'ffba0e',.019,.006,3,(pi/2+rot[0],rot[1],rot[2]))
    box('Pass | yellow',ticket(0,-.012,0),(.149,.219,.007),butter,.013,.003,3,(pi/2+rot[0],rot[1],rot[2]))
    for j in range(-2,3):ball('Stub',ticket(j*.03,0,.116),(.015,.009,.009),'ffca04',rot,8,4)
    shell(ticket(0,-.021,-.029),.086,'00b5ab',rot=rot)
anchor=bpy.data.objects['Counter']
origin=V((0,0,0))
# Register with working area under Maya's left index finger
yaw=.53
R=local((.652,-.038,1.139),yaw)
def reg(name,x,y,z,size,c,r=.029,e=.01):
    box(name,R(x,y,z),size,c,r,e,4,(0,0,yaw))
reg('Till | shadow foot',.019,0,.018,(.624,.563,.035),ink,.061)
reg('Till | drawer',.019,0,.091,(.665,.616,.167),navy,.063,.025)
reg('Till | console',.215,.026,.233,(.26,.557,.251),navy,.046,.035)
reg('Till | pedestal',.25,.114,.402,(.115,.195,.14),ink)
for i in range(2):
    for j in range(4):
        reg('Till | key',-.238+.138*i,-.134+.119*j,.2,(.118,.102,.063),ivory,.019,.012)
M=local(R(.268,.113,.574),.44)
for name,w,h,y,b,c,r in [('Display | housing',.506,.262,0,.134,navy,.062),('Display | gasket',.438,.198,-.058,.038,ink,.038),('Display | glass',.405,.166,-.076,.014,'0be0d2',.029)]:
    box(name,M(0,y,0),(w,h,b),c,r,.012,5,(pi/2,0,.44))
shell(M(0,-.088,-.049),.11,gold,rot=(0,0,.44))

# Stage for the Blender contact sheet. Game mesh export ignores the studio collection.
group=bpy.data.collections.new('Studio | not exported')
scene.collection.children.link(group)
camera=bpy.data.cameras.new('Catalogue')
cam=bpy.data.objects.new('Catalogue',camera)
group.objects.link(cam);scene.camera=cam
camera.type='ORTHO';camera.ortho_scale=3.18
cam.rotation_euler=(radians(46),0,0)
cam.location=V((0,.12,.77))+cam.rotation_euler.to_quaternion()@Z*25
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
bpy.ops.wm.save_as_mainfile(filepath=str(out/'WelcomeDesk.blend'),compress=True)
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
with open(out/'WelcomeDesk.sunbeds','wb') as f:
    f.write(b'SUN2'+bytes([len(groups)]))
    for key,parts in groups.items():write_model(f,key,parts)
if '--render' in sys.argv:
    if '--fast' in sys.argv:
        scene.render.resolution_percentage=66
        scene.cycles.samples=4
    scene.render.filepath=str(out/'Catalogue.png')
    bpy.ops.render.render(write_still=True)


    # Orthographic plan for checking the operator cutout and equipment.
    cam.rotation_euler=(0,0,0)
    cam.location=(0,.075,25)
    scene.render.filepath=str(out/'Plan.png')
    bpy.ops.render.render(write_still=True)
