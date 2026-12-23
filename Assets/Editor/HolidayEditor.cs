using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using HotelPlay;

[InitializeOnLoad]
public static class HolidayEditor {
    const string Path="Assets/Holiday/SunnyBeach.unity";
    static HolidayEditor(){
        EditorApplication.playModeStateChanged+=state=>{
            if(state==PlayModeStateChange.EnteredEditMode && SessionState.GetBool("SunnyBeach.check",false)){
                SessionState.SetBool("SunnyBeach.check",false);
                EditorApplication.Exit(SessionState.GetInt("SunnyBeach.exit",1));
            }
        };
    }
    [MenuItem("Tools/My Perfect Holiday/Play Sunny Beach")]
    public static void Open(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(Path);EditorApplication.EnterPlaymode();
    }
    [MenuItem("Tools/My Perfect Holiday/Reset Sunny Beach")]
    static void Reset(){
        if(!EditorApplication.isPlayingOrWillChangePlaymode&&EditorUtility.DisplayDialog("Sunny Beach","Bu koyun kayıtlı ilerlemesi silinsin mi?","Sıfırla","Vazgeç")){
            PlayerPrefs.DeleteKey(SunnyBeach.SaveKey);PlayerPrefs.Save();
        }
    }
    public static void Preview(){
        SessionState.SetBool("SunnyBeach.preview",true);
        EditorApplication.delayCall+=Open;
    }
    public static void BuildScene(){
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var beach=new GameObject("My Perfect Holiday • Sunny Beach").AddComponent<SunnyBeach>();
        beach.beachBoss=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Holiday/SunnySurf/SunnySurf.prefab");
        beach.beachGuests=System.Array.ConvertAll(new[]{"Daisy","Wave","Cove","Sunbeam","Lina","Finn","Zoe","Bruno"},
            id=>AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Holiday/BeachGuests/"+id+".prefab"));
        beach.vipGuest=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Holiday/BeachGuests/Valentina.prefab");
        beach.vipChime=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/AudioClip/appear_vip_guest.ogg");
        beach.cast=Resources.Load<HotelCast>("HotelCast");
        const string currency="Assets/Textures/UI/CommonElements/Currencies/CurrencyStandardized/";
        beach.walletGemIcon=AssetDatabase.LoadAssetAtPath<Texture2D>(currency+"CommonGem.png");
        beach.tokenIcon=AssetDatabase.LoadAssetAtPath<Texture2D>(currency+"CommonToken.png");
        beach.festivalTicketIcon=AssetDatabase.LoadAssetAtPath<Texture2D>(currency+"CommonTicket.png");
        beach.festivalEnergyIcon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Texture2D/CLN_ChargeBolt_01_v01.png");
        if(!beach.walletGemIcon||!beach.tokenIcon||!beach.festivalTicketIcon||!beach.festivalEnergyIcon)throw new System.Exception("Missing wallet icons");
        beach.beachShader=Shader.Find("Holiday/Sun");
        beach.palm=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Hotel/Hotel2/Decor/Environment/MESH_Hotel2DecorEnvironmentPalm1.prefab");
        beach.bartender=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Holiday/Rio.prefab");
        var cam=beach.lens=new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=11;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.05f,.68f,.84f);
        cam.transform.rotation=Quaternion.Euler(40,0,0);
        cam.transform.position=-cam.transform.forward*28;
        cam.gameObject.AddComponent<AudioListener>();
        var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(51,35,0);sun.intensity=1;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=Color.white;
        if(!beach.vipGuest||!beach.vipChime||!beach.palm||!beach.cast||!beach.bartender||!beach.beachShader)throw new System.Exception("Missing Sunny Beach references");
        EditorSceneManager.SaveScene(scene,Path);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Path,true)};
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
        PlayerSettings.defaultScreenWidth=540;PlayerSettings.defaultScreenHeight=960;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultIsNativeResolution=false;
        AssetDatabase.SaveAssets();
    }
    public static void Check(){
        if(!System.IO.File.Exists(Path))BuildScene();else EditorSceneManager.OpenScene(Path);
        SessionState.SetBool("SunnyBeach.check",true);SessionState.SetInt("SunnyBeach.exit",1);
        EditorApplication.EnterPlaymode();
    }
}
