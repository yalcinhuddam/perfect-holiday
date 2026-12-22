"""My Perfect Holiday | Supply station & WC. Blender 5 --background --factory-startup --python build.py -- --render (use --replace to rebuild). Copy BeachFacilities.sunbeds into Assets/Holiday/Resources."""
import bpy, math, struct, os, sys, collections
from math import sin,cos,pi,tau,sqrt,radians,exp
from mathutils import Vector as V, Quaternion, Euler
from pathlib import Path
from functools import lru_cache
out=Path(__file__).resolve().parent
if not bpy.app.background or bpy.data.filepath or ((out/"BeachFacilities.blend").exists() and "--replace" not in sys.argv):
    raise RuntimeError("Copy this generator to an empty directory and run Blender --background --factory-startup --python build.py")
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.view_settings.view_transform='Standard'
scene.render.engine='CYCLES'
scene.cycles.samples=24
scene.cycles.use_denoising=True
scene.render.resolution_x=1696
scene.render.resolution_y=910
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
def spline(pts,t):
    i=min(len(pts)-2,int(t));v=t-i
    a,b,c,d=[V(pts[min(len(pts)-1,max(0,k))]) for k in (i-1,i,i+1,i+2)]
    return b+.5*v*(c-a+v*(2*a-5*b+4*c-d+v*(3*(b-c)+d-a)))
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
def post(x,y,base,top,r,stations):
    rows=[]
    for h in (base,base+.025,top-.025,top):
        rows.append([V((x,y,h))+direction(tau*j/48)*r*(.912 if j%3==0 else 1) for j in range(48)])
    grid('Reeded sea-green post',rows,aqua,cap=True)
    for h in stations:
        lathe('Ivory cuff',(x,y,h),[(-.056,r*.95),(-.05,r*1.105),(-.04,r*1.15),(.04,r*1.15),(.05,r*1.105),(.056,r*.95)],ivory,20)
        ball('Rivet',(x,y-r*1.15,h),(.025,.018,.025),gold,s=10,t=6)
def foundation(w,d):
    slab('Rounded golden sole',0,0,.056,w,d,.11,wood,.143,.033)
    slab('Lagoon inset',0,0,.151,w-.048,d-.058,.142,jade,.128,.014)
    for i in range(round(w/.066)-5):
        n=round(w/.066)-5
        x=(i-(n-1)/2)*.066
        slab('Reed',x,-d/2+.03,.153,.064,.024,.128,aqua if i%2 else '08a192',.007)
    for sign in [-1,1]:
        slab('Maple corner',sign*(w*.5-.089),0,.155,.16,d-.014,.153,honey,.076,.013)
    slab('Rolled deck edge',0,0,.25,w,d,.085,honey,.147,.027)
    path=[(-.388,.126),(-.293,.146),(-.133,.204),(-.054,.211),(.013,.165),(.078,.167),(.161,.192),(.243,.15),(.386,.127)]
    rows=[]
    for k in range(41):
        x,z=spline(path,k/5)
        r=.002+.022*sin(pi*k/40)**.62
        rows.append([(x,-d*.5+.006+r*cos(a),z+r*sin(a)) for a in (j*tau/8 for j in range(8))])
    grid('Sea foam inlay',rows,cream,cap=True)
def badge(x,y,z):
    axis=(0,-1,0)
    lathe('Gold rim',(x,y,z),[(-.032,.188),(.006,.212),(.021,.209),(.03,.199),(.03,.182)],gold,32,axis)
    lathe('Coral enamel',(x,y,z),[(.021,.185),(.032,.19),(.041,.169)],'ff6042',32,axis)
    shell((x,y-.063,z-.129),.265,pearl)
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
def arch(name,x,y,bottom,width,height,thick,r,c):
    # Outline in x,z, extruded towards the camera with a rolled bevel.
    rows=[]
    for offset,shrink in [(.5,.015),(.39,.003),(.23,0),(-.23,0),(-.39,.003),(-.5,.015)]:
        w=width/2-shrink;h=bottom+height-shrink;radius=r-shrink
        contour=[(-w,bottom+shrink),(w,bottom+shrink)]
        for side in (1,-1):
            for i in range(10):
                a=((1-side)*.5+i/9)*pi/2
                contour.append((side*(w-radius)+radius*cos(a),h-radius+radius*sin(a)))
        rows.append([(x+u,y+offset*thick,z) for u,z in contour])
    grid(name,rows,c,cap=True)
def pictogram(x,y,z,female,scale):
    def p(u,v):return x+scale*u,y,z+scale*v
    ball('Sign | head',p(0,.197),(.068*scale,.018,.068*scale),stamp,s=16,t=9)
    def stroke(a,b,r):
        rod('Sign | stroke',p(*a),p(*b),r*scale,stamp,n=10)
        for t in (a,b):ball('Round caps',p(*t),(r*scale,)*3,stamp,s=8,t=4)
    if female:
        grid('Sign | dress',[[V(p(0,level))+V((a.x, a.y,0)) for a in ringxy(width*scale,.023,.009,2)] for level,width in ((-.094,.1),(-.078,.101),(.084,.05),(.096,.037))],stamp,cap=True)
    else:plate('Sign | shirt',x,y,z+.003*scale,.144*scale,.217*scale,.043,stamp,.026)
    for sign in (-1,1):
        stroke((sign*.036,-.062),(sign*.036,-.23),.027)
        stroke((sign*(.055 if female else .109),.06),(sign*(.144 if female else .111),-.072),.021)
        stroke((sign*.04,.079),(sign*(.066 if female else .1),.068),.028)
def panel(x,y,index):
    sign=-1
    arch('Door | inset',x,y,.298,1.017,1.583,.074,.29,biscuit)
    arch('Door | maple face',x,y+sign*.032,.303,.961,1.55,.046,.27,'ffe7bc')
    for i in (-1.5,-.5,.5,1.5):
        xx=i*.191
        h=1.53-(.061 if abs(i)==1.5 else 0)
        slab('Door | bead',x+xx,y+sign*.055,.316+h/2,.009,.009,h,'f6cf94',.004)
    for i in [-1,1]:
        tube('Hinge trim',[(x+i*.469,y+sign*.051,.323),(x+i*.469,y+sign*.051,1.56)],.012,ivory)
    ball('Brass knob',(x+.348,y+sign*.097,1.017),(.072,.064,.072),gold,s=16,t=9)
    if index==2:
        pictogram(x-.146,y+sign*.074,1.352,False,.87)
        pictogram(x+.146,y+sign*.074,1.352,True,.87)
    else:pictogram(x,y+sign*.074,1.352,index==1,1.)
def roof(x,index):
    tint=red if index==1 else aqua
    shade='da3629' if index==1 else jade
    rise=.53
    # Filled gable inside the two overhanging roof slopes.
    for j in range(15):
        h=.56-abs(j-7)*.068
        slab('Gable | board',x+(j-7)*.091,-.362,2.176+h*.5,.091,.536,h,aqua if j%2 else jade,.008)
        # Arched clearance under the guest side gable.
        cut=.226*max(0,1-((j-7)/5.4)**2)
        slab('Rear gable',x+(j-7)*.091,.271,2.121+(h+cut)*.5,.091,.72,h+.055-cut,jade,.008)
    slab('Lintel',x,-.412,2.177,1.448,.616,.11,ivory,.036)
    for sign in [-1,1]:
        angle=sign*math.atan2(rise,.725)
        q=Euler((0,angle,0)).to_quaternion()
        center=V((x+sign*.3625,0,2.493))
        box('Roof | lining',center,(.906,1.497,.127),shade,.043,.023,3,(0,angle,0))
        for i in range(4):
            v=center+q@V((sign*(i-1.5)*.223,0,.066))
            box('Roof | curved tile',v,(.232,1.472,.109),tint,.042,.038,3,(0,angle,0))
        for j in (-1,1):
            v=center+V((0,(.768+.006*sign)*j,0))
            box('Roof | ivory fascia',v,(.991,.125,.181),ivory,.079,.027,4,(pi/2,angle,0))
    lathe('Maple ridge',(x,-.877,2.775),[(0,.077),(.021,.096),(.061,.098),(.082,.089),(1.61,.089),(1.63,.098),(1.672,.098),(1.692,.081)],honey,24,(0,1,0))
    ball('Ridge button',(x,-.873,2.77),(.085,.03,.085),honey,s=16,t=8)
    badge(x,-.747,2.40)
def build_wc():
    model('Restrooms',1.305)
    foundation(4.454,1.81)
    # The hinged entrance faces the beach walkway, on the negative Y side.
    for i in range(3):
        x=(i-1)*1.45
        slab('Inner wall',x,.58,1.22,1.431,.126,1.92,jade)
        for side in (-1,1):
            slab('Stall divider',x+.63*side,.009,1.092,.185,1.242,2.154,aqua)
            slab('Door jamb',x+.543*side,-.488,1.09,.087,.125,2.17,jade,.018)
            post(x+.606*side,-.641,.29,2.123,.102,(.707,2.046))
        slab('Step',x,-.752,.334,.875,.273,.119,honey,.043)
        plate('Lamp | brass frame',x,-.661,1.997,.472,.14,.069,gold,.068,.016)
        plate('Lamp | recessed gasket',x,-.698,1.997,.427,.109,.026,'493411',.053)
        roof(x,i)
    for side in [-1,1]:flower(1.965*side,-.732,.292,side)
    for i in range(3):
        x=(i-1)*1.45
        part('Door'+str(i),(x-.517,-.616,0))
        panel(x,-.616,i)
        part('Lamp'+str(i),(x,-.715,1.997))
        for s,c,b in [(-1,'28ed69','a5ff98'),(1,'ff2926','ff8662')]:
            plate('Status | lens',x,-.715+s*.011,1.997,.399,.087,.022,c,.043,.01)
            plate('Status | light',x,-.715+s*.022,2.002,.338,.041,.009,b,.02,.004)
        if i==1:anchor.rotation_euler.z=pi
    # Leave headroom above the raised threshold for the full-height Holiday rigs.
    # Extend panels and posts, keeping hardware, signs and roof tiles rigid.
    extra=.80
    for name,objects in groups[variant].items():
        if name.startswith("Lamp"):
            objects[0][0].parent.location.z+=extra
            continue
        for obj,_ in objects:
            if obj.name.startswith(('Door |','Hinge trim','Inner wall','Stall divider','Door jamb','Reeded sea-green post')):
                for v in obj.data.vertices:
                    v.co.z+=extra*max(0,min(1,(v.co.z-.42)/1.13))
            else:
                z=sum(v.co.z for v in obj.data.vertices)/len(obj.data.vertices)
                if name.startswith('Door'):
                    shift=extra*(.44 if obj.name.startswith('Brass knob') else .65)
                elif z>1.6:shift=extra
                else:continue
                for v in obj.data.vertices:v.co.z+=shift
            obj.data.update()
build_wc()

def canopy():
    # A continuous piece of canvas per stripe, from the ridge to the scallop.
    for k in range(7):
        x=(k-3)*.308
        clr='ff594b' if k%2==0 else ivory
        path=[(.54,2.03),(.27,2.057),(-.095,2.04),(-.263,2.011),(-.419,1.955),(-.483,1.884),(-.511,1.792)]
        rows=[]
        for j in range(19):
            t=j/3
            y,z=spline(path,t)
            dy,dz=(spline(path,min(6,t+.02))-spline(path,max(0,t-.02))).normalized()
            rows.append([(x+v.x,y+v.y*dz,z-v.y*dy) for v in ringxy(.155,.039,.033,3)])
        grid('Awning | canvas',rows,clr,cap=True)
        plate('Awning | scallop',x,-.51,1.754,.31,.26,.081,clr,.123,.022)
def basket(x,y,z):
    for k in range(5):
        w=.262+.012*k
        row=[V((x,y,z+k*.066))+v for v in ringxy(w,.234+k*.008,.086,4)]
        tube('Wicker | weft',row,.038,'efa04a' if k%2 else 'd7852d',8,True)
    for n in range(8):
        a=(n-3.5)*.066
        tube('Wicker | warp',[(x+a*(.92+.054*j),y-.237-j*.008+.021*(-1)**(j+n),z+j*.066) for j in range(5)],.024,honey,6)
    tube('Wicker | lip',[V((x,y,z+.324))+v for v in ringxy(.328,.276,.076,5)],.04,honey,9,True)
    slab('Wicker | base',x,y,z,.514,.472,.06,reed)
def roll(i):
    x=(i-1)*.477
    y=-.317
    z=.972
    part('Roll'+str(i),(x,y,z))
    lathe('Paper | rolled tissue',(x,y,z),[(.002,.192),(.006,.206),(.018,.214),(.417,.214),(.43,.21),(.437,.201),(.437,.093),(.435,.081),(.427,.077),(.018,.077)],paper,32)
    lathe('Paper | tube',(x,y,z),[(.387,.081),(.434,.081),(.437,.073),(.435,.064),(.36,.063)],'ae6634',24)
    disc('Paper | core',x,y,z+.372,.064,.015,'552f21')
    rows=[]
    for j in range(11):
        t=j/10
        a=t*1.558-.047
        r=.215+.029*(1-t)**5
        rows.append([(x+sin(a)*r,y-r*cos(a),z-.034+.359*t),(x+sin(a)*r,y-r*cos(a),z+.119+.294*t)])
    grid('Paper | loose tail',rows,'fff4e4',False,invert=True)
def build_depot():
    model('Supply',-2.40)
    foundation(2.11,1.19)
    slab('Maple | backing',0,.486,1.107,1.97,.156,1.696,teak,.044)
    for side in (-1,1):
        slab('Maple | end panel',side*.916,.041,1.05,.13,.91,1.531,honey,.036)
        post(.913*side,-.413,.28,1.64,.098,(.679,1.555))
    slab('Maple | shelf',0,-.052,.925,1.866,1.055,.091,honey,.04)
    slab('Maple | header',0,.123,1.904,2.04,.809,.14,honey,.185,.062)
    plate('Maple | crown',0,.363,2.113,2.002,.225,.118,honey,.155)
    lathe('Sign | arch',(0,.31,2.131),[(-.049,.326),(.021,.35),(.046,.345),(.057,.319)],honey,40,(0,-1,0))
    lathe('Sign | coral',(0,.257,2.131),[(0,.307),(.011,.315),(.026,.291)],'ff6748',40,(0,-1,0))
    shell((0,.173,2.128),.29,pearl)
    canopy()
    for i in range(2):
        z=.427+.254*i
        slab('Terry cloth',-.389,-.052,z,.695,.762,.255,'33d5c1' if i else '05b7b2',.115,.099)
        slab('Towel band',-.348,-.052,z,.263,.777,.165,cream,.097,.019,(0,pi/2,0))
    basket(.401,-.076,.337)
    for i in range(3):roll(i)
build_depot()

# Stage for the Blender contact sheet. Game mesh export ignores the studio collection.
group=bpy.data.collections.new('Studio | not exported')
scene.collection.children.link(group)
camera=bpy.data.cameras.new('Catalogue')
cam=bpy.data.objects.new('Catalogue',camera)
group.objects.link(cam);scene.camera=cam
camera.type='ORTHO';camera.ortho_scale=7.53
cam.rotation_euler=(radians(72),0,0)
cam.location=V((0,0,1.48))+cam.rotation_euler.to_quaternion()@Z*25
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
bpy.ops.wm.save_as_mainfile(filepath=str(out/'BeachFacilities.blend'),compress=True)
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
with open(out/'BeachFacilities.sunbeds','wb') as f:
    f.write(b'SUN2'+bytes([len(groups)]))
    for key,parts in groups.items():write_model(f,key,parts)
if '--render' in sys.argv:
    if '--fast' in sys.argv:
        scene.render.resolution_percentage=66
        scene.cycles.samples=4
    scene.render.filepath=str(out/'Catalogue.png')
    bpy.ops.render.render(write_still=True)



    cam.rotation_euler=(radians(50),0,0)
    cam.location=V((0,0,1.47))+cam.rotation_euler.to_quaternion()@Z*25
    scene.render.filepath=str(out/'Isometric.png')
    bpy.ops.render.render(write_still=True)
