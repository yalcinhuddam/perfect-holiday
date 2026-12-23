using UnityEngine;

namespace HotelPlay
{
    public sealed partial class SunnyBeach
    {
        Mesh lagoonMesh;
        Material lagoon;
        Vector3[] shoreline;

        // Flat sand reserved for the later land entrance. No unlock or traffic yet.
        // Hotel 1 floor bounds (centre XZ and half extents, in metres).
        // Inset the shader core by its foam radius, so the waterline follows the plan.
        const float FoamRadius=1.76f;
        static Vector4 Shelf(float x,float z,float w,float h)=>new(x,z,w-FoamRadius,h-FoamRadius);
        // Overlap the interior edges only. Disjoint foam bands would cut across
        // the main path at Z=7.6 and both storage/lobby junctions.
        static readonly Vector4 WestReserve=Shelf(-12.165f,-3.65f,6.385f,3.5f);
        static readonly Vector4 SupplyWing=Shelf(12.165f,-3.65f,6.385f,3.5f);
        static readonly Vector4 LobbyShelf=Shelf(0,2.157f,9.75f,9.443f);
        static Vector4 Rows(bool expanded){
            float depth=expanded?Span*2:Span;
            return Shelf(0,ZoneStart+depth/2,11.25f,depth/2);
        }
        static float ShelfHeight(float x,float z,Vector4 area)=>BeachHeight(x-area.x,z-area.y,area.z,area.w);
        void MakeLagoon(Transform parent)
        {
            // Keep the central walkable surface at y=0. Only the outer shelf
            // descends to the water level used by the floating rings.
            var surface=Node(parent,"Lagoon",Vector3.zero);
            lagoon=new Material(Resources.Load<Material>("HolidayLagoon"));
            palette.Add("Lagoon",lagoon);
            lagoon.SetVector("_WestReserve",WestReserve);
            lagoon.SetVector("_Lobby",LobbyShelf);
            lagoon.SetVector("_Rows",Rows(false));
            lagoon.SetVector("_Coral",LobbyShelf);
            lagoon.SetVector("_OuterLeft",LobbyShelf);lagoon.SetVector("_OuterRight",LobbyShelf);
            lagoon.SetVector("_SupplyWing",SupplyWing);
            surface.gameObject.AddComponent<MeshRenderer>().sharedMaterial=lagoon;
            lagoonMesh=new Mesh { name="Sand and lagoon" };
            surface.gameObject.AddComponent<MeshFilter>().sharedMesh=lagoonMesh;
            const int width=205,depth=208;
            Vector4 rows=Rows(false);
            shoreline=new Vector3[width*depth];
            var indices=new int[(width-1)*(depth-1)*6];
            int index=0;
            for(int j=0;j<depth;j++)
            for(int i=0;i<width;i++){
                float x=i==0?-160:i==width-1?160:(i-1)*.375f-38;
                float z=j==0?-160:j==depth-1?160:(j-1)*.375f-16;
                int k=j*width+i;
                float lobby=Mathf.Max(ShelfHeight(x,z,LobbyShelf),ShelfHeight(x,z,rows));
                float wings=Mathf.Max(ShelfHeight(x,z,WestReserve),ShelfHeight(x,z,SupplyWing));
                shoreline[k]=new Vector3(x,Mathf.Max(lobby,wings),z);
                if(i==0||j==0)continue;
                indices[index++]=k-width-1;indices[index++]=k-1;indices[index++]=k;
                indices[index++]=k-width-1;indices[index++]=k;indices[index++]=k-width;
            }
            lagoonMesh.vertices=shoreline;
            lagoonMesh.triangles=indices;
        }

        static float BeachHeight(float x,float z,float halfX,float halfZ)
        {
            float dx=Mathf.Max(0,Mathf.Abs(x)-halfX);
            float dz=Mathf.Max(0,Mathf.Abs(z)-halfZ);
            // A shallow slope keeps the far foam line visible at the 40 degree camera pitch.
            float t=Mathf.InverseLerp(1.46f,3.69f,Mathf.Sqrt(dx*dx+dz*dz));
            return Mathf.SmoothStep(0,-.32f,t);
        }

        void ShowEastShore()=>ExtendShore("_Rows",Rows(true));
        void ExtendShore(string key,Vector4 rows)
        {
            lagoon.SetVector(key,rows);
            for(int i=0;i<shoreline.Length;i++){
                var p=shoreline[i];
                shoreline[i].y=Mathf.Max(p.y,ShelfHeight(p.x,p.z,rows));
            }
            lagoonMesh.vertices=shoreline;
            lagoonMesh.RecalculateBounds();
        }
    }
}
