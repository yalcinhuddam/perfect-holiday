"""Ege • Sunny Beach supply crew. Blender 5, run in background from this directory."""
import bpy,bmesh,math,os,struct,sys
from math import *
from mathutils import Vector as V,Matrix,Quaternion
from pathlib import Path
root=Path(__file__).resolve().parent
source=Path('/Volumes/Resources/projects/my-perfect-holiday/ArtSource/SunnySurf/Sunny-Surf.blend')
if (root.parent/'SunnySurf/Sunny-Surf.blend').is_file():source=root.parent/'SunnySurf/Sunny-Surf.blend'
bpy.ops.wm.open_mainfile(filepath=str(source),load_ui=False,use_scripts=False)
scene=bpy.context.scene
rig=next(o for o in scene.objects if o.type=='ARMATURE')
rig.name='Ege  |  Rig'
mat=bpy.data.materials['Vinyl • matte']
def color(c):
 return [int(c[i:i+2],16)/255 for i in (0,2,4)]+[1.]
sun='ffbe00';lemon='ffc600'; sea='04b9ae';deep='008783'; navy='233861';rim='2f4977';pearl='fff8e3';skin='f49546'
def pigment(o,fn):
 a=o.data.attributes['Pigment']
 for v,d in zip(o.data.vertices,a.data):
  rgb=''.join('%02x'%round(x*255) for x in d.color_srgb[:3])
  c=fn(rgb,v)
  if c:d.color_srgb=color(c)
def mirror(o):
 for v in o.data.vertices:v.co.x*=-1;v.co.y*=-1
 for g in o.vertex_groups:g.name=g.name.replace("Left","Right")
def tan(s):
 return ''.join('%02x'%round(int(s[i*2:i*2+2],16)*k) for i,k in enumerate((.96,.925,.92)))
for o in list(scene.objects):
 if o.type!='MESH':continue
 n=o.name
 if n.startswith(('Aloha','Camp','Shirt','Crop • crown','Crop • wave','Crop • whorl','Crop • sides')):
  bpy.data.objects.remove(o,do_unlink=True);continue
 if n.startswith(('Face','Smile','Crop')):
  for v in o.data.vertices:
   v.co.x*=1.12;v.co.z=1.29+(v.co.z-1.29)*1.064;v.co.y*=.974
   if n.startswith('Crop') and v.co.y>.07:v.co.y=.07+(v.co.y-.07)*.82
  if n=='Face':pigment(o,lambda c,v:tan(c))
  if n.startswith('Smile'):
   for v in o.data.vertices[1048:1246]:v.co=V((0,-.251,1.472))+(v.co-V((0,-.251,1.472)))*1.35
   pigment(o,lambda c,v:'251721' if v.index<300 or 524<=v.index<824 else tan(c) if 1048<=v.index<1246 else None)
 if n.startswith('Beach slides'):
  pigment(o,lambda c,v: {'17243c':deep,'1b2a46':sea if v.index>=1638 else '039b95','ff6837':lemon}.get(c,tan(c)))
 if n.startswith(('Leg','Sculpt • arms')):pigment(o,lambda c,v:tan(c))
 if n.startswith(('Sculpt • sleeve','Yoke')):
  o.data.materials.clear();o.data.materials.append(mat)
  if 'edge' in n:
   for v in o.data.vertices:v.co.x=copysign(.425-(.425-abs(v.co.x))*1.7,v.co.x);v.co.y*=1.045;v.co.z=1.105+(v.co.z-1.105)*1.042
  pigment(o,lambda c,v:sea if 'edge' in n else sun)
 if 'watch' in n:
  mirror(o);pigment(o,lambda c,v:{'655561':'3d5673','fff9eb':'91cdd2'}.get(c, None))
 if n.startswith('Neck'):
  pigment(o,lambda c,v:tan(c) if v.index<192 else sun)
 if n.startswith(('Shorts','Chinos','Rolled')):
  pigment(o,lambda c,v:rim if 'Rolled' in n else navy)
  if not n.startswith('Chinos'):
   for v in o.data.vertices:
    v.co.z=.73+(v.co.z-.73)*1.115
    v.co.y*=1.055;v.co.x*=1.045
gear=bpy.data.collections.new("Ege | uniform & cap")
scene.collection.children.link(gear)
def part(name,verts,faces,c,bone='Head',sub=0):
 me=bpy.data.meshes.new(name)
 me.from_pydata(verts,[],faces);me.update()
 bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
 o=bpy.data.objects.new(name,me);gear.objects.link(o);me.materials.append(mat)
 a=me.color_attributes.new(name="Pigment",domain='POINT',type='FLOAT_COLOR')
 for v,d in zip(me.vertices,a.data):
  d.color_srgb=color(c(v.co) if callable(c) else c)
  weights=bone(v.co) if callable(bone) else {bone:1}
  for key,w in weights.items():
   if w>0:(o.vertex_groups.get(key) or o.vertex_groups.new(name=key)).add([v.index],w,'REPLACE')
 for p in me.polygons:p.use_smooth=True
 if sub:
  m=o.modifiers.new("Soft edge","SUBSURF");m.levels=sub;m.render_levels=sub
 o.parent=rig
 m=o.modifiers.new('Sunny Beach skeleton','ARMATURE');m.object=rig
 return o
def loft(n,rows,c,bone='Head',sub=0):
 l=len(rows[0]);h=len(rows)
 fs=[(j*l+i,j*l+(i+1)%l,(j+1)*l+(i+1)%l,(j+1)*l+i) for j in range(h-1) for i in range(l)]
 fs.extend((tuple(range(l-1,-1,-1)),tuple(range((h-1)*l,h*l))))
 return part(n,[v for r in rows for v in r],fs,c,bone,sub)
def sp(a,p):return copysign(abs(a)**p,a)
def circle(k=24):return [2*pi*j/k for j in range(k)]
def puff(n,center,r,c,b='Head',angle=0,powr=1,k=16,segments=10,axis='Y'):
 q=Matrix.Rotation(angle,3,axis)
 rows=[]
 for i in range(segments+1):
  t=pi*((.001 if not i else segments-.001 if i==segments else i)/segments-.5)
  rows.append([V(center)+q@V((r[0]*sp(cos(a)*cos(t),powr),r[1]*sp(sin(a)*cos(t),powr),r[2]*sp(sin(t),powr))) for a in circle(k)])
 return loft(n,rows,c,b)
def lock(n,data,col,normal=(0,1,0),bone='Head',k=12):
 points=[V(p[:3]) for p in data];rows=[]
 for i,pt in enumerate(points):
  tangent=(points[min(i+1,len(points)-1)]-points[max(0,i-1)]).normalized()
  axis=tangent.cross(V(normal)).normalized();side=axis.cross(tangent)
  radius=data[i][3]
  rows.append([pt+axis*(radius*cos(t))+side*(radius*(data[i][4] if len(data[i])>4 else .8)*sin(t)) for t in circle(k)])
 return loft(n,rows,col,bone,1)
def fabric(v):
 a=max(0,min(1,(v.z-.765)/.13));b=max(0,min(1,(v.z-.889)/.125));c=max(0,min(1,(v.z-1.03)/.11))
 return {'Hips':1-a,'Spine':a*(1-b),'Spine1':b*(1-c),'Spine2':c}
body=[(.691,.223,.168),(.695,.235,.176),(.71,.238,.177),(.75,.232,.173),(.83,.216,.159),(.93,.209,.156),(1.025,.218,.164),(1.107,.232,.161),(1.156,.233,.141),(1.19,.201,.116),(1.212,.132,.095)]
def rad(z):
 for a,b in zip(body,body[1:]):
  if z<=b[0]:
   f=max(0,(z-a[0])/(b[0]-a[0]));return a[1]*(1-f)+b[1]*f,a[2]*(1-f)+b[2]*f
 return body[-1][1:]
def surf(x,z):
 w,d=rad(z);return d*sqrt(max(0,1-(x/w)**2))
loft('Sunrise polo', [[(w*cos(t),d*sin(t),z) for t in circle(36)] for z,w,d in body],sun,fabric,1)
loft('Ribbed collar', [[(w*cos(t),d*sin(t),z+.023*sin(t)) for t in circle(32)] for z,w,d in [(1.16,.149,.117),(1.17,.156,.132),(1.209,.132,.114),(1.232,.12,.109)]],sea,'Spine2',1)
puff('Placket',(0,-.162,1.088),(.03,.009,.075),'ed9c05',fabric,powr=.32)
for i in range(1):puff('Pearl button',(0,-.173,1.048+i*.051),(.009,.005,.009),pearl,fabric,k=10)
for sign in [-1,1]:
 pts=[(.045,-.162,1.149),(.085,-.11,1.214),(.124,-.083,1.219),(.175,-.104,1.151),(.102,-.151,1.123)]
 pts=[(sign*x,y,z) for x,y,z in pts]
 o=loft('Polo | lapel',[pts,[(x,y-.015,z+.001) for x,y,z in pts]],sea,'Spine2')
 m=o.modifiers.new('Rounded corners','BEVEL');m.width=.008;m.segments=3;o.modifiers.move(1,0)
 # ribbed cargo pockets
 b='LeftUpLeg' if sign==1 else 'RightUpLeg'
 for z,w,d,h in [(.602,.027,.079,.063),(.658,.031,.085,.023)]:
  puff('Cargo | pocket flap' if z>.62 else 'Cargo | pocket',(sign*.218,-.062,z),(w,d,h),rim if z>.62 else '293f69',b,-sign*.36,.34,16,10,'Z')
def logo(n,x,z,size,sign):
 for i in range(-2,3):
  a=i*.425;rows=[]
  for h,width in [(0,.035),(.12,.064),(.51,.15),(.78,.19),(.94,.134),(1,.02)]:
   h*=1-abs(i)*.065
   row=[]
   for t in circle(12):
    u=width*cos(t)
    X=x+size*(.041*i+sin(a)*h+cos(a)*u)
    Z=z+size*(cos(a)*h-sin(a)*u)
    Y=sign*(surf(X,Z)+.0037+size*.04*sin(t))
    row.append((X,Y,Z))
   rows.append(row)
  loft(n+' | fan',rows,pearl,fabric,1)
 puff(n+' | foot',(x,sign*(surf(x,z)+.004),z-.048*size),(size*.28,.005,.06*size),pearl,fabric)
logo("Chest shell",.106,1.014,.081,-1)
logo("Back shell",0,.907,.178,1)


loft('Polo | neckline',[[(-.076,-.137-d,1.211),(.076,-.137-d,1.211),(0,-.191-d,1.09)] for d in (0,.01)],skin,'Spine2')
for sign in (-1,1):
 lock('Polo | binding',[(sign*.071,-.137,1.2,.012),(sign*.048,-.172,1.156,.014),(0,-.199,1.09,.008)],deep if sign<0 else lemon,bone='Spine2')
for sign in (-1,1):
 puff('Eye | sparkle',(sign*.087-.006,-.26,1.534+sign*.005),(.005,.006,.008),'ffffff',k=10,segments=6)
 def curl(data,c):
  lock('Cocoa | wave',[(x*sign,y,z,r) for x,y,z,r in data],c)
 curl([(.12,-.137,1.71,.024),(.194,-.162,1.626,.055),(.235,-.148,1.591,.048),(.292,-.123,1.59,.023),(.306,-.106,1.62,.002)],'652f1d')
 curl([(.12,-.165,1.737,.019),(.167,-.198,1.706,.052),(.219,-.199,1.639,.045),(.268,-.176,1.663,.03),(.291,-.17,1.678,.002)],'79381b')
 curl([(.194,.01,1.67,.04),(.225,.023,1.557,.052),(.254,.04,1.514,.03),(.27,.03,1.533,.003)],'532716')
 for i in range(3):
  a=.49*i+.22
  puff('Nape',(sign*.165*sin(a),.155*cos(a)+.023,1.402+.029*i),(.087,.076,.072),'502312',angle=sign*.2)
lock('Cocoa | fringe',[(-.117,-.129,1.731,.018),(-.08,-.211,1.734,.055),(.006,-.253,1.683,.062),(.038,-.269,1.637,.046),(.02,-.282,1.597,.027),(-.018,-.28,1.586,.002)],'753518')
def dome(a,t,off=0):
 return V(((.271+off)*cos(a)*cos(t),(.296+off)*sin(a)*cos(t)+.01,1.666+(.243+off)*sin(t)-.055*sin(a)*cos(t)))
loft('Cap | crown',[[dome(a,t) for a in circle(48)] for t in [-.042,-.034,.012,.22,.42,.64,.85,1.04,1.24,1.42,1.56]],lemon,sub=1)
for a in circle(6):
 lock('Cap | stitched panel',[(*dome(a,t,.0006),.00165) for t in [0,.18,.36,.54,.72,.9,1.08,1.26,1.44,1.54]],'f9af06',(-sin(a),cos(a),0),k=6)
puff('Cap | button',(0,.01,1.909),(.026,.026,.012),sun)
rows=[]
for i in range(21):
 a=(i-10)*.154;x=.249*sin(a);y=.155+.158*cos(a)
 rows.append([(x,y+.19*cos(a)*sp(cos(t),.45),1.638-.05*(y+.19*cos(a)*sp(cos(t),.45))-.033*sin(a)**2+.012*sp(sin(t),.56)) for t in circle(16)])
loft('Cap | visor',rows,lemon,sub=1)
def crown(x,z,d=0):
 t=asin((z-1.718)/.214)
 return .01-.296*sqrt(max(0,cos(t)**2-(x/.271)**2))-d
rows=[]
for i in range(-12,13):
 a=i*.126;x=.102*sin(a);h=.043*cos(a)**.69
 rows.append([(x,crown(x,1.750+h*sp(cos(t),.64),.005+.012*sin(t)),1.750+h*sp(cos(t),.64)) for t in circle(20)])
loft('Cap | arch',rows,'5e2b17',sub=1)
lock('Cap | binding',[(.104*sin(a),crown(.104*sin(a),1.752+.046*cos(a)**.69,.01),1.752+.046*cos(a)**.69,.005) for a in [i*.13 for i in range(-12,13)]],sun)
loft('Cap | adjuster',[[(x,crown(x,1.728,.015+.007*sp(sin(t),.3)),1.727+.024*sp(cos(t),.31)) for t in circle(16)] for x in [i*.011 for i in range(-10,11)]],sea,sub=1)
for i in [-2,-1,0,1,2]:
 x=.036*i;puff('Cap | eyelets',(x,crown(x,1.728,.022),1.728),(.005,.003,.005),deep,k=10,segments=6)
for o in gear.objects:
 if o.name.startswith('Cap'):
  for v in o.data.vertices:v.co.z+=-.137*v.co.y-.014
scene.view_settings.exposure=-.08
scene.view_settings.look='AgX - Medium High Contrast'
cam=scene.camera=bpy.data.objects['01 Front']
def view(x,y,z):
 cam.location=(x,y,z)
 cam.rotation_euler=(V((0,0,.955))-cam.location).to_track_quat('-Z','Y').to_euler()
 cam.data.type='ORTHO';cam.data.ortho_scale=2.11
view(-3.2,-9,2.2)
scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=24;scene.cycles.use_denoising=True
scene.render.film_transparent=False;scene.render.resolution_x=470;scene.render.resolution_y=780;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
bpy.context.preferences.filepaths.save_version=0
scene.render.filepath='//front.png'
bpy.ops.wm.save_as_mainfile(filepath=str(root/"Ege.blend"),compress=True)
for name,coords in [('front',(-3.2,-9,2.2)),('back',(4,9,3.2))]:
 view(*coords)
 scene.render.filepath=str(root/(name+'.png'));bpy.ops.render.render(write_still=True)

# Optional presentation pose. The paper prop is excluded from the Unity skin.
rig.animation_data_clear()
rig.data.pose_position="POSE"
for side,s in [('Left',1),('Right',-1)]:
 for bone,nextbone,to in [('Arm','ForeArm',(.309*s,-.064,.861)),('ForeArm','Hand',(.152*s,-.253,.867))]:
  p=rig.pose.bones[side+bone];q=rig.pose.bones[side+nextbone]
  origin=p.head.copy()
  r=(q.head-origin).rotation_difference(V(to)-origin)
  p.matrix=Matrix.Translation(origin)@r.to_matrix().to_4x4()@Matrix.Translation(-origin)@p.matrix
  bpy.context.view_layer.update()
  print(side,bone,list(q.head))
 p=rig.pose.bones[side+'Hand']
 origin=p.head.copy();end=p.matrix.to_3x3()@rig.data.bones[side+'Hand'].matrix_local.to_3x3().inverted()@V((s,0,0))
 r=end.rotation_difference(V((-s,-.76,-.25)))
 p.matrix=Matrix.Translation(origin)@r.to_matrix().to_4x4()@Matrix.Translation(-origin)@p.matrix
 bpy.context.view_layer.update()
rows=[[(r*cos(t),-.309+r*sin(t),z) for t in circle(36)] for r,z in [(.044,.866),(.092,.866),(.094,.869),(.094,1.023),(.092,1.026),(.044,1.026),(.041,1.023),(.041,.868)]]
roll=part('Reference only | paper',sum(rows,[]),[(36*j+i,36*j+(i+1)%36,36*((j+1)%8)+(i+1)%36,36*((j+1)%8)+i) for j in range(8) for i in range(36)],lambda v:'a27344' if v.z<1.025 and v.z>.867 and abs(v.x)<.043 and (v.y+.309)**2+v.x**2<.0018 else 'fff9f3','Hips')
roll.modifiers.clear()
view(-4,-9,2.45);scene.render.filepath=str(root/'carry.png');bpy.ops.render.render(write_still=True)
print("poseafter",rig.pose.bones["LeftHand"].head)
bpy.data.objects.remove(roll,do_unlink=True)

# Emit a compact rest mesh for the matching Holiday bindposes, never an animation override.
rig.data.pose_position='REST'
for o in scene.objects:
 if o.type=='MESH':
  for md in o.modifiers:
   if md.type=='SUBSURF':
    md.levels=1
    md.show_viewport=o.name.startswith(('Cocoa','Face','Polo','Sunrise','Ribbed'))
bpy.context.view_layer.update()
deps=bpy.context.evaluated_depsgraph_get()
bones=[b.name for b in rig.data.bones]
vs=bytearray();ts=[];offset=0
for o in scene.objects:
 if o.type!='MESH':continue
 ob=o.evaluated_get(deps)
 me=ob.to_mesh(preserve_all_data_layers=True,depsgraph=deps)
 attrs=me.attributes['Pigment'].data
 groups=[bones.index(g.name) if g.name in bones else -1 for g in o.vertex_groups]
 for v,d in zip(me.vertices,attrs):
  w=sorted([(g.weight,groups[g.group]) for g in v.groups if groups[g.group]>=0 and g.weight>0],reverse=True)[:4]
  assert w,(o.name,v.index,groups)
  w+=[(0.,0)]*(4-len(w));total=sum(x for x,k in w)
  rgb=[max(0,min(255,round(a*255))) for a in d.color_srgb[:3]]
  vs.extend(struct.pack('<6f8B4f',*(-v.co),*(-v.normal),*rgb,0,*[k for x,k in w],*[x/total for x,k in w]))
 me.calc_loop_triangles()
 for t in me.loop_triangles:ts.extend(offset+i for i in reversed(t.vertices))
 offset+=len(me.vertices)
 ob.to_mesh_clear()
with (root/'ege.bin').open('wb') as f:
 f.write(bytes([len(bones)]))
 for b in bones:f.write(bytes([len(b.encode())])+b.encode())
 f.write(struct.pack('<ii',offset,len(ts)));f.write(vs);f.write(struct.pack('<%di'%len(ts),*ts))
print('EGE',offset,len(ts)//3)
