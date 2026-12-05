using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public static class WindTaskSetup
{
    private const string WeatherPrefabsDir = "Assets/Weather Elements";
    private const string WeatherMaterialsDir = "Assets/Materials/Weather";
    private const string TestScenePath = "Assets/Scenes/WindTestScene.unity";

    [MenuItem("Tools/Setup Wind System & Test Scene")]
    public static void BuildAll()
    {
        EnsureDirectories();

        // 1. Create streak texture + particle material
        Texture2D streakTex = CreateOrUpdateWindStreakTexture($"{WeatherMaterialsDir}/WindStreakTex.png");
        Material streakMat = CreateOrUpdateStreakMaterial($"{WeatherMaterialsDir}/WindStreakMat.mat", streakTex);

        // 2. Create URP Wind Foliage materials (grass, deciduous tree, pine tree, bush, ground)
        Shader windShader = Shader.Find("WeatherSystem/URPWindFoliage");
        if (windShader == null)
        {
            Debug.LogError("[WindTaskSetup] Shader 'WeatherSystem/URPWindFoliage' not found!");
            return;
        }

        Material grassWindMat = CreateOrUpdateWindMaterial(
            $"{WeatherMaterialsDir}/GrassWindMat.mat", windShader,
            new Color(0.14f, 0.38f, 0.10f, 1f),
            new Color(0.42f, 0.74f, 0.22f, 1f),
            gradientPower: 0.9f,
            swayStartY: 0.0f, swaySpanY: 1.0f,
            bendAmp: 0.58f, flutterAmp: 0.09f, phaseScale: 0.22f,
            cullMode: 0f // Off (double-sided blades)
        );

        // Tree.obj: height 0..17.6 (Trunk 0..7.7, Crown 6..17.6) -> shared bend curve keeps trunk & crown welded!
        Material treeBarkMat = CreateOrUpdateWindMaterial(
            $"{WeatherMaterialsDir}/TreeBarkWindMat.mat", windShader,
            new Color(0.36f, 0.23f, 0.13f, 1f),
            new Color(0.44f, 0.29f, 0.17f, 1f),
            gradientPower: 1.0f,
            swayStartY: 1.5f, swaySpanY: 15.0f,
            bendAmp: 1.25f, flutterAmp: 0.0f, phaseScale: 0.08f,
            cullMode: 2f // Back
        );

        Material treeLeavesMat = CreateOrUpdateWindMaterial(
            $"{WeatherMaterialsDir}/TreeLeavesWindMat.mat", windShader,
            new Color(0.16f, 0.46f, 0.13f, 1f),
            new Color(0.32f, 0.66f, 0.20f, 1f),
            gradientPower: 0.85f,
            swayStartY: 1.5f, swaySpanY: 15.0f,
            bendAmp: 1.25f, flutterAmp: 0.22f, phaseScale: 0.08f,
            cullMode: 0f // Double-sided canopy
        );

        // PineTree.obj: height 0..20.9 -> shared bend curve keeps trunk & needle cones welded!
        Material pineTrunkMat = CreateOrUpdateWindMaterial(
            $"{WeatherMaterialsDir}/PineTrunkWindMat.mat", windShader,
            new Color(0.33f, 0.19f, 0.10f, 1f),
            new Color(0.40f, 0.24f, 0.13f, 1f),
            gradientPower: 1.0f,
            swayStartY: 1.5f, swaySpanY: 18.0f,
            bendAmp: 1.35f, flutterAmp: 0.0f, phaseScale: 0.08f,
            cullMode: 2f
        );

        Material pineNeedlesMat = CreateOrUpdateWindMaterial(
            $"{WeatherMaterialsDir}/PineNeedlesWindMat.mat", windShader,
            new Color(0.10f, 0.32f, 0.14f, 1f),
            new Color(0.20f, 0.48f, 0.22f, 1f),
            gradientPower: 0.9f,
            swayStartY: 1.5f, swaySpanY: 18.0f,
            bendAmp: 1.35f, flutterAmp: 0.18f, phaseScale: 0.08f,
            cullMode: 0f
        );

        // Bush.obj: height -0.6..3.0
        Material bushWindMat = CreateOrUpdateWindMaterial(
            $"{WeatherMaterialsDir}/BushWindMat.mat", windShader,
            new Color(0.14f, 0.40f, 0.12f, 1f),
            new Color(0.30f, 0.60f, 0.19f, 1f),
            gradientPower: 0.9f,
            swayStartY: 0.0f, swaySpanY: 2.8f,
            bendAmp: 0.48f, flutterAmp: 0.14f, phaseScale: 0.15f,
            cullMode: 0f
        );

        Material groundMat = CreateOrUpdateGroundMaterial($"{WeatherMaterialsDir}/TestMeadowGroundMat.mat");

        // 3. Generate 3D curved grass patch mesh & prefab
        Mesh grassMesh = CreateOrUpdateGrassPatchMesh("Assets/Models/GrassPatchMesh.asset");
        GameObject grassPatchPrefab = CreateGrassPatchPrefab($"{WeatherPrefabsDir}/WindGrassPatch.prefab", grassMesh, grassWindMat);

        // 4. Create Wind-enabled Tree & Bush prefabs in Assets/Prefabs/Weather/
        GameObject windTreePrefab = CreateWindModelPrefab(
            "Assets/Models/Tree.obj",
            $"{WeatherPrefabsDir}/WindTree.prefab",
            new Dictionary<string, Material>
            {
                { "Bark", treeBarkMat },
                { "Leaves", treeLeavesMat }
            },
            fallbackOrderedMats: new[] { treeBarkMat, treeLeavesMat }
        );

        GameObject windPinePrefab = CreateWindModelPrefab(
            "Assets/Models/PineTree.obj",
            $"{WeatherPrefabsDir}/WindPineTree.prefab",
            new Dictionary<string, Material>
            {
                { "Trunk", pineTrunkMat },
                { "Needles", pineNeedlesMat }
            },
            fallbackOrderedMats: new[] { pineTrunkMat, pineNeedlesMat }
        );

        GameObject windBushPrefab = CreateWindModelPrefab(
            "Assets/Models/Bush.obj",
            $"{WeatherPrefabsDir}/WindBush.prefab",
            new Dictionary<string, Material>
            {
                { "Bush", bushWindMat }
            },
            fallbackOrderedMats: new[] { bushWindMat }
        );

        // 5. Create the primary Wind Particle System Prefab in Assets/Prefabs/Weather/Wind.prefab
        GameObject windPrefab = CreateWindSystemPrefab($"{WeatherPrefabsDir}/Wind.prefab", streakMat);

        // 6. Create the dedicated WindTestScene.unity (without touching MainScene.unity!)
        BuildWindTestScene(TestScenePath, windPrefab, grassPatchPrefab, windTreePrefab, windPinePrefab, windBushPrefab, groundMat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("<color=green>[WindTaskSetup] SUCCESS: Wind.prefab, WindGrassPatch.prefab, WindTree/Pine/Bush prefabs and WindTestScene.unity built cleanly!</color>");
    }

    private static void EnsureDirectories()
    {
        CreateFolderRecursive("Assets/Weather Elements");
        CreateFolderRecursive("Assets/Materials/Weather");
        CreateFolderRecursive("Assets/Models");
        CreateFolderRecursive("Assets/Scenes");
    }

    private static void CreateFolderRecursive(string folderPath)
    {
        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static Texture2D CreateOrUpdateWindStreakTexture(string assetPath)
    {
        const int width = 128;
        const int height = 32;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            // Cross-section profile: soft glowing white core fading smoothly to edges
            float v = (y + 0.5f) / height;
            float distCenter = Mathf.Abs(v - 0.5f) * 2f;
            float radialAlpha = Mathf.Pow(Mathf.Clamp01(1f - distCenter), 2.2f);

            for (int x = 0; x < width; x++)
            {
                // Longitudinal profile: tapered tips at front and back
                float u = (x + 0.5f) / width;
                float tipTaper = Mathf.Sin(u * Mathf.PI);
                tipTaper = Mathf.Pow(Mathf.Clamp01(tipTaper), 0.75f);

                float alpha = radialAlpha * tipTaper;
                pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        string fullDiskPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        File.WriteAllBytes(fullDiskPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    private static Material CreateOrUpdateStreakMaterial(string assetPath, Texture2D streakTex)
    {
        Shader shader = Shader.Find("WeatherSystem/URPWindStreakParticle");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, assetPath);
        }
        else
        {
            mat.shader = shader;
        }

        mat.SetTexture("_BaseMap", streakTex);
        mat.SetColor("_BaseColor", new Color(0.97f, 0.99f, 1.0f, 0.78f));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateWindMaterial(
        string assetPath, Shader shader,
        Color baseColor, Color tipColor, float gradientPower,
        float swayStartY, float swaySpanY,
        float bendAmp, float flutterAmp, float phaseScale,
        float cullMode)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, assetPath);
        }
        else
        {
            mat.shader = shader;
        }

        mat.SetColor("_BaseColor", baseColor);
        mat.SetColor("_TipColor", tipColor);
        mat.SetFloat("_GradientPower", gradientPower);
        mat.SetFloat("_Smoothness", 0.12f);
        mat.SetFloat("_SwayStartHeight", swayStartY);
        mat.SetFloat("_SwayFullHeight", swaySpanY);
        mat.SetFloat("_BendAmplitude", bendAmp);
        mat.SetFloat("_FlutterAmplitude", flutterAmp);
        mat.SetFloat("_PhaseSpatialScale", phaseScale);
        mat.SetFloat("_Cull", cullMode);
        mat.enableInstancing = true;

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateGroundMaterial(string assetPath)
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            mat = new Material(urpLit);
            AssetDatabase.CreateAsset(mat, assetPath);
        }
        else
        {
            mat.shader = urpLit;
        }

        Texture2D grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Ground/Grass/GrassUV01.png");
        Texture2D grassNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Ground/Grass/GrassUV01_N.png");
        if (grassTex != null)
        {
            mat.SetTexture("_BaseMap", grassTex);
            mat.SetTextureScale("_BaseMap", new Vector2(24f, 24f));
            mat.SetColor("_BaseColor", new Color(0.72f, 0.85f, 0.65f, 1f));
        }
        else
        {
            mat.SetColor("_BaseColor", new Color(0.22f, 0.45f, 0.16f, 1f));
        }

        if (grassNorm != null)
        {
            mat.SetTexture("_BumpMap", grassNorm);
            mat.SetTextureScale("_BumpMap", new Vector2(24f, 24f));
            mat.EnableKeyword("_NORMALMAP");
        }
        mat.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Mesh CreateOrUpdateGrassPatchMesh(string assetPath)
    {
        const int bladeCount = 260;
        const float patchWidth = 4.6f;

        Random.State oldState = Random.state;
        Random.InitState(4207);

        List<Vector3> vertices = new List<Vector3>(bladeCount * 7);
        List<Vector3> normals = new List<Vector3>(bladeCount * 7);
        List<Vector2> uvs = new List<Vector2>(bladeCount * 7);
        List<int> triangles = new List<int>(bladeCount * 15);

        for (int i = 0; i < bladeCount; i++)
        {
            float bx = Random.Range(-patchWidth * 0.5f, patchWidth * 0.5f);
            float bz = Random.Range(-patchWidth * 0.5f, patchWidth * 0.5f);
            float yaw = Random.Range(0f, Mathf.PI * 2f);
            float height = Random.Range(0.68f, 1.28f);
            float halfWidth = Random.Range(0.026f, 0.042f);
            float naturalLean = Random.Range(0.04f, 0.14f);

            Vector3 right = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
            Vector3 forward = new Vector3(-Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            Vector3 basePos = new Vector3(bx, 0f, bz);

            int baseIdx = vertices.Count;

            // 3-segment tapered grass blade (4 rings: t = 0, 0.35, 0.70, 1.0 tip)
            float[] ringT = { 0f, 0.35f, 0.70f };
            float[] widthScale = { 1.0f, 0.74f, 0.40f };

            for (int r = 0; r < 3; r++)
            {
                float t = ringT[r];
                float w = halfWidth * widthScale[r];
                Vector3 center = basePos + Vector3.up * (height * t) + forward * (naturalLean * t * t);

                vertices.Add(center - right * w);
                vertices.Add(center + right * w);

                Vector3 n = (forward * 0.4f + Vector3.up * 0.9f).normalized;
                normals.Add(n);
                normals.Add(n);

                uvs.Add(new Vector2(0f, t));
                uvs.Add(new Vector2(1f, t));
            }

            // Sharp blade tip at t = 1.0
            Vector3 tipPos = basePos + Vector3.up * height + forward * naturalLean;
            vertices.Add(tipPos);
            normals.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f, 1f));

            // Segment 0 -> 1
            triangles.Add(baseIdx + 0); triangles.Add(baseIdx + 2); triangles.Add(baseIdx + 1);
            triangles.Add(baseIdx + 1); triangles.Add(baseIdx + 2); triangles.Add(baseIdx + 3);

            // Segment 1 -> 2
            triangles.Add(baseIdx + 2); triangles.Add(baseIdx + 4); triangles.Add(baseIdx + 3);
            triangles.Add(baseIdx + 3); triangles.Add(baseIdx + 4); triangles.Add(baseIdx + 5);

            // Segment 2 -> Tip
            triangles.Add(baseIdx + 4); triangles.Add(baseIdx + 6); triangles.Add(baseIdx + 5);
        }

        Random.state = oldState;

        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        bool isNew = (mesh == null);
        if (isNew)
            mesh = new Mesh();
        else
            mesh.Clear();

        mesh.name = "GrassPatchMesh";
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        // Expand bounds slightly so wind bend never frustum-culls edge patches
        Bounds b = mesh.bounds;
        b.Expand(new Vector3(2.0f, 0.5f, 2.0f));
        mesh.bounds = b;

        if (isNew)
            AssetDatabase.CreateAsset(mesh, assetPath);
        else
            EditorUtility.SetDirty(mesh);

        return mesh;
    }

    private static GameObject CreateGrassPatchPrefab(string prefabPath, Mesh grassMesh, Material grassMat)
    {
        GameObject go = new GameObject("WindGrassPatch");
        MeshFilter mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = grassMesh;

        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = grassMat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = true;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject CreateWindModelPrefab(
        string sourceModelPath,
        string targetPrefabPath,
        Dictionary<string, Material> keywordMap,
        Material[] fallbackOrderedMats)
    {
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(sourceModelPath);
        if (modelAsset == null)
        {
            Debug.LogError($"[WindTaskSetup] Model not found at {sourceModelPath}");
            return null;
        }

        GameObject instance = Object.Instantiate(modelAsset);
        instance.name = Path.GetFileNameWithoutExtension(targetPrefabPath);

        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            Material[] shared = r.sharedMaterials;
            Material[] replaced = new Material[shared.Length];
            for (int i = 0; i < shared.Length; i++)
            {
                Material chosen = null;
                string origName = shared[i] != null ? shared[i].name : string.Empty;
                foreach (var kvp in keywordMap)
                {
                    if (origName.IndexOf(kvp.Key, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        chosen = kvp.Value;
                        break;
                    }
                }
                if (chosen == null && fallbackOrderedMats != null && fallbackOrderedMats.Length > 0)
                    chosen = fallbackOrderedMats[Mathf.Min(i, fallbackOrderedMats.Length - 1)];

                replaced[i] = chosen;

                // Expand mesh local bounds slightly if needed so swaying crowns never pop
            }
            r.sharedMaterials = replaced;
        }

        LODGroup lod = instance.GetComponent<LODGroup>();
        if (lod == null) lod = instance.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(0.005f, renderers) });
        lod.RecalculateBounds();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, targetPrefabPath);
        Object.DestroyImmediate(instance);
        return prefab;
    }

    private static GameObject CreateWindSystemPrefab(string prefabPath, Material streakMat)
    {
        GameObject windRoot = new GameObject("Wind");

        // WindZone aligned with Wind.transform.forward
        WindZone wz = windRoot.AddComponent<WindZone>();
        wz.mode = WindZoneMode.Directional;
        wz.windMain = 1.2f;
        wz.windTurbulence = 0.45f;
        wz.windPulseMagnitude = 0.5f;
        wz.windPulseFrequency = 0.25f;

        // Layer 1: Canopy & mid-air thin white wind streaks (short lifetime!)
        ParticleSystem canopyPS = CreateWindStreakParticleLayer(
            parent: windRoot.transform,
            layerName: "WindStreaks_Canopy",
            streakMat: streakMat,
            boxSize: new Vector3(42f, 9.5f, 42f),
            boxCenter: new Vector3(0f, 5.5f, -6f),
            lifetimeMin: 0.55f, lifetimeMax: 0.90f,
            speedMin: 16f, speedMax: 23f,
            widthMin: 0.045f, widthMax: 0.080f,
            trailLifetime: 0.26f,
            emissionRate: 30f,
            maxAlpha: 0.68f
        );

        // Layer 2: Low grass-skimming crisp thin white wind lines
        ParticleSystem lowGrassPS = CreateWindStreakParticleLayer(
            parent: windRoot.transform,
            layerName: "WindStreaks_GrassLevel",
            streakMat: streakMat,
            boxSize: new Vector3(36f, 2.4f, 36f),
            boxCenter: new Vector3(0f, 1.5f, -5f),
            lifetimeMin: 0.45f, lifetimeMax: 0.75f,
            speedMin: 14f, speedMax: 20f,
            widthMin: 0.030f, widthMax: 0.055f,
            trailLifetime: 0.24f,
            emissionRate: 22f,
            maxAlpha: 0.60f
        );

        WindController controller = windRoot.AddComponent<WindController>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("windIntensity").floatValue = 1.0f;
        so.FindProperty("waveSpeed").floatValue = 3.2f;
        so.FindProperty("turbulence").floatValue = 0.45f;
        so.FindProperty("gustWaveFrequency").floatValue = 0.22f;
        so.FindProperty("mainWindParticles").objectReferenceValue = canopyPS;
        so.FindProperty("lowGrassWindParticles").objectReferenceValue = lowGrassPS;
        so.FindProperty("baseMainEmissionRate").floatValue = 30f;
        so.FindProperty("baseLowEmissionRate").floatValue = 22f;
        so.FindProperty("baseParticleSpeedMin").floatValue = 15f;
        so.FindProperty("baseParticleSpeedMax").floatValue = 22f;
        so.FindProperty("windZone").objectReferenceValue = wz;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(windRoot, prefabPath);
        Object.DestroyImmediate(windRoot);
        return prefab;
    }

    private static ParticleSystem CreateWindStreakParticleLayer(
        Transform parent,
        string layerName,
        Material streakMat,
        Vector3 boxSize,
        Vector3 boxCenter,
        float lifetimeMin, float lifetimeMax,
        float speedMin, float speedMax,
        float widthMin, float widthMax,
        float trailLifetime,
        float emissionRate,
        float maxAlpha)
    {
        GameObject go = new GameObject(layerName);
        go.transform.SetParent(parent, false);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();

        var main = ps.main;
        main.duration = 5.0f;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetimeMin, lifetimeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(widthMin, widthMax);
        main.startColor = new Color(1f, 1f, 1f, 1f);
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = emissionRate;

        // Box volume emitting strictly along local +Z (= Wind.transform.forward!)
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxSize;
        shape.position = boxCenter;

        // Smooth fade-in and fade-out over the short particle lifetime
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient lifeGrad = new Gradient();
        lifeGrad.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(0.95f, 0.98f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(maxAlpha, 0.20f),
                new GradientAlphaKey(maxAlpha * 0.9f, 0.68f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        col.color = new ParticleSystem.MinMaxGradient(lifeGrad);

        // Subtle organic wave perpendicular to the wind flow so lines curve gracefully
        var noise = ps.noise;
        noise.enabled = true;
        noise.separateAxes = true;
        noise.strengthX = 0.40f;
        noise.strengthY = 0.25f;
        noise.strengthZ = 0.0f;
        noise.frequency = 0.55f;
        noise.scrollSpeed = 0.65f;
        noise.damping = true;
        noise.quality = ParticleSystemNoiseQuality.Medium;

        // Sleek tapered white ribbon trail per particle
        var trails = ps.trails;
        trails.enabled = true;
        trails.mode = ParticleSystemTrailMode.PerParticle;
        trails.ratio = 1.0f;
        trails.lifetime = trailLifetime;
        trails.minVertexDistance = 0.14f;
        trails.worldSpace = true;
        trails.dieWithParticles = true;
        trails.textureMode = ParticleSystemTrailTextureMode.Stretch;
        trails.inheritParticleColor = true;
        trails.sizeAffectsWidth = true;

        // Needle-thin tapered front and back ends
        AnimationCurve widthCurve = new AnimationCurve(
            new Keyframe(0.0f, 0.0f),
            new Keyframe(0.18f, 1.0f),
            new Keyframe(0.72f, 0.85f),
            new Keyframe(1.0f, 0.0f)
        );
        trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1.0f, widthCurve);

        Gradient trailGrad = new Gradient();
        trailGrad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]
            {
                new GradientAlphaKey(0.0f, 0f),
                new GradientAlphaKey(1.0f, 0.15f),
                new GradientAlphaKey(0.75f, 0.75f),
                new GradientAlphaKey(0.0f, 1f)
            }
        );
        trails.colorOverTrail = new ParticleSystem.MinMaxGradient(trailGrad);

        // Hide head dot; render only the clean tapered thin white wind ribbons!
        psr.renderMode = ParticleSystemRenderMode.None;
        psr.trailMaterial = streakMat;
        psr.shadowCastingMode = ShadowCastingMode.Off;
        psr.receiveShadows = false;

        return ps;
    }

    private static void BuildWindTestScene(
        string scenePath,
        GameObject windPrefab,
        GameObject grassPatchPrefab,
        GameObject windTreePrefab,
        GameObject windPinePrefab,
        GameObject windBushPrefab,
        Material groundMat)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Configure Camera for an immediate, crystal-clear cross-wind view
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 3.3f, -16.5f);
            cam.transform.rotation = Quaternion.Euler(7.5f, 0f, 0f);
            cam.fieldOfView = 56f;
            cam.clearFlags = CameraClearFlags.Skybox;
        }

        // Configure Directional Sun Light
        Light sun = Object.FindAnyObjectByType<Light>();
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(44f, -38f, 0f);
            sun.color = new Color(1.0f, 0.96f, 0.88f, 1f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
        }

        // Ground Meadow Plane
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "TestGround";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(12f, 1f, 12f); // 120m x 120m
        ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;

        // Instantiate the Wind Prefab blowing Left-to-Right across the scene (Yaw = 76 deg)
        // so white wind streaks, grass waves, and tree crowns all move clearly in the exact same direction!
        GameObject windInstance = (GameObject)PrefabUtility.InstantiatePrefab(windPrefab);
        windInstance.name = "Wind";
        windInstance.transform.position = new Vector3(-2f, 0f, 2f);
        windInstance.transform.rotation = Quaternion.Euler(0f, 76f, 0f);

        // Parent container for organized test environment
        GameObject envRoot = new GameObject("TestEnvironment");

        // Dense 3D swaying grass meadow (9 x 7 patches = ~16,380 curved 3D grass blades)
        GameObject grassRoot = new GameObject("GrassMeadow");
        grassRoot.transform.SetParent(envRoot.transform, false);

        Random.State oldState = Random.state;
        Random.InitState(2026);

        for (int gx = -4; gx <= 4; gx++)
        {
            for (int gz = -2; gz <= 4; gz++)
            {
                Vector3 pos = new Vector3(
                    gx * 4.1f + Random.Range(-0.4f, 0.4f),
                    0f,
                    gz * 4.1f - 3.5f + Random.Range(-0.4f, 0.4f)
                );
                GameObject patch = (GameObject)PrefabUtility.InstantiatePrefab(grassPatchPrefab, grassRoot.transform);
                patch.transform.position = pos;
                patch.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                float s = Random.Range(0.92f, 1.12f);
                patch.transform.localScale = new Vector3(1f, s, 1f);
            }
        }

        // Scenic grove of swaying Deciduous Trees, Pine Trees, and Bushes
        GameObject treesRoot = new GameObject("TreesAndBushes");
        treesRoot.transform.SetParent(envRoot.transform, false);

        (GameObject prefab, Vector3 pos, float scale, float rotY)[] placements =
        {
            // Foreground-side & midground Deciduous Trees (clear crowns in view!)
            (windTreePrefab, new Vector3(-7.5f, 0f, -2.5f), 0.46f, 25f),
            (windTreePrefab, new Vector3( 6.8f, 0f, -1.5f), 0.48f, 140f),
            (windTreePrefab, new Vector3(-3.2f, 0f,  5.5f), 0.52f, 210f),
            (windTreePrefab, new Vector3( 3.8f, 0f,  7.0f), 0.50f, 85f),
            (windTreePrefab, new Vector3(-11.5f, 0f, 6.5f), 0.55f, 310f),
            (windTreePrefab, new Vector3( 11.2f, 0f, 8.0f), 0.54f, 45f),

            // Pine Trees framing midground/background
            (windPinePrefab, new Vector3(-9.8f, 0f,  2.0f), 0.45f, 60f),
            (windPinePrefab, new Vector3( 9.5f, 0f,  3.2f), 0.46f, 195f),
            (windPinePrefab, new Vector3(-6.2f, 0f, 12.0f), 0.52f, 120f),
            (windPinePrefab, new Vector3( 0.5f, 0f, 13.5f), 0.50f, 15f),
            (windPinePrefab, new Vector3( 7.8f, 0f, 13.0f), 0.53f, 275f),

            // Bushes nestled in the grass
            (windBushPrefab, new Vector3(-5.0f, 0.1f, -5.0f), 0.65f, 30f),
            (windBushPrefab, new Vector3( 4.6f, 0.1f, -4.5f), 0.60f, 155f),
            (windBushPrefab, new Vector3(-1.5f, 0.1f,  1.2f), 0.55f, 240f),
            (windBushPrefab, new Vector3( 2.4f, 0.1f,  2.5f), 0.62f, 95f),
            (windBushPrefab, new Vector3(-8.2f, 0.1f, -0.2f), 0.70f, 180f),
            (windBushPrefab, new Vector3( 8.0f, 0.1f,  0.5f), 0.68f, 10f),
        };

        foreach (var item in placements)
        {
            if (item.prefab == null) continue;
            GameObject t = (GameObject)PrefabUtility.InstantiatePrefab(item.prefab, treesRoot.transform);
            t.transform.position = item.pos;
            t.transform.rotation = Quaternion.Euler(0f, item.rotY, 0f);
            t.transform.localScale = Vector3.one * item.scale;
        }

        Random.state = oldState;

        // Trigger initial WindController state
        WindController wc = windInstance.GetComponent<WindController>();
        if (wc != null) wc.ApplyWindState();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
    }
}
