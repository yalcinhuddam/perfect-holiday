using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace HotelPlay.Editor {
    // Each Blender build.py under SunnyLoungers, SunnyBars, WelcomeDesk, BeachFacilities, ArrivalPier, TowelStation, BeachBin and BeachCash writes triangle meshes in Unity
    // coordinates. Import once at edit time, including the two pleated shape keys.
    [ScriptedImporter(2, "sunbeds")]
    public sealed class SunnyLoungerImporter : ScriptedImporter {
        static string Label(BinaryReader reader){
            var s=new StringBuilder();
            byte b;
            while((b=reader.ReadByte())!=0)s.Append((char)b);
            return s.ToString();
        }
        static Vector3 V(BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        public override void OnImportAsset(AssetImportContext ctx){
            const string shader="Assets/Holiday/Beach.shader";
            ctx.DependsOnSourceAsset(shader);
            var mat=new Material(AssetDatabase.LoadAssetAtPath<Shader>(shader)){name="Linen and brass"};
            ctx.AddObjectToAsset("Finish",mat);
            bool bar=Path.GetFileNameWithoutExtension(ctx.assetPath)=="SunnyBars";
            bool desk=Path.GetFileNameWithoutExtension(ctx.assetPath)=="WelcomeDesk";
            bool facilities=Path.GetFileNameWithoutExtension(ctx.assetPath)=="BeachFacilities";
            bool cash=Path.GetFileNameWithoutExtension(ctx.assetPath)=="BeachCash";
            bool pier=Path.GetFileNameWithoutExtension(ctx.assetPath)=="ArrivalPier";
            bool towels=Path.GetFileNameWithoutExtension(ctx.assetPath)=="TowelStation";
            bool bin=Path.GetFileNameWithoutExtension(ctx.assetPath)=="BeachBin";
            bool treasure=Path.GetFileNameWithoutExtension(ctx.assetPath)=="HolidayTreasure";
            bool rides=Path.GetFileNameWithoutExtension(ctx.assetPath)=="BeachRides";
            var all=new GameObject(rides?"BeachRides":treasure?"HolidayTreasure":bin?"BeachBin":towels?"TowelStation":pier?"ArrivalPier":cash?"BeachCash":facilities?"BeachFacilities":desk?"WelcomeDesk":bar?"SunnyBars":"SunnyLoungers");
            using var r=new BinaryReader(File.OpenRead(ctx.assetPath));
            if(Encoding.ASCII.GetString(r.ReadBytes(4))!="SUN2")throw new InvalidDataException("Unknown beach model format");
            int models=r.ReadByte();
            if(models!=(rides?4:facilities?2:(desk||cash||pier||towels||bin||treasure)?1:7))throw new InvalidDataException("Unexpected model count for "+all.name);
            for(int i=0;i<models;i++){
                var id=Label(r);
                var model=new GameObject(id);
                model.SetActive(rides||treasure||bin||towels||facilities||id=="Level1");
                model.transform.SetParent(all.transform,false);
                int count=r.ReadInt32();
                for(int k=0;k<count;k++){
                    string part=Label(r);
                    var position=V(r);
                    int n=r.ReadInt32(),m=r.ReadInt32();
                    bool drape=r.ReadBoolean();
                    var points=new Vector3[n];var normals=new Vector3[n];
                    var colors=new Color32[n];
                    var delta=drape?new Vector3[n]:null;
                    for(int j=0;j<n;j++){
                        points[j]=V(r);normals[j]=V(r);
                        colors[j]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                        if(drape)delta[j]=V(r);
                    }
                    var faces=new int[m];
                    for(int j=0;j<m;j++)faces[j]=r.ReadInt32();
                    var mesh=new Mesh{name=id+" "+part,vertices=points,triangles=faces,normals=normals,colors32=colors};
                    if(drape){
                        for(int j=0;j<n;j++)points[j]+=delta[j];
                        mesh.vertices=points;mesh.RecalculateNormals();
                        var loose=mesh.normals;
                        var bounds=mesh.bounds;
                        for(int j=0;j<n;j++){
                            points[j]-=delta[j];loose[j]-=normals[j];
                        }
                        mesh.vertices=points;mesh.normals=normals;
                        bounds.Encapsulate(mesh.bounds);mesh.bounds=bounds;
                        mesh.AddBlendShapeFrame("Loose",100,delta,loose,null);
                    }
                    ctx.AddObjectToAsset(mesh.name,mesh);
                    void AddPart(){
                        var obj=new GameObject(part);
                        obj.transform.SetParent(model.transform,false);
                        obj.transform.localPosition=position;
                        Renderer renderer;
                        if(drape){
                            var skinned=obj.AddComponent<SkinnedMeshRenderer>();
                            skinned.sharedMesh=mesh;
                            skinned.localBounds=mesh.bounds;
                            renderer=skinned;
                        }else{
                            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                            renderer=obj.AddComponent<MeshRenderer>();
                        }
                        renderer.sharedMaterial=mat;
                        renderer.shadowCastingMode=ShadowCastingMode.Off;
                        renderer.receiveShadows=false;
                        renderer.lightProbeUsage=LightProbeUsage.Off;
                        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                    }
                    AddPart();
                }
            }
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Unexpected trailing model data");
            if(rides){
                foreach(string id in new[]{"Skate","Flamingo","Surf","Cooler"}){
                    var model=all.transform.Find(id);
                    if(!model||!model.Find("Structure"))throw new InvalidDataException("Missing ride "+id);
                    string[] parts=id=="Surf"?new[]{"Jet0","Jet1"}:new[]{"Wheel0","Wheel1","Wheel2","Wheel3"};
                    foreach(var piece in parts)if(!model.Find(piece))throw new InvalidDataException(id+" missing "+piece);
                    if(id=="Cooler"&&!model.Find("Steering"))throw new InvalidDataException("Missing steering stem");
                }
            }else if(treasure){
                foreach(var part in new[]{"Structure","Lid","Cash"})
                    if(!all.transform.Find("Chest/"+part))throw new InvalidDataException("Missing treasure part "+part);
                all.transform.Find("Chest/Cash").gameObject.SetActive(false);
            }else if(bin){
                if(!all.transform.Find("Bin/Structure")||!all.transform.Find("Bin/Pin"))
                    throw new InvalidDataException("Incomplete beach bin");
            }else if(towels){
                if(!all.transform.Find("Rack/Structure")||!all.transform.Find("Rack/Towel"))
                    throw new InvalidDataException("Missing towel rack or pickup");
            }else if(pier){
                foreach(string part in new[]{"Jetty","Railings","Launch","Wake"})
                    if(!all.transform.Find("Level1/"+part))throw new InvalidDataException("Missing pier part "+part);
            }else if(cash){
                foreach(string part in new[]{"Bundle","Coin","Crown","Spark"})
                    if(!all.transform.Find("Level1/"+part))throw new InvalidDataException("Missing currency mesh "+part);
            }else if(facilities){
                foreach(string path in new[]{"Supply/Structure","Restrooms/Structure"})
                    if(!all.transform.Find(path))throw new InvalidDataException("Missing "+path);
                for(int j=0;j<3;j++)
                    foreach(string path in new[]{"Supply/Roll","Restrooms/Lamp","Restrooms/Door"})
                        if(!all.transform.Find(path+j))throw new InvalidDataException("Missing "+path+j);
            }else if(desk){
                if(!all.transform.Find("Level1/Counter")||!all.transform.Find("Level1/Passes"))throw new InvalidDataException("Incomplete welcome desk");
            }else foreach(string id in new[]{"Level1","Level2","Lagoon2","Premium2","Level3","Lagoon3","Premium3"}){
                var model=all.transform.Find(id);
                if(bar){
                    foreach(string part in new[]{"Counter","Canopy","Roof","Stock","Stool","Seat","Blender","Glass"})
                        if(!model||!model.Find(part))throw new InvalidDataException("Missing "+id+" / "+part);
                    continue;
                }
                if(!model||!model.Find("Bed")||!model.Find("Shade")||!model.Find("Table"))
                    throw new InvalidDataException("Incomplete lounger "+id);
                if(id.EndsWith("3"))foreach(string side in new[]{"L","R"}){
                    if(!model.Find("Tie"+side)||!model.Find("Drape"+side))
                        throw new InvalidDataException("Missing curtains "+id);
                }
            }
            ctx.AddObjectToAsset(all.name,all);
            ctx.SetMainObject(all);
        }
    }
}
