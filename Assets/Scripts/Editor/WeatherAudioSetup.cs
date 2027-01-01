using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class WeatherAudioSetup
{
    private const string MainScenePath = "Assets/Scenes/MainScene.unity";

    [MenuItem("Tools/Setup Weather Audio")]
    public static void SetupAudioInMainScene()
    {
        Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

        GameObject weatherAudioObj = GameObject.Find("WeatherAudio");
        if (weatherAudioObj == null)
        {
            weatherAudioObj = new GameObject("WeatherAudio");
            GameObject weatherSystem = GameObject.Find("WeatherSystem");
            if (weatherSystem != null)
                weatherAudioObj.transform.SetParent(weatherSystem.transform, false);
        }

        WeatherAudio comp = weatherAudioObj.GetComponent<WeatherAudio>();
        if (comp == null)
            comp = weatherAudioObj.AddComponent<WeatherAudio>();

        SerializedObject so = new SerializedObject(comp);
        so.FindProperty("clearClip").objectReferenceValue = LoadClip("Clear.mp3");
        so.FindProperty("lightRainClip").objectReferenceValue = LoadClip("LightRain.mp3");
        so.FindProperty("heavyRainClip").objectReferenceValue = LoadClip("HeavyRain.mp3");
        so.FindProperty("lightWindClip").objectReferenceValue = LoadClip("LightWind.mp3");
        so.FindProperty("heavyWindClip").objectReferenceValue = LoadClip("HeavyWind.mp3");
        so.FindProperty("snowClip").objectReferenceValue = LoadClip("Snow.mp3");
        so.FindProperty("fogClip").objectReferenceValue = LoadClip("Fog.mp3");
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(weatherAudioObj);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("<color=cyan><b>=== [WeatherAudioSetup] SUCCESS: WeatherAudio wired with all 7 weather audio clips in MainScene! ===</b></color>");
    }

    private static AudioClip LoadClip(string fileName)
    {
        string path = $"Assets/Audio/Weather/{fileName}";
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null)
            Debug.LogWarning($"[WeatherAudioSetup] Missing audio clip at {path}");
        return clip;
    }
}
