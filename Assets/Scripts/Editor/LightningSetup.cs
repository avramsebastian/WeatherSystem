using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public static class LightningSetup
{
    private const string MatPath = "Assets/Materials/Weather/LightningMat.mat";
    private const string PrefabPath = "Assets/Weather Elements/Lightning.prefab";
    private const string MainScenePath = "Assets/Scenes/MainScene.unity";

    [MenuItem("Tools/Setup Lightning & Skybox")]
    public static void SetupLightningInMainScene()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Weather"))
            AssetDatabase.CreateFolder("Assets/Materials", "Weather");
        if (!AssetDatabase.IsValidFolder("Assets/Weather Elements"))
            AssetDatabase.CreateFolder("Assets", "Weather Elements");

        // 1. Create bright additive URP material for LineRenderer lightning bolts
        Material lightningMat = CreateOrUpdateLightningMaterial(MatPath);

        // 2. Load existing Thunder audio clips added by teammates
        AudioClip[] thunderClips = new AudioClip[]
        {
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Weather/Thunder1.mp3"),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Weather/Thunder2.mp3"),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Weather/Thunder3.mp3"),
        };

        // 3. Build reusable Lightning.prefab in Assets/Weather Elements/
        GameObject tempRoot = new GameObject("Lightning");

        LineRenderer mainLr = tempRoot.AddComponent<LineRenderer>();
        mainLr.useWorldSpace = true;
        mainLr.sharedMaterial = lightningMat;
        mainLr.startWidth = 0.65f;
        mainLr.endWidth = 0.16f;
        mainLr.numCapVertices = 3;
        mainLr.numCornerVertices = 2;
        mainLr.shadowCastingMode = ShadowCastingMode.Off;
        mainLr.receiveShadows = false;
        mainLr.enabled = false;

        GameObject lightObj = new GameObject("LightningFlashLight");
        lightObj.transform.SetParent(tempRoot.transform, false);
        Light flashLight = lightObj.AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.color = new Color(0.75f, 0.87f, 1.0f);
        flashLight.range = 180f;
        flashLight.intensity = 0f;
        flashLight.shadows = LightShadows.None;
        flashLight.enabled = false;

        AudioSource audioSrc = tempRoot.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        audioSrc.loop = false;
        audioSrc.spatialBlend = 0.25f;

        WeatherLightning lightning = tempRoot.AddComponent<WeatherLightning>();
        SerializedObject soPrefab = new SerializedObject(lightning);
        soPrefab.FindProperty("lightningMaterial").objectReferenceValue = lightningMat;
        soPrefab.FindProperty("flashLight").objectReferenceValue = flashLight;
        soPrefab.FindProperty("thunderAudioSource").objectReferenceValue = audioSrc;

        SerializedProperty clipsProp = soPrefab.FindProperty("thunderClips");
        clipsProp.ClearArray();
        int idx = 0;
        foreach (AudioClip clip in thunderClips)
        {
            if (clip == null) continue;
            clipsProp.InsertArrayElementAtIndex(idx);
            clipsProp.GetArrayElementAtIndex(idx).objectReferenceValue = clip;
            idx++;
        }
        soPrefab.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tempRoot, PrefabPath);
        Object.DestroyImmediate(tempRoot);

        // 4. Open MainScene.unity, set Environment Lighting -> Skybox, and add Lightning prefab
        Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

        RenderSettings.ambientMode = AmbientMode.Skybox;

        GameObject weatherSystem = GameObject.Find("WeatherSystem");
        GameObject existingLightning = GameObject.Find("WeatherLightning");
        if (existingLightning != null)
            Object.DestroyImmediate(existingLightning);

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = "WeatherLightning";
        if (weatherSystem != null)
            instance.transform.SetParent(weatherSystem.transform, false);

        Terrain activeTerrain = Object.FindAnyObjectByType<Terrain>();
        WeatherLightning instComp = instance.GetComponent<WeatherLightning>();
        if (instComp != null && activeTerrain != null)
        {
            SerializedObject soInst = new SerializedObject(instComp);
            soInst.FindProperty("targetTerrain").objectReferenceValue = activeTerrain;
            soInst.ApplyModifiedPropertiesWithoutUndo();
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("<color=cyan><b>=== [LightningSetup] SUCCESS: Lightning.prefab created, WeatherLightning integrated in MainScene, Environment set to Skybox! ===</b></color>");
    }

    private static Material CreateOrUpdateLightningMaterial(string path)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        // Transparent Additive bright electric white-blue
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 2f); // Additive
        mat.SetFloat("_Cull", 0f);  // Both
        mat.SetFloat("_AlphaClip", 0f);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.One);
        mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)RenderQueue.Transparent;
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

        System.Type baseGuiType = System.Type.GetType("UnityEditor.BaseShaderGUI, Unity.RenderPipelines.Universal.Editor");
        if (baseGuiType != null)
        {
            MethodInfo setupBlend = baseGuiType.GetMethod("SetupMaterialBlendMode", BindingFlags.Public | BindingFlags.Static);
            if (setupBlend != null)
                setupBlend.Invoke(null, new object[] { mat });
        }

        // HDR electric blue-white color for crisp glow in Storm lighting
        mat.SetColor("_BaseColor", new Color(2.2f, 2.5f, 3.0f, 1.0f));
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
