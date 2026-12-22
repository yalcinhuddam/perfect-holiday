using UnityEngine;

namespace HotelPlay
{
    public sealed partial class SunnyBeach
    {
        Mesh lagoonMesh;
        Material lagoon;
        Vector3[] shoreline;

        // Flat sand reserved for the later land entrance. No unlock or traffic yet.
        static readonly Vector4 WestReserve=new(-9.14f,-5.51f,2.53f,1.54f);

        void MakeLagoon(Transform parent)
        {
            // Keep the central walkable surface at y=0. Only the outer shelf
            // descends to the water level used by the floating rings.
            var surface=Node(parent,"Lagoon",Vector3.zero);
            lagoon=new Material(Resources.Load<Material>("HolidayLagoon"));
            palette.Add("Lagoon",lagoon);
            lagoon.SetVector("_WestReserve",WestReserve);
            lagoon.SetFloat("_ShoreExtension",ShoreExtension);
            surface.gameObject.AddComponent<MeshRenderer>().sharedMaterial=lagoon;
            lagoonMesh=new Mesh { name="Sand and lagoon" };
            surface.gameObject.AddComponent<MeshFilter>().sharedMesh=lagoonMesh;
            const int width=115;
            int extraRows=Mathf.CeilToInt(ShoreExtension/.375f);
            int depth=67+extraRows;
            shoreline=new Vector3[width*depth];
            var indices=new int[(width-1)*(depth-1)*6];
            int index=0;
            for(int j=0;j<depth;j++)
            for(int i=0;i<width;i++){
                float x=i==0?-160:i==width-1?160:(i-1)*.375f-16;
                float z=j==0?-160:j==depth-1?160:(j-1-extraRows)*.375f-12;
                int k=j*width+i;
                float west=BeachHeight(x-WestReserve.x,z-WestReserve.y,WestReserve.z,WestReserve.w);
                float beach=BeachHeight(x,z+ShoreExtension*.5f,5.26f,7.67f+ShoreExtension*.5f);
                shoreline[k]=new Vector3(x,Mathf.Max(beach,west),z);
                if(i==0||j==0)continue;
                indices[index++]=k-width-1;indices[index++]=k-1;indices[index++]=k;
                indices[index++]=k-width-1;indices[index++]=k;indices[index++]=k-width;
            }
            lagoonMesh.vertices=shoreline;
            lagoonMesh.triangles=indices;
        }

        static float BeachHeight(float x,float z,float halfX=5.26f,float halfZ=7.67f)
        {
            float dx=Mathf.Max(0,Mathf.Abs(x)-halfX);
            float dz=Mathf.Max(0,Mathf.Abs(z)-halfZ);
            // A shallow slope keeps the far foam line visible at the 40 degree camera pitch.
            float t=Mathf.InverseLerp(1.46f,3.69f,Mathf.Sqrt(dx*dx+dz*dz));
            return Mathf.SmoothStep(0,-.32f,t);
        }

        void ShowEastShore()
        {
            lagoon.SetFloat("_East",Span);
            for(int i=0;i<shoreline.Length;i++){
                var p=shoreline[i];
                shoreline[i].y=Mathf.Max(p.y,BeachHeight(p.x-Span,p.z));
            }
            lagoonMesh.vertices=shoreline;
            lagoonMesh.RecalculateBounds();
        }
    }
}
