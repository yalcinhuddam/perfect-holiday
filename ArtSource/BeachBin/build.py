"""My Perfect Holiday | beach litter bin. Blender --background --factory-startup --python build.py -- --render --replace
Copy BeachBin.sunbeds into Assets/Holiday/Resources.
"""
import bpy, math, struct, os, sys, collections
from math import sin,cos,pi,tau,sqrt,radians,exp
from mathutils import Vector as V, Quaternion, Euler
from pathlib import Path
from functools import lru_cache
out=Path(__file__).resolve().parent
if not bpy.app.background or bpy.data.filepath or ((out/"BeachBin.blend").exists() and "--replace" not in sys.argv):
    raise RuntimeError("Copy this generator to an empty directory and run Blender --background --factory-startup --python build.py")
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.view_settings.view_transform='Standard'
scene.render.engine='CYCLES'
scene.cycles.samples=16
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
def plate(name,x,y,z,w,h,d,c,r=.026,e=None):
    box(name,(x,y,z),(w,h,d),c,r,e,4,(pi/2,0,0))
model('Bin',0)
teal='00b6ba'
dark='07595f'
cream='fff6dc'
# Closed radial profiles; from bottom outer wall up and back down the liner.
def revolve(name,profile,color,n=40):
    rows=[[direction(tau*i/n)*r+Z*z for i in range(n)] for z,r in profile]
    grid(name,rows+[rows[0]],color)

lathe('Sea glass foot',(0,0,0),[(.005,.384),(.012,.424),(.027,.442),(.055,.445),(.107,.445),(.125,.436),(.132,.413)],aqua,40)
revolve('Shade between the staves',[(.102,.398),(1.14,.486),(1.14,.426),(.102,.385)],'84431a')
for i in range(20):
    angle=i*tau/20-pi/2
    rows=[]
    for z in (.095,.16,.56,1.067,1.145):
        r=.423+.080*(z-.095)
        # Curve each individual stave around the tapered barrel.
        rows.append([direction(angle+v.x/r)*(r+v.y-.023)+Z*z for v in ringxy(r*pi/20-.002,.027,.011,3)])
    grid('Honey oak stave %02d'%i,rows,[honey,wood,'f09e39',honey,'ec9032'][i%5],cap=True,invert=True)
revolve('Turquoise rim',[(1.077,.495),(1.081,.522),(1.097,.543),(1.119,.552),(1.202,.552),(1.228,.543),(1.245,.525),(1.25,.498),(1.25,.451),(1.244,.432),(1.222,.419),(1.171,.416),(1.087,.429)],teal,48)
revolve('Recessed navy liner',[(.20,.372),(1.218,.43),(1.235,.424),(1.24,.404),(1.232,.391),(1.203,.38),(.26,.352)],'202942')
disc('Dark interior',0,0,.23,.365,.06,'101327',32)
# Curved raised rear splash guard with a radiused outline.
rows=[]
for j in range(-18,19):
    a=j*.99/18
    top=1.26+.143*sqrt(max(.001,1-(j/18)**4))
    inset=.013 if abs(j)==18 else 0
    rows.append([V(((.487+v.x)*sin(a),(.487+v.x)*cos(a),(top+1.202)/2+v.y))
                 for v in ringxy(.026-inset,(top-1.202)/2,min(.018,.025-inset),3)])
grid('Arch over rim',rows,teal,cap=True)
# Cotton braid, two continuous strands.
for k in range(2):
    path=[]
    for j in range(256):
        a=j*tau/256
        b=31*a+pi*k
        path.append(direction(a)*(.445+.014*cos(b))+Z*(.162+.014*sin(b)))
    tube('Ivory braid',path,.021,cream if k else 'ffe2aa',6,True)
# Porcelain sign and embossed, tapered wastebasket pictogram.
def medallion(name,r,y,d,c):
    lathe(name,(0,y,.66),[(-d*.5,r-.012),(-d*.3,r),(d*.28,r),(d*.46,r-.006),(d*.5,r-.016)],c,44,(0,-1,0))
def icon(y,z,face,slot):
    plate('Basket',0,y,z-.034,.22,.206,.022,face,.031,.008)
    for v in groups[variant][anchor.name][-1][0].data.vertices:
        v.co.x*=1+(v.co.z+origin.z-z+.034)*.9
    plate('Lid',0,y,z+.092,.271,.049,.026,face,.022,.008)
    for sign in (-1,1):
        plate('Inset',.039*sign,y-.012,z-.037,.026,.132,.009,slot,.012,.004)
    tube('Handle',[(-.042,y,z+.101),(-.037,y,z+.131),(-.029,y,z+.144),(0,y,z+.146),(.029,y,z+.144),(.037,y,z+.131),(.042,y,z+.101)],.014,face,10)
medallion('Medallion ivory frame',.281,-.475,.099,cream)
medallion('Sea green ceramic',.25,-.524,.014,dark)
icon(-.539,.662,white,dark)
for z in (.453,.866):
    ball('Brass stud',(0,-.538,z),(.023,.019,.023),gold,s=12,t=7)
# Three bent leaves and a five petal hibiscus at the foot of the barrel.
for k,(angle,h) in enumerate(((.27,.37),(.89,.34),(1.4,.24))):
    q=Euler((-.27,angle,0)).to_quaternion()
    rows=[]
    for j in range(11):
        u=j/10
        r=.002+.083*sin(pi*u)**.8
        rows.append([V((.335,-.29,.087))+q@V((r*cos(tau*i/8),r*.43*sin(tau*i/8)-.065*u*u,h*u)) for i in range(8)])
    grid('Leaves',rows,['8ac728','59a916','418d19'][k],cap=True)
center=V((.363,-.394,.171))
for i in range(5):
    q=Euler((-.46,i*tau/5+.12,0)).to_quaternion()
    ball('Hibiscus petal',center+q@V((0,0,.067)),(.062,.043,.087),'ff442c' if i%2 else 'ff5934',q.to_euler(),12,8)
stem=center+V((.031,-.079,.057))
rod('Stamen',center,stem,.014,mango)
for k in range(4):
    ball('Anther',stem+V((.016*cos(k*pi/2),0,.016*sin(k*pi/2))),(.012,)*3,gold,s=8,t=5)


# A camera-facing 3D pin, separated from the static furniture for runtime visibility.
part('Pin',(0,0,.66))
medallion('White pin rim',.28,0,.035,'ffffff')
medallion('Blue pin face',.247,-.019,.025,'074787')
icon(-.041,.66,'ffffff','074787')
surface('Pointer',[(-.11,0,.418),(0,0,.292),(.11,0,.418)],[(0,1,2)],'ffffff',flat=True)
for o,_ in groups[variant]['Pin']:
    o.hide_render=True
    o.hide_set(True)
# Stage for the Blender contact sheet. Game mesh export ignores the studio collection.
group=bpy.data.collections.new('Studio | not exported')
scene.collection.children.link(group)
camera=bpy.data.cameras.new('Catalogue')
cam=bpy.data.objects.new('Catalogue',camera)
group.objects.link(cam);scene.camera=cam
camera.type='ORTHO';camera.ortho_scale=2.28
cam.rotation_euler=(radians(72),0,radians(-9))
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
bpy.ops.wm.save_as_mainfile(filepath=str(out/'BeachBin.blend'),compress=True)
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
with open(out/'BeachBin.sunbeds','wb') as f:
    f.write(b'SUN2'+bytes([len(groups)]))
    for key,parts in groups.items():write_model(f,key,parts)
if '--render' in sys.argv:

    scene.cycles.device='CPU'
    def render(name):
        scene.render.filepath=str(out/(name+'.png'))
        bpy.ops.render.render(write_still=True)
    render('Close')
    cam.rotation_euler=(radians(50),0,0)
    cam.location=V((0,0,.73))+cam.rotation_euler.to_quaternion()@Z*25
    render('View')
