"""My Perfect Holiday | towel rack. Blender --background --factory-startup --python build.py -- --render --replace
Copy TowelStation.sunbeds and TowelIcon.png into Assets/Holiday/Resources.
"""
import bpy, math, struct, os, sys, collections
from math import sin,cos,pi,tau,sqrt,radians,exp
from mathutils import Vector as V, Quaternion, Euler
from pathlib import Path
from functools import lru_cache
out=Path(__file__).resolve().parent
if not bpy.app.background or bpy.data.filepath or ((out/"TowelStation.blend").exists() and "--replace" not in sys.argv):
    raise RuntimeError("Copy this generator to an empty directory and run Blender --background --factory-startup --python build.py")
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.view_settings.view_transform='Standard'
scene.render.engine='CYCLES'
scene.cycles.samples=10
scene.cycles.use_denoising=True
scene.render.resolution_x=960
scene.render.resolution_y=800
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
            rows=[];n=14 if large else 10
            for u,f in profile:
                def tip(t):
                    x=cos(t)*f*r
                    return at(sin(a)*u+cos(a)*x+.028*i,(.009 if border else -.015)+.018*abs(i)-f*r*(.26 if border else .53)*sin(t),cos(a)*u-sin(a)*x)
                rows.append([tip(j*tau/n) for j in range(n)])
            grid('Gilded bevel' if border else 'Shell lobe',rows,edge if border else body,cap=True,invert=True)
    if large:
        ball('Shell foot | rim',at(0,-.026,.045),(.152,.033,.054),edge,rot,24,10,.84)
    ball('Shell foot',at(0,-.071,.042),(.259*h,.065*h,.085*h),body,rot,16,7,.8)
# Model roots offset for the Blender catalogue only. The game places each separately.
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
def slab(name,x,y,z,w,d,h,c,r=.026,e=None,rot=(0,0,0)):
    box(name,(x,y,z),(w,d,h),c,r,e,2,rot)
def plate(name,x,y,z,w,h,d,c,r=.026,e=None):
    box(name,(x,y,z),(w,h,d),c,r,e,4,(pi/2,0,0))
def flower(x,y,z,sign):
    p=V((x,y,z))
    for k in range(7):
        a=-1.39+k*.46; h=.39+.147*cos(a)
        q=Euler((-.26,sign*a,0)).to_quaternion()
        rows=[]
        for j in range(11):
            v=j/10
            r=.003+.089*sin(pi*v)**.76
            rows.append([p+q@V((r*cos(tau*i/8),r*.44*sin(tau*i/8)-.119*v*v,h*v)) for i in range(8)])
        grid('Lagoon leaves',rows,['4e9b24','7bbe20','539020'][k%3],cap=True)
    p+=V((-.07*sign,-.119,.149))
    for i in range(5):
        q=Euler((-.49,i*tau/5,0)).to_quaternion()
        ball('Hibiscus petal',p+q@V((0,0,.076)),(.077,.056,.112),'ff4933' if i%2 else 'ff352e',q.to_euler(),12,7)
    ball('Pollen',p+V((0,-.046,.024)),(.039,)*3,gold,s=10,t=6)
# The folded upper right towel is a separate submesh for pickup and carrying.
model('Rack',0)
turq='03b7ce';linen='fffcf5';lagoon='04acb3'
for pigment in [turq,linen]:
    m=material(pigment)
    nodes=m.node_tree.nodes
    link=m.node_tree.links.new
    tc=nodes.new('ShaderNodeTexCoord')
    noise=nodes.new('ShaderNodeTexNoise')
    noise.inputs['Scale'].default_value=173
    noise.inputs['Detail'].default_value=2
    bump=nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value=.32
    bump.inputs['Distance'].default_value=.006
    link(tc.outputs['Object'],noise.inputs['Vector'])
    link(noise.outputs['Fac'],bump.inputs['Height'])
    bs=nodes.get('Principled BSDF')
    link(bump.outputs['Normal'],bs.inputs['Normal'])
    bs.inputs['Roughness'].default_value=.88
    bs.inputs['Sheen Weight'].default_value=.13
    for i,node in enumerate((tc,noise,bump)):node.location=(-970+245*i,-310)
for z in (.211,.884):
    box('Rounded honey oak shelf',(0,0,z),(2.62,1.48,.17),honey,.142,.058)
    box('Underside reveal',(0,0,z-.083),(2.47,1.34,.062),wood,.104,.024)
for side in (-1,1):
    x=side*1.166
    for y in (-.568,.568):
        box('Short feet',(x,y,.118),(.227,.225,.236),wood,.074,.037,3)
        box('Stiles',(x,y,.54),(.173,.167,.65),honey,.045,.028,3)
        for k in range(3):
            tube('Cotton lashing',[(x+v.x,y+v.y,.51+.051*k-.07*side*v.x) for v in ringxy(.091,.091,.047,4)],.029,'ffe5b6',8,True)
    for j in range(5):
        y=(j-2)*.186
        box('Aqua side boards',(x,y,.56),(.085,.181,.59),lagoon if j%2 else aqua,.018,n=2)
    box('Lower end cap',(x,0,.953),(.178,1.342,.15),wood,.062,n=3)
    # Raised arched end rail
    rows=[]
    for u,e in [(-.669,.055),(-.659,.024),(-.628,.004)]+[(-.59+1.18*j/11,0) for j in range(12)]+[(.628,.004),(.659,.024),(.669,.055)]:
        top=1.047+.276*max(.001,1-(u/.67)**2)**.55
        rows.append([V((x+v.x,u,(top+.971)/2-v.y)) for v in ringxy(.092-e,(top-.971)/2-e*.4,min(.052,.09-e,(top-.971)/2-e*.4),3)])
    grid('Curved armrests',rows,honey,cap=True)
for j in range(11):
    box('Lower backing',(j*.193-.965,.614,.55),(.187,.096,.62),deep,.02,n=2)
# Cloud silhouette, made of solid teal panels with rounded edges.
plate('Backboard',0,.592,1.33,2.18,.82,.138,lagoon,.144,.037)
for i in [-1,1]:
    plate('Rounded side crest',.566*i,.585,1.451,.834,.724,.141,lagoon,.338,.038)
plate('Shell crest',0,.564,1.573,1.015,.97,.157,lagoon,.472,.042)
shell((0,.456,1.538),.431,'fff4d8',gold)
flower(.901,.342,1.418,1)
# Rolled towels with an inset spiral on the visible end
for i in range(4):
    x=(i-1.5)*.521
    c=linen if i%2==0 else turq
    edge='e5ceba' if i%2==0 else '018ea7'
    p=(x,-.589,.548)
    lathe('Rolled terry',p,[(-.015,.18),(-.015,.212),(.002,.236),(.03,.25),(.08,.255),(.84,.255),(1.043,.245),(1.073,.204)],c,26,(0,1,0))
    path=[]
    for k in range(68):
        t=k/67
        a=-.2+t*tau*2.45
        r=.014+t*.205
        path.append((x+r*cos(a),-.607-r*.025,.548+r*sin(a)))
    tube('Spiral seam',path,.010,edge,6)
    tube('Rolled edge',[(x+.036*cos(-.2+j/67*tau*2.45),y+.001,z+.036*sin(-.2+j/67*tau*2.45)) for j,(x,y,z) in enumerate(path)],.025,c,7)
# Stripes wrap the whole folded towel, including the rounded front fold.
def folded(p,c,angle=0):
    q=Euler((0,0,angle)).to_quaternion()
    xs=[-.481,-.473,-.444,-.409,-.33,0,.172,.233,.273,.309,.415,.452,.475,.481]
    rows=[]
    for x in xs:
        e=max(0,abs(x)-.407)/.074
        d=.487-.075*(1-sqrt(max(.0001,1-e*e)))
        h=.098-.074*(1-sqrt(max(.0001,1-e*e)))
        rows.append([V(p)+q@V((x,v.x,v.y+.005*cos(x*6))) for v in ringxy(d,h,min(.092,h*.98),4)])
    grid('Folded beach towel',rows,lambda j,k:(turq if c==linen else linen) if j in (6,8) else c,cap=True)
for s in (-1,1):
    for j in range(3):
        p=(s*.516+.012*sin(j*4),-.075-.025*cos(j*4),1.061+j*.189)
        if s==1 and j==2:continue
        folded(p,linen if (j+(s>0))%2==0 else turq,.034*sin(j*4+s))
# Soft hanging towel modelled over the lip in a continuous bend
rows=[]
path=[(-.22,1.002,0),(-.48,1.002,0),(-.682,1.002,0)]
for i in range(1,10):
    a=i/9*pi*.5
    path.append((-.682-.111*sin(a),.891+.111*cos(a),a))
path+=[(-.80,.84,pi/2),(-.81,.747,pi/2),(-.81,.687,pi/2),(-.803,.628,pi/2),(-.798,.605,pi/2)]
for j,(y,z,a) in enumerate(path):
    rows.append([V((-.64+v.x,y-v.y*sin(a)-.015*cos(12*v.x)*sin(a),z+v.y*cos(a)+.015*sin(8*v.x)*sin(a))) for v in ringxy(.243,.032,.028,4)])
grid('Draped towel',rows,lambda j,k:linen if j==len(path)-4 else turq,cap=True)
part('Towel',(.509,-.084,1.439))
folded(origin,turq,-.05)


# Stage for the Blender contact sheet. Game mesh export ignores the studio collection.
group=bpy.data.collections.new('Studio | not exported')
scene.collection.children.link(group)
camera=bpy.data.cameras.new('Catalogue')
cam=bpy.data.objects.new('Catalogue',camera)
group.objects.link(cam);scene.camera=cam
camera.type='ORTHO';camera.ortho_scale=3.9
cam.rotation_euler=(radians(68),0,radians(19))
cam.location=V((0,0,1.0))+cam.rotation_euler.to_quaternion()@Z*25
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
bpy.ops.wm.save_as_mainfile(filepath=str(out/'TowelStation.blend'),compress=True)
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
                        if not name.startswith(('Lamp','Roll')) and '--fast' not in sys.argv:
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
with open(out/'TowelStation.sunbeds','wb') as f:
    f.write(b'SUN2'+bytes([len(groups)]))
    for key,parts in groups.items():write_model(f,key,parts)
if '--render' in sys.argv:
    def render(name):
        scene.render.filepath=str(out/(name+'.png'))
        bpy.ops.render.render(write_still=True)
    scene.cycles.device='CPU'
    render("Close")
    cam.rotation_euler=(radians(50),0,0)
    cam.location=V((0,0,1.0))+cam.rotation_euler.to_quaternion()@Z*25
    render("View")
    floor.hide_render=True
    for obj in list(scene.objects):
        if obj.type=='MESH':obj.hide_render=True
    part("IconOnly")
    folded((0,0,.65),linen)
    folded((0,0,.85),turq)
    scene.render.film_transparent=True
    scene.render.image_settings.color_mode='RGBA'
    camera.ortho_scale=1.62
    cam.rotation_euler=(radians(65),0,radians(-26))
    cam.location=V((0,0,.75))+cam.rotation_euler.to_quaternion()@Z*25
    scene.render.resolution_x=scene.render.resolution_y=192
    render("TowelIcon")
