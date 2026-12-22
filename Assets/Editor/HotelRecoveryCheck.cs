using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HotelRecoveryCheck
{
    const string HotelOne = "Assets/Hotel/Hotel1/Scene/Hotel_1.unity";

    [MenuItem("Tools/Hotel Recovery/Open Hotel 1")]
    public static void OpenFirst()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(HotelOne);
    }

    public static void Verify()
    {
        foreach(var script in AssetDatabase.LoadAllAssetsAtPath("Assets/Plugins/Hotel.dll").OfType<MonoScript>())
        {
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(script, out var guid, out long id) && (id == 1420110279 || id == 1537626414 || script.name == "CloudSaver"))
                Debug.Log($"HOTEL_COMPONENT {script.name} class={script.GetClass()} id={id}");
        }
        foreach (var path in Directory.GetFiles("Assets", "*.unity", SearchOption.AllDirectories).OrderBy(p => p))
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (!scene.isLoaded || !scene.IsValid()) throw new Exception(path);
            var objects = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true)).ToArray();
            int missing = objects.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            foreach (var t in objects.Where(x => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(x.gameObject) != 0))
                Debug.Log($"HOTEL_MISSING {t.name} {GlobalObjectId.GetGlobalObjectIdSlow(t.gameObject).targetObjectId}");
            int meshes = objects.Count(t => t.TryGetComponent<MeshFilter>(out var mesh) && mesh.sharedMesh != null);
            Debug.Log($"HOTEL_CHECK {path} objects={objects.Length} meshes={meshes} missingScripts={missing}");
            if (objects.Length < 1) throw new Exception("Empty scene " + path);
        }
        Debug.Log("HOTEL_CHECK_COMPLETE");
    }
}
