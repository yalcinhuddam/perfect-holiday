using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HotelOneMenu
{
    const string PlayPath = "Tools/Hotel Recovery/Play Hotel 1";
    const string ResetPath = "Tools/Hotel Recovery/Reset Hotel 1 progress";
    const string ScenePath = "Assets/Hotel/Hotel1/Scene/Hotel_1.unity";

    [MenuItem(PlayPath, true)]
    [MenuItem(ResetPath, true)]
    static bool CanUse() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem(PlayPath)]
    static void Play()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath || EditorSceneManager.sceneCount != 1)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(ResetPath)]
    static void ResetProgress()
    {
        if (!EditorUtility.DisplayDialog("Hotel 1", "Hotel 1 için tüm yerel ilerleme, para, personel, stok ve kısmi ödemeler sıfırlansın mı?", "Sıfırla", "Vazgeç")) return;
        foreach (var key in new[] { "cash", "served", "rooms", "speed", "progress2" })
            PlayerPrefs.DeleteKey("HotelPlay.One.v1." + key);
        PlayerPrefs.Save();
    }
}
