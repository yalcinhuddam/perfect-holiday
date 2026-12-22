using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay
{
    // One mesh per independently moving piece. Lifetime follows each upgrade/preview.
    [RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
    public sealed class CoveMesh : MonoBehaviour
    {
        [System.NonSerialized] public Mesh owned;
        void OnDestroy(){ if(owned) Destroy(owned); }
    }

    public sealed partial class SunnyBeach
    {
        const int Grain=1, Gloss=2, Plank=3;
        const float Tau = PI*2;
        const string Cream="fff3d9",Coral="ff564b",Sun="ffba24",Mint="36ccbb",
          Wood="c47b3b",Oak="edaa60",Ice="fffaf0",Navy="224064",Honey="ffc979",Gold="f8b12e";
        static Vector3 P(float x,float y,float z)=>new(x,y,z);
        static Quaternion Rot(float x=0,float y=0,float z=0)=>Quaternion.Euler(x,y,z);
        static Color Tint(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var color);return color;}
        static Transform Node(Transform root,string name,Vector3 p){
            var v=new GameObject(name).transform;v.SetParent(root,false);v.localPosition=p;return v;
        }
        readonly Dictionary<string,Material> palette=new();
        Material Surface{
            get{
                if(!palette.TryGetValue("Surface",out var mat))
                    palette["Surface"]=mat=new Material(beachShader);
                return mat;
            }
        }

        // Positions and normals are stored in the local frame of each moving assembly.
        sealed class Forms {
            readonly List<Vector3> verts=new(), normals=new();
            readonly List<int> triangles=new();
            readonly List<Color32> pigments=new();
            static readonly Dictionary<string,Color> colors=new();
            public static Color Dye(string c){
                if(!colors.TryGetValue(c,out var v))colors[c]=v=Tint(c);
                return v;
            }
            public int Count=>verts.Count;
            public void Point(Vector3 v,Vector3 n,Color c,float shade=1,int finish=0){
                verts.Add(v);normals.Add(n.normalized);c*=shade;c.a=finish/255f;pigments.Add(c);
            }
            public void Quad(int a,int b,int c,int d){
                triangles.Add(a);triangles.Add(b);triangles.Add(c);
                triangles.Add(c);triangles.Add(d);triangles.Add(a);
            }
            public void Join(int start,int width,bool closed=true){
                for(int j=0;j<width-(closed?0:1);j++){
                    int a=start+j,b=start+(j+1)%width;
                    Quad(a,b,b+width,a+width);
                }
            }
            public void Bake(Transform root,Material mat){
                if(Count==0)return;
                var part=root.gameObject.AddComponent<CoveMesh>();
                var mesh=part.owned=new Mesh{name=root.name};
                if(Count>65534)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetColors(pigments);
                mesh.SetTriangles(triangles,0);mesh.UploadMeshData(true);
                part.GetComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=mat;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }
            // Rounded rectangular sections, with independently controlled plan and edge radii.
            public void Block(Vector3 p,Vector3 size,string color,float radius=.05f,Quaternion rot=default,int finish=0,float edge=-1){
                if(rot==default)rot=Quaternion.identity;
                Vector3 h=size*.5f;
                float r=Min(radius,Min(h.x,h.z)*.998f);
                float e=Min(h.y*.998f,edge<0?r:Min(edge,r));
                var pigment=Dye(color);
                int steps=r>.065f?4:2, width=(steps+1)*4;
                for(int row=0;row<6;row++){
                    float a=row<3?(-2+row)*PI*.25f:(row-3)*PI*.25f;
                    float y=(row<3?-1:1)*(h.y-e)+e*Sin(a);
                    for(int k=0;k<4;k++)for(int j=0;j<=steps;j++){
                        float t=(k+j/(float)steps)*PI*.5f;
                        Vector3 outward=P(Sin(t),0,Cos(t));
                        var q=P((k<2?1:-1)*(h.x-r),y,(k==0||k==3?1:-1)*(h.z-r));
                        Point(p+rot*(q+outward*(r-e+e*Cos(a))),rot*(outward*Cos(a)+Vector3.up*Sin(a)),pigment,row==0?.77f:row==1?.9f:1,finish);
                    }
                    if(row>0)Join(Count-2*width,width);
                    if(row==0||row==5)Cap(Count-width,width,row==0);
                }
            }
            void Cap(int k,int n,bool flip){
                for(int i=1;i<n-1;i++){
                    triangles.Add(k);triangles.Add(k+i+(flip?1:0));triangles.Add(k+i+(flip?0:1));
                }
            }
            public void B(float x,float y,float z,float w,float h,float d,string color,float radius=.05f,int finish=0){
                Block(P(x,y,z),P(w,h,d),color,radius,default,finish);
            }
            public void Ball(Vector3 p,Vector3 radius,string c,Quaternion rot=default,int sides=12,int rings=8,int finish=0){
                if(rot==default)rot=Quaternion.identity;
                var dye=Dye(c);
                for(int j=0;j<=rings;j++){
                    float a=PI*(j/(float)rings-.5f);
                    for(int i=0;i<sides;i++){
                        float t=Tau*i/sides;
                        var u=P(Sin(t)*Cos(a),Sin(a),Cos(t)*Cos(a));
                        var n=P(u.x/radius.x,u.y/radius.y,u.z/radius.z);
                        Point(p+rot*Vector3.Scale(radius,u),rot*n,dye,.94f+.06f*u.y,finish);
                    }
                    if(j>0)Join(Count-2*sides,sides);
                }
            }
            public void Rod(Vector3 from,Vector3 to,float r,string c,float top=-1,int sides=12,int finish=0){
                var delta=to-from;
                if(delta.sqrMagnitude<.0000001f)return;
                if(top<0)top=r;
                var rot=Quaternion.FromToRotation(Vector3.up,delta);
                var dye=Dye(c);
                float e=Min(delta.magnitude*.27f,Min(r,top)*.18f);
                for(int j=0;j<4;j++){
                    bool low=j<2,cap=j==0||j==3;
                    for(int i=0;i<sides;i++){
                        float t=Tau*i/sides;
                        var radial=P(Sin(t),0,Cos(t));
                        var n=cap?Vector3.up*(low?-1:1):radial+Vector3.up*((r-top)/delta.magnitude);
                        Point((low?from:to)+rot*(radial*((low?r:top)-(cap?e:0))+Vector3.up*(cap?0:low?e:-e)),rot*n,dye,j==0?.82f:1,finish);
                    }
                    if(j>0)Join(Count-2*sides,sides);
                    if(cap)Cap(Count-sides,sides,low);
                }
            }
            public void Disc(float x,float y,float z,float r,float h,string c,int sides=20,int finish=0){
                Rod(P(x,y-h*.5f,z),P(x,y+h*.5f,z),r,c,-1,sides,finish);
            }
            public void Ring(Vector3 center,float r,float tube,string c,Quaternion rot=default,string stripe=null,int count=32){
                if(rot==default)rot=Quaternion.identity;
                for(int i=0;i<=count;i++){
                    float t=Tau*i/count;
                    var radial=P(Sin(t),0,Cos(t));
                    var dye=Dye(stripe!=null&&i*16/count%4==0?stripe:c);
                    for(int k=0;k<8;k++){
                        var n=radial*Cos(k*PI/4)+Vector3.down*Sin(k*PI/4);
                        Point(center+rot*(r*radial+tube*n),rot*n,dye);
                    }
                    if(i>0)Join(Count-16,8);
                }
            }
        }
        void Finish(Forms geometry,Transform root)=>geometry.Bake(root,Surface);
        // Local contact patches share one mesh per fixture and disappear with it.
        sealed class Contacts {
            readonly List<Vector3> vertices=new();
            readonly List<Vector2> uv=new();
            readonly List<int> indices=new();
            public void Add(Vector3 p,float w,float d){
                int k=vertices.Count;
                vertices.Add(p+P(-w,0,-d)*.5f);vertices.Add(p+P(-w,0,d)*.5f);
                vertices.Add(p+P(w,0,d)*.5f);vertices.Add(p+P(w,0,-d)*.5f);
                uv.Add(Vector2.zero);uv.Add(Vector2.up);uv.Add(Vector2.one);uv.Add(Vector2.right);
                indices.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            public void Build(SunnyBeach owner,Transform parent){
                var obj=Node(parent,"Contact shading",Vector3.zero).gameObject.AddComponent<CoveMesh>();
                var m=obj.owned=new Mesh { name="Contacts" };
                m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(indices,0);m.UploadMeshData(true);
                obj.GetComponent<MeshFilter>().sharedMesh=m;
                var ren=obj.GetComponent<MeshRenderer>();
                ren.sharedMaterial=owner.Shade;
                ren.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        Material Shade {
            get {
                if(!palette.TryGetValue("shadow",out var mat))
                    palette["shadow"]=mat=new Material(cast.ground){color=new Color(.32f,.13f,.12f,.41f)};
                return mat;
            }
        }
        Transform Shadow(Transform root,Vector3 pos,float w,float d){
            var o=Node(root,"Soft contact",pos+Vector3.up*.049f);
            o.localRotation=Rot(90);o.localScale=P(w,d,1);

            o.gameObject.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var ren=o.gameObject.AddComponent<MeshRenderer>();ren.sharedMaterial=Shade;
            ren.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return o;
        }
    }
}
