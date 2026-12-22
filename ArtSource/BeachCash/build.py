"""My Perfect Holiday | Cash bundles and tips. Blender 5 --background --factory-startup --python build.py -- --render (use --replace to rebuild). Copy BeachCash.sunbeds into Assets/Holiday/Resources."""
import bpy, math, struct, os, sys, collections
from math import sin,cos,pi,tau,sqrt,radians,exp
from mathutils import Vector as V, Quaternion, Euler
from pathlib import Path
from functools import lru_cache
out=Path(__file__).resolve().parent
if not bpy.app.background or bpy.data.filepath or ((out/"BeachCash.blend").exists() and "--replace" not in sys.argv):
    raise RuntimeError("Copy this generator to an empty directory and run Blender --background --factory-startup --python build.py")
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.view_settings.view_transform='Standard'
scene.render.engine='CYCLES'
scene.cycles.samples=24
scene.cycles.use_denoising=True
scene.render.resolution_x=1400
scene.render.resolution_y=570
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
def spline(pts,t):
    i=min(len(pts)-2,int(t));v=t-i
    a,b,c,d=[V(pts[min(len(pts)-1,max(0,k))]) for k in (i-1,i,i+1,i+2)]
    return b+.5*v*(c-a+v*(2*a-5*b+4*c-d+v*(3*(b-c)+d-a)))
# Individual movable meshes. Blender preview positions are stripped at export.
variant='Level1'
groups={variant:{}}
group=bpy.data.collections.new('Beach currency')
scene.collection.children.link(group)
root=empty(variant,(0,0,0))
leaf='32cb63'; pine='08783e'; lime='a7f568'; mint='e3ffa1'; sun='ffe352'
def dollar(p,q,h,color):
    # Rounded single-stroke dollar monogram with a contrasting bevel.
    coords=[(.231,.269),(.12,.352),(-.102,.348),(-.222,.253),(-.214,.112),(-.06,.03),(.119,-.028),(.224,-.134),(.212,-.263),(.066,-.344),(-.124,-.33),(-.235,-.241)]
    def pt(x,y,z=0):return V(p)+q@V((x*h,y*h,z*h))
    for z,c,r in ((-.032,pine if color==pine else 'c1690a',.098),(.002,color,.082)):
        path=[pt(*spline(coords,i/3),z) for i in range((len(coords)-1)*3+1)]
        tube('Raised dollar',path,h*r,c,7)
        for v in (path[0],path[-1]):ball('Dollar end',v,(h*r,)*3,c,s=8,t=5)
    rod('Dollar stem',pt(0,-.522,-.03),pt(0,.522,-.03),.056*h,color,n=9)
def money():
    part('Bundle')
    # Distinct layers on the edge remain visible from the regular game camera.
    rows=[]
    levels=[(.002,.028),(.009,.011),(.019,0),(.039,0),(.043,.008),(.047,0),(.075,0),(.081,.009),(.086,0),(.116,0),(.123,.004),(.13,.017)]
    for z,u in levels:
        rows.append([V((a.x,a.y,z)) for a in ringxy(.477-u,.27-u,.058-u,4)])
    grid('Print | layered note edges',rows,lambda j,k:[pine,'139154',leaf,'158c47',mint,leaf,pine,mint,leaf,'69ec6a',pine][j],cap=True)
    box('Top note | field',(0,0,.131),(.931,.517,.023),leaf,.053,.01)
    box('Top note | trim',(0,0,.144),(.866,.46,.008),mint,.042,.003,n=3)
    box('Top note | ink',(0,0,.149),(.833,.427,.007),'19af56',.039,.003,n=3)
    for sign in (-1,1):
        for j in (-1,1):
            disc('Rosette',sign*.366,j*.16,.155,.034,.006,mint,12)
        disc('Roundel',sign*.258,0,.154,.121,.008,'0c8947',24)
        disc('Roundel | edge',sign*.258,0,.159,.107,.005,'96f570',24)
        dollar((sign*.258,0,.17),Quaternion((0,0,1),pi/2),.147,pine)
    box('Paper strap',(0,0,.085),(.205,.559,.173),'fff8d6',.022,.02,n=3)
    for sign in (-1,1):
        box('Foil pinstripe',(.083*sign,0,.086),(.013,.562,.176),gold,.005,.005,n=2)
    # Shallow bow of the paper either side of the cinched centre.
    for ob,colors in groups[variant]['Bundle']:
        for v in ob.data.vertices:
            v.co.z+=.021*(abs(v.co.x)/.48)**2*(.62+v.co.y)
        ob.data.update()
def coin(name,r,height,hero):
    part(name)
    n=32
    profile=[(0,.86),(.065,.958),(.16,.995),(.29,1),(.71,1),(.86,.99),(.96,.94),(1,.862),(.925,.805),(.818,.784),(.816,.711)]
    rows=[]
    for z,w in profile:
        rows.append([direction(tau*j/n)*r*w+Z*z*height for j in range(n)])
    grid('Coin | turned gold rim',rows,lambda j,k:[gilt,gold,gold,gilt if k%2 and not hero else gold,gold,gold,sun,gold,gilt,'ffac0f'][j],cap=True)
    if hero:
        disc('Coin | amber face',0,0,height*.81,r*.771,.008,'ffb51b',32)
        dollar((0,0,height*.82+.016),Quaternion(),r*1.194,'fff794')
    else:
        disc('Coin | face',0,0,height*.82,r*.762,.007,'ffcf31',24)
def glint():
    part('Spark')
    points=[(0,0,.18),(0,0,-.18)]
    for i in range(8):
        t=i*pi/4;points.append((cos(t)*(.67 if i%2==0 else .22),sin(t)*(1 if i%2==0 else .22),0))
    faces=[];colors=[]
    for i in range(8):
        a=2+i;b=2+(i+1)%8
        faces.extend([(0,a,b),(1,b,a)]);colors.extend(['ffffed' if i%2 else 'fff499']*2)
    surface('Sun glint',points,faces,colors,flat=True)
money()
coin('Crown',.299,.102,True)
coin('Coin',.207,.085,False)
glint()
# Linked instances make a representative pair of pickups in the studio.
def place(name,coords):
    obj=bpy.data.objects[name]
    for i,(x,y,z,rx,ry,rz,scale) in enumerate(coords):
        dupe=obj
        if i:
            dupe=empty(name+' preview',(0,0,0),root)
            for child in obj.children:
                view=child.copy()
                group.objects.link(view);view.parent=dupe
        dupe.location=(x,y,z)
        dupe.rotation_euler=tuple(map(radians,(rx,ry,rz)))
        dupe.scale=scale if isinstance(scale,tuple) else (scale,)*3
place('Bundle',[(-1.16+.49*(i%3),0,.005+.138*(i//3),0,0,-90,.82) for i in range(4)])
place('Coin',[(.456,0,.006,0,0,0,(.87,.87,1.16))])
place('Crown',[(.456+.392*j,0,.006+(.098 if not j else 0),0,0,0,(.605,.605,.905)) for j in range(3)])
place('Spark',[(.628,-.005,.284,55,0,0,.059),(-.973,-.165,.351,55,0,0,.071)])
# Stage for the Blender contact sheet. Game mesh export ignores the studio collection.
group=bpy.data.collections.new('Studio | not exported')
scene.collection.children.link(group)
camera=bpy.data.cameras.new('Catalogue')
cam=bpy.data.objects.new('Catalogue',camera)
group.objects.link(cam);scene.camera=cam
camera.type='ORTHO';camera.ortho_scale=3.30
cam.rotation_euler=(radians(58),0,0)
cam.location=V((0,0,.151))+cam.rotation_euler.to_quaternion()@Z*25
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
bpy.ops.wm.save_as_mainfile(filepath=str(out/'BeachCash.blend'),compress=True)
# Pack the evaluated Blender data by animated assembly, in Unity coordinates.
from mathutils.bvhtree import BVHTree
def pack(v):return struct.pack('<3f',v.x,v.z,v.y)
def byte(x):return max(0,min(255,round(x)))
def label(s):return s.encode('ascii')+b'\0'
def write_model(f,key,parts):
    points=[];faces=[]
    for idx,objects in enumerate(parts.values()):
        for o,cols in objects:
            m=o.data;n=len(points)
            points.extend(v.co+V((idx*3,0,0)) for v in m.vertices)
            faces.extend(tuple(n+j for j in t.vertices) for t in m.loop_triangles)
    tree=BVHTree.FromPolygons(points,faces,all_triangles=True)
    rays=[V((cos(k*2.4)*sqrt((k+.5)/16),sin(k*2.4)*sqrt((k+.5)/16),sqrt(1-(k+.5)/16))) for k in range(16)]
    print(key,len(points),len(faces),flush=True)
    f.write(label(key));f.write(struct.pack('<I',len(parts)))
    for idx,(name,objects) in enumerate(parts.items()):
        data=bytearray();indices=[];total=0
        shape=False
        f.write(label(name));f.write(pack(V((0,0,0))))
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
                        pos=p+V((idx*3,0,0))+normal*.006
                        ao=1.
                        if name!='Spark' and '--fast' not in sys.argv:
                            q=Z.rotation_difference(normal)
                            for ray in rays:
                                hit,_,_,d=tree.ray_cast(pos,q@ray,.48)
                                if hit is not None and d<.17:ao-=.02*(1-d/.17)
                        data.extend(pack(p)+pack(normal))
                        data.extend(bytes([byte(c*ao) for c in rgb]+[finish]))
                        
                    indices.append(unique[uid])
        assert total<65535
        f.write(struct.pack('<ii?',total,len(indices),shape));f.write(data)
        f.write(struct.pack('<%di'%len(indices),*indices))
with open(out/'BeachCash.sunbeds','wb') as f:
    f.write(b'SUN2'+bytes([len(groups)]))
    for key,parts in groups.items():write_model(f,key,parts)
if '--render' in sys.argv:
    if '--fast' in sys.argv:
        scene.render.resolution_percentage=66
        scene.cycles.samples=4
    scene.render.filepath=str(out/'Catalogue.png')
    bpy.ops.render.render(write_still=True)



    cam.rotation_euler=(radians(50),0,0)
    cam.location=V((0,0,.151))+cam.rotation_euler.to_quaternion()@Z*25
    scene.render.filepath=str(out/'Isometric.png')
    bpy.ops.render.render(write_still=True)
