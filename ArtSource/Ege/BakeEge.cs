#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Run build.py in Blender first. Place this script in an Editor folder to rebake.
public static class BakeEge {
    public static void Build(){
        const string folder="Assets/Holiday/";
        using var r=new BinaryReader(File.OpenRead("ArtSource/Ege/ege.bin"));
        var template=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"SunnySurf/SunnySurf.prefab");
        var go=UnityEngine.Object.Instantiate(template);
        go.name="Ege";
        var sk=go.GetComponentInChildren<SkinnedMeshRenderer>(true);
        var bones=sk.bones;
        int[] map=new int[r.ReadByte()];
        for(int i=0;i<map.Length;i++){
            string key=r.ReadString();
            map[i]=Array.FindIndex(bones,b=>b&&b.name==key);
        }
        int n=r.ReadInt32();
        int[] tris=new int[r.ReadInt32()];
        Vector3[] v=new Vector3[n],normals=new Vector3[n];
        var colors=new Color32[n];var skin=new BoneWeight[n];
        Vector3 Vec()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        for(int i=0;i<n;i++){
            v[i]=Vec();normals[i]=Vec();
            colors[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
            int a=map[r.ReadByte()],b=map[r.ReadByte()],c=map[r.ReadByte()],d=map[r.ReadByte()];
            var w=new BoneWeight{boneIndex0=Math.Max(0,a),boneIndex1=Math.Max(0,b),boneIndex2=Math.Max(0,c),boneIndex3=Math.Max(0,d),
                weight0=r.ReadSingle(),weight1=r.ReadSingle(),weight2=r.ReadSingle(),weight3=r.ReadSingle()};
            if(a<0||b<0&&w.weight1>0||c<0&&w.weight2>0||d<0&&w.weight3>0)throw new InvalidDataException("Missing bind pose on "+i);
            skin[i]=w;
        }
        for(int j=0;j<tris.Length;j++)tris[j]=r.ReadInt32();
        var mesh=new Mesh{name="Ege",vertices=v,normals=normals,colors32=colors,bindposes=sk.sharedMesh.bindposes,boneWeights=skin,triangles=tris};
        mesh.RecalculateBounds();
        const string path=folder+"Ege.asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing){EditorUtility.CopySerialized(mesh,existing);EditorUtility.SetDirty(existing);}
        else AssetDatabase.CreateAsset(mesh,path);
        sk.sharedMesh=existing?existing:mesh;
        PrefabUtility.SaveAsPrefabAsset(go,folder+"Resources/Ege.prefab",out bool ok);
        UnityEngine.Object.DestroyImmediate(go);
        if(!ok)throw new IOException("Ege prefab");
        AssetDatabase.SaveAssets();
        Debug.Log("EGE baked "+n+" vertices");
    }
}
#endif
