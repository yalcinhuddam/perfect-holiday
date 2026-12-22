using UnityEditor;
using UnityEngine;

namespace HotelPlay.Editor {
    // Preview any finish, including Premium 1, without touching the active level or player save.
    public sealed class LoungerGallery : EditorWindow {
        static readonly string[] Variants={
            "Level1","Level2","Lagoon2","Premium2","Level3","Lagoon3","Premium3"
        };
        PreviewRenderUtility preview;
        GameObject specimen;
        int variant;
        float pitch=40,yaw;
        [MenuItem("Tools/My Perfect Holiday/Lounger Gallery")]
        static void Open(){
            var window=GetWindow<LoungerGallery>("Şezlonglar");
            window.minSize=new Vector2(420,480);
        }
        void OnDisable(){
            preview?.Cleanup();
            preview=null;
            specimen=null;
        }
        void Select(){
            OnDisable();
            var collection=Resources.Load<GameObject>("SunnyLoungers");
            if(!collection)return;
            preview=new PreviewRenderUtility();
            specimen=Instantiate(collection.transform.Find(Variants[variant]).gameObject);
            specimen.hideFlags=HideFlags.HideAndDontSave;
            preview.AddSingleGO(specimen);
            specimen.SetActive(true);
            var camera=preview.camera;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.99f,.845f,.66f);
            camera.nearClipPlane=.1f;
            camera.farClipPlane=40;
            camera.fieldOfView=17;
        }
        void OnGUI(){
            int next=GUILayout.SelectionGrid(variant,Variants,4);
            if(next!=variant||!specimen){variant=next;Select();}
            if(!specimen){EditorGUILayout.HelpBox("SunnyLoungers yüklenemedi.",MessageType.Error);return;}
            pitch=EditorGUILayout.Slider("Eğim",pitch,10,85);
            yaw=EditorGUILayout.Slider("Dönüş",yaw,-180,180);
            var area=GUILayoutUtility.GetRect(1,10000,1,10000,GUILayout.ExpandHeight(true));
            if(Event.current.type!=EventType.Repaint||area.width<1||area.height<1)return;
            var cam=preview.camera;
            Quaternion look=Quaternion.Euler(pitch,yaw,0);
            cam.transform.SetPositionAndRotation(new Vector3(0,1.53f,.15f)-look*Vector3.forward*(20*Mathf.Max(1,area.height/area.width)),look);
            preview.BeginPreview(area,GUIStyle.none);
            cam.Render();
            GUI.DrawTexture(area,preview.EndPreview(),ScaleMode.StretchToFill,false);
        }
    }
}
