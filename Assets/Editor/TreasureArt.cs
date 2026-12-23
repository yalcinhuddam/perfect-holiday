using UnityEditor;
using UnityEngine;
using System.IO;

// Bake just the popup, so the rest of the concept sheet never ships in Resources.
public static class TreasureArt {
    const string PanelPath="Assets/Holiday/Resources/TreasurePanel.png";
    [MenuItem("Holiday/Art/Rebuild treasure panel")]
    public static void Bake(){
        var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
        if(!source.LoadImage(File.ReadAllBytes("ArtSource/Treasure/Concept.png"))||source.width!=1536||source.height!=1024)
            throw new InvalidDataException("Expected the approved 1536 x 1024 treasure sheet");
        var panel=new Texture2D(476,684,TextureFormat.RGBA32,false);
        var pixels=source.GetPixels32();
        // Four rounded silhouettes in concept coordinates. Keep the original printed
        // +500 for that offer. The game draws a live amount over it for other tiers.
        for(int j=0;j<panel.height;j++)for(int i=0;i<panel.width;i++){
            int x=1043+i,y=226+j;
            var c=pixels[(1023-y)*source.width+x];
            float d=Mathf.Min(Rounded(x,y,1279,580,233.5f,327,60),
                              Rounded(x,y,1280,277,186,46,46));
            d=Mathf.Min(d,Vector2.Distance(new(x,y),new(1485.5f,260))-31.5f);
            c.a=(byte)Mathf.RoundToInt(255*Mathf.Clamp01(.5f-d));
            panel.SetPixel(i,panel.height-1-j,c);
        }
        panel.Apply();
        File.WriteAllBytes(PanelPath,panel.EncodeToPNG());
        Object.DestroyImmediate(source);Object.DestroyImmediate(panel);
        AssetDatabase.ImportAsset(PanelPath,ImportAssetOptions.ForceSynchronousImport);
        var t=(TextureImporter)AssetImporter.GetAtPath(PanelPath);
        t.textureCompression=TextureImporterCompression.Uncompressed;
        t.mipmapEnabled=false;t.npotScale=TextureImporterNPOTScale.None;
        t.alphaIsTransparency=true;t.wrapMode=TextureWrapMode.Clamp;
        t.SaveAndReimport();
    }
    static float Rounded(float x,float y,float cx,float cy,float w,float h,float r){
        float a=Mathf.Abs(x-cx)-w+r,b=Mathf.Abs(y-cy)-h+r;
        return new Vector2(Mathf.Max(0,a),Mathf.Max(0,b)).magnitude+Mathf.Min(Mathf.Max(a,b),0)-r;
    }
}
