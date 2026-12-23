"""My Perfect Holiday | shell treasure chest. Blender --background --factory-startup --python build.py -- --render --replace
Copy HolidayTreasure.sunbeds into Assets/Holiday/Resources.
"""
import bpy, math, struct, os, sys, collections
from math import sin,cos,pi,tau,sqrt,radians,exp
from mathutils import Vector as V, Quaternion, Euler
from pathlib import Path
from functools import lru_cache
out=Path(__file__).resolve().parent
if not bpy.app.background or bpy.data.filepath or ((out/"HolidayTreasure.blend").exists() and "--replace" not in sys.argv):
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
model('Chest',0)
navy='183060'
# Soft-edged lagoon boards, golden feet and lid lip
box('Liner',(0,0,.423),(1.974,1.215,.81),navy,.122,.05)
for i in range(3):
 box('Lagoon board',(0,0,.149+.224*i),(2,1.255,.235),honey if i==0 else wood,.133,.019)
box('Lower lip',(0,0,.723),(2.038,1.31,.106),gold,.15,.03)
box('Seal',(0,0,.788),(2.018,1.288,.058),navy,.133,.014)
for y in (-.594,.594):box('Rim',(0,y,.809),(2.014,.11,.043),gold,.044,.018)
for x in (-.953,.953):box('Rim',(x,0,.805),(.11,1.22,.043),gold,.044,.018)
for sign in [-1,1]:
 x=.804*sign
 box('Strap',(x,0,.398),(.217,1.314,.674),gold,.05,.032)
 for side in [-1,1]:
  for z in [.106,.623]:
   box('Corner guard',(sign*.818,side*.538,z),(.408,.301,.198),gold,.096,.044)
   ball('Brass stud',(x,side*.691,z),(.052,.027,.052),gold,s=12,t=6)
   ball('Brass stud',(sign*1.02,side*.505,z),(.027,.052,.052),gold,s=12,t=6)
part('Lid',(0,.638,.817))
lid=anchor
# A half-barrel built out of narrow, individually rounded curved staves.
def arch(name,a,b,x0,x1,r0,r1,color,steps=6,edge=.012):
 rows=[]
 for x,d in [(x0,edge),(x0+.005,.003),(x0+edge,0),(x1-edge,0),(x1-.005,.003),(x1,edge)]:
  row=[]
  for radius,angles in [(r1-d,[a+d+(b-a-d*2)*k/steps for k in range(steps+1)]),(r0+d,[b-d-(b-a-d*2)*k/steps for k in range(steps+1)])]:
   for t in angles:row.append(V((x,-radius*cos(t),.879+radius*sin(t))))
  rows.append(row)
 o=grid(name,rows,color,cap=True,invert=True)
 return o
for i in range(9):
 arch('Curved teak',pi*i/9-.001,pi*(i+1)/9+.001,-.979,.979,.556,.636,wood,6,.009)
arch('Velvet',0,pi,-.978,.978,.518,.566,navy,30)
for sign in [-1,1]:
 x=.782*sign
 arch('Crown band',0,pi,x-.111,x+.111,.559,.68,gold,32,.022)
 # semi-circular end cheeks
 rows=[]
 for x,r in [(.866,.564),(.88,.613),(.945,.629),(.975,.623),(.988,.601),(.99,.571),(.99,.055)]:
  rows.append([V((sign*x,-r*cos(i*pi/32),.88+r*sin(i*pi/32))) for i in range(33)])
 grid("End cap",rows,honey,cap=True,invert=sign>0)
 for y in [-.68,.68]:
  ball('Brass stud',(sign*.782,y,.972),(.049,.026,.049),gold,s=14,t=7)
for y in [-.609,.609]:
 box('Upper rim',(0,y,.859),(2.046,.165,.133),gold,.072,.034)
for x in [-.954,.954]:
 box('Upper rim',(x,0,.859),(.144,1.29,.133),gold,.066,.029)
# scallop clasp. Separate porcelain flutes, pearl and polished gold setting.
for j in range(-3,4):
 a=j*.312
 l=.40-.012*abs(j)**1.7
 for y,c,extra in [(-.702,gold,.024),(-.75,'ffe5bf',0)]:
  rows=[]
  for t,wid in [(0,.028),(.25,.045),(.63,.067),(.81,.073),(.94,.056),(1,.034),(1.022,.005)]:
   t*=l+extra
   row=[]
   for k in range(12):
    ang=k*tau/12;u=(wid+extra*.52)*cos(ang)
    row.append(V((sin(a)*t+cos(a)*u,y-(wid+.002)*sin(ang),.757+cos(a)*t-sin(a)*u)))
   rows.append(row)
  grid('Fluted shell',rows,c,cap=True,invert=True)
lathe('Gold bezel',(0,-.759,.744),[(-.045,.107),(0,.138),(.046,.133),(.055,.101)],gold,28,(0,-1,0))
pearl='fff6ee'
material(pearl).node_tree.nodes.get("Principled BSDF").inputs['Roughness'].default_value=.18
ball('Pearl',(0,-.826,.744),(.092,.085,.092),pearl,s=24,t=12)
# five tapered arms on a curved lid
star=V((-.494,-.433,1.349))
q=Euler((.704,0,0)).to_quaternion()
def onlid(x,y,z):return star+q@V((x,y,z-y*y*.65))
ball('Sea star',star,(.101,.098,.067),'ff572b',(.704,0,0))
for j in range(5):
 a=j*tau/5+.29
 rows=[]
 for t,r in [(0,.079),(.074,.068),(.142,.048),(.201,.024),(.211,.003)]:
  row=[]
  for k in range(10):
   u=r*cos(k*tau/10)
   row.append(onlid(t*cos(a)-u*sin(a),t*sin(a)+u*cos(a),.013+.68*r*sin(k*tau/10)))
  rows.append(row)
 grid('Starfish arm',rows,'ff5927',cap=True)
 for t in [.065,.111,.15]:
  ball('Coral dot',onlid(t*cos(a),t*sin(a),.078-.197*t),(.009,)*3,'ffb66b',s=7,t=4)
part('Cash')
cash=anchor
def wad(x,y,z,rot):
 q=Euler(rot).to_quaternion()
 def add(n,p,size,col,r=.018):
  box(n,V((x,y,z))+q@V(p),size,col,r,n=2,rot=rot)
 add('Notes',(0,0,0),(.379,.712,.186),'32bd1d',.036)
 for h in [-.05,.0,.05]:add('Edges',(0,0,h),(.382,.716,.011),'82e12b',.005)
 add('Border',(0,0,.092),(.359,.69,.013),'a5f835')
 add('Ink',(0,0,.101),(.314,.632,.01),'2eaf1f')
 add('Paper band',(0,0,.002),(.397,.166,.221),'fff6b9')
 for s in [-1,1]:
  ball('Stamp',V((x,y,z))+q@V((0,s*.205,.109)),(.083,.076,.007),'a4f447',rot,s=12,t=5)
  ball('Seal',V((x,y,z))+q@V((0,s*.205,.114)),(.042,.038,.008),'25901e',rot,s=10,t=4)
for i in range(4):wad(-.60+i*.4,.094,.943,(.08,0,-.12))
for x,y,z,a,b,c in [(-.64,-.202,1.043,.36,-.24,-.27),(-.248,-.28,1.031,.24,.09,-.43),(.207,-.257,1.037,.205,-.19,.32),(.63,-.09,1.04,.42,.21,.05),(-.21,.103,1.245,.42,-.3,-1.01),(.335,.123,1.185,.46,.24,.76)]:wad(x,y,z,(a,b,c))
scene.frame_start=1;scene.frame_end=26
for frame,angle,size in [(1,0,.001),(6,0,.001),(15,-.62,.45),(22,-.89,1.04),(26,-.83,1)]:
 lid.rotation_euler.x=angle;lid.keyframe_insert('rotation_euler',frame=frame)
 cash.scale=(size,)*3;cash.keyframe_insert('scale',frame=frame)
scene.frame_set(1)


# Stage for the Blender contact sheet. Game mesh export ignores the studio collection.
group=bpy.data.collections.new('Studio | not exported')
scene.collection.children.link(group)
camera=bpy.data.cameras.new('Catalogue')
cam=bpy.data.objects.new('Catalogue',camera)
group.objects.link(cam);scene.camera=cam
camera.type='ORTHO';camera.ortho_scale=2.95
cam.rotation_euler=(radians(67),0,radians(-25))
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
bpy.ops.wm.save_as_mainfile(filepath=str(out/'HolidayTreasure.blend'),compress=True)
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
with open(out/'HolidayTreasure.sunbeds','wb') as f:
    f.write(b'SUN2'+bytes([len(groups)]))
    for key,parts in groups.items():write_model(f,key,parts)
scene.cycles.device='CPU'
scene.cycles.samples=10 if '--fast' in sys.argv else 40
def render(n):
 scene.render.filepath=str(out/(n+'.png'));bpy.ops.render.render(write_still=True)
render('ChestClosed')
scene.frame_set(26)
scene.view_settings.exposure=-.34
scene.render.film_transparent=True
floor.hide_render=True
cam.rotation_euler=(radians(71),0,radians(12))
cam.location=V((0,0,1.07))+cam.rotation_euler.to_quaternion()@Z*25
camera.ortho_scale=3.04
render('ChestOpen')
