using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Spawns procedural cloud-to-ground lightning bolts using LineRenderer when
/// WeatherManager.Instance.GetValues(stageStart, stageEnd).LightningFrequency > 0.
/// </summary>
public class WeatherLightning : MonoBehaviour
{
    [Header("Weather Manager Stage")]
    [SerializeField, Range(0f, 1f)] private float stageStart = 0.5f;
    [SerializeField, Range(0f, 1f)] private float stageEnd = 1f;

    [Header("Timing (Seconds between strikes)")]
    [Tooltip("Interval range at maximum LightningFrequency (1.0 = Storm).")]
    [SerializeField] private float minIntervalAtMaxFreq = 3.5f;
    [SerializeField] private float maxIntervalAtMaxFreq = 8.5f;
    [Tooltip("Interval range at very low LightningFrequency (e.g. HeavyRain = 0.1).")]
    [SerializeField] private float minIntervalAtLowFreq = 14f;
    [SerializeField] private float maxIntervalAtLowFreq = 28f;

    [Header("Bolt Geometry & Appearance")]
    [SerializeField] private Material lightningMaterial;
    [SerializeField] private float boltHeight = 75f;
    [SerializeField] private int mainSegments = 18;
    [SerializeField] private float mainJaggedness = 3.8f;
    [SerializeField] private float mainStartWidth = 0.65f;
    [SerializeField] private float mainEndWidth = 0.16f;
    [SerializeField, Range(0, 4)] private int maxBranches = 3;
    [SerializeField] private Color boltCoreColor = new Color(0.85f, 0.94f, 1f, 1f);
    [SerializeField] private Color boltFadeColor = new Color(0.45f, 0.68f, 1f, 0f);

    [Header("Spawn Area on Terrain")]
    [SerializeField] private Terrain targetTerrain;
    [SerializeField] private float minDistanceFromCamera = 28f;
    [SerializeField] private float maxDistanceFromCamera = 115f;
    [SerializeField] private float terrainEdgePadding = 12f;

    [Header("Flash Light & Thunder Audio")]
    [SerializeField] private Light flashLight;
    [SerializeField] private float flashPeakIntensity = 7f;
    [SerializeField] private float flashRange = 180f;
    [SerializeField] private AudioSource thunderAudioSource;
    [SerializeField] private AudioClip[] thunderClips;
    [SerializeField, Range(0f, 1f)] private float thunderVolume = 0.75f;

    private LineRenderer mainBoltRenderer;
    private readonly List<LineRenderer> branchRenderers = new List<LineRenderer>();
    private float nextStrikeTimer = -1f;
    private bool isFlashing;

    private void Awake()
    {
        if (targetTerrain == null)
            targetTerrain = Terrain.activeTerrain;

        // Ensure Environment Lighting Source is Skybox
        RenderSettings.ambientMode = AmbientMode.Skybox;

        EnsureLineRenderers();
        EnsureFlashLight();
        EnsureAudioSource();
        HideAllBolts();
    }

    private void Update()
    {
        WeatherManager manager = WeatherManager.Instance;
        if (manager == null) return;

        float frequency = manager.GetValues(stageStart, stageEnd).LightningFrequency;

        if (frequency <= 0.001f)
        {
            nextStrikeTimer = -1f;
            return;
        }

        if (nextStrikeTimer < 0f)
        {
            // Trigger first strike slightly sooner when entering Storm so it feels responsive
            nextStrikeTimer = ComputeNextDelay(frequency) * 0.45f;
        }

        nextStrikeTimer -= Time.deltaTime;
        if (nextStrikeTimer <= 0f && !isFlashing)
        {
            SpawnRandomLightningOnTerrain();
            nextStrikeTimer = ComputeNextDelay(frequency);
        }
    }

    private float ComputeNextDelay(float frequency)
    {
        float t = Mathf.Clamp01(frequency);
        float minDelay = Mathf.Lerp(minIntervalAtLowFreq, minIntervalAtMaxFreq, t);
        float maxDelay = Mathf.Lerp(maxIntervalAtLowFreq, maxIntervalAtMaxFreq, t);
        return Random.Range(minDelay, maxDelay);
    }

    public void SpawnRandomLightningOnTerrain()
    {
        if (targetTerrain == null)
            targetTerrain = Terrain.activeTerrain;

        Vector3 groundPos = PickRandomGroundPoint();
        Vector3 skyOffset = new Vector3(Random.Range(-10f, 10f), boltHeight, Random.Range(-10f, 10f));
        Vector3 skyPos = groundPos + skyOffset;

        Vector3[] mainPoints = GenerateBoltPath(skyPos, groundPos, mainSegments, mainJaggedness);
        ApplyPathToLine(mainBoltRenderer, mainPoints, mainStartWidth, mainEndWidth);

        // Generate 1..maxBranches secondary forks splitting downward from the main bolt
        int activeBranches = Random.Range(1, maxBranches + 1);
        for (int i = 0; i < branchRenderers.Count; i++)
        {
            if (i < activeBranches && mainPoints.Length > 6)
            {
                int splitIdx = Random.Range(mainPoints.Length / 4, (mainPoints.Length * 3) / 4);
                Vector3 branchStart = mainPoints[splitIdx];
                float remainingHeight = Mathf.Max(branchStart.y - groundPos.y, 12f);
                Vector3 branchDir = new Vector3(
                    Random.Range(-1f, 1f),
                    -Random.Range(0.7f, 1.2f),
                    Random.Range(-1f, 1f)
                ).normalized;
                Vector3 branchEnd = branchStart + branchDir * Random.Range(remainingHeight * 0.35f, remainingHeight * 0.7f);
                branchEnd.y = Mathf.Max(branchEnd.y, groundPos.y + 2f);

                Vector3[] branchPts = GenerateBoltPath(branchStart, branchEnd, 7, mainJaggedness * 0.45f);
                ApplyPathToLine(branchRenderers[i], branchPts, mainStartWidth * 0.4f, 0.03f);
            }
            else
            {
                branchRenderers[i].enabled = false;
            }
        }

        if (flashLight != null)
        {
            flashLight.transform.position = Vector3.Lerp(groundPos, skyPos, 0.45f);
        }

        StartCoroutine(FlashBoltRoutine(groundPos));
    }

    private Vector3 PickRandomGroundPoint()
    {
        Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();

        Vector3 anchor = cam != null ? cam.transform.position : transform.position;
        Vector3 forwardXZ = cam != null ? cam.transform.forward : Vector3.forward;
        forwardXZ.y = 0f;
        if (forwardXZ.sqrMagnitude < 0.001f) forwardXZ = Vector3.forward;
        forwardXZ.Normalize();

        // Bias strikes into a wide 140-degree cone in front of the camera so the player sees them clearly
        float angleOffset = Random.Range(-70f, 70f);
        Vector3 dir = Quaternion.Euler(0f, angleOffset, 0f) * forwardXZ;
        float dist = Random.Range(minDistanceFromCamera, maxDistanceFromCamera);
        Vector3 candidate = anchor + dir * dist;

        if (targetTerrain != null && targetTerrain.terrainData != null)
        {
            Vector3 tPos = targetTerrain.transform.position;
            Vector3 tSize = targetTerrain.terrainData.size;

            float minX = tPos.x + terrainEdgePadding;
            float maxX = tPos.x + tSize.x - terrainEdgePadding;
            float minZ = tPos.z + terrainEdgePadding;
            float maxZ = tPos.z + tSize.z - terrainEdgePadding;

            // If camera-relative point fell outside terrain bounds, clamp or pick random inside terrain
            if (candidate.x < minX || candidate.x > maxX || candidate.z < minZ || candidate.z > maxZ)
            {
                candidate.x = Mathf.Clamp(candidate.x, minX, maxX);
                candidate.z = Mathf.Clamp(candidate.z, minZ, maxZ);
            }

            candidate.y = targetTerrain.SampleHeight(candidate) + tPos.y;
        }
        else
        {
            candidate.y = 0f;
        }

        return candidate;
    }

    private Vector3[] GenerateBoltPath(Vector3 start, Vector3 end, int segments, float jaggedness)
    {
        int count = Mathf.Max(segments, 3) + 1;
        Vector3[] pts = new Vector3[count];
        pts[0] = start;
        pts[count - 1] = end;

        Vector3 delta = end - start;
        Vector3 sideA = Vector3.Cross(delta.normalized, Vector3.right);
        if (sideA.sqrMagnitude < 0.01f)
            sideA = Vector3.Cross(delta.normalized, Vector3.forward);
        sideA.Normalize();
        Vector3 sideB = Vector3.Cross(delta.normalized, sideA).normalized;

        Vector2 runningOffset = Vector2.zero;
        for (int i = 1; i < count - 1; i++)
        {
            float t = (float)i / (count - 1);
            // Taper jitter smoothly to 0 at sky origin and ground hit point
            float envelope = Mathf.Sin(t * Mathf.PI);
            runningOffset += new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * (jaggedness * 0.45f);
            runningOffset = Vector2.ClampMagnitude(runningOffset, jaggedness);

            Vector3 basePos = Vector3.Lerp(start, end, t);
            pts[i] = basePos + (sideA * runningOffset.x + sideB * runningOffset.y) * envelope;
        }

        return pts;
    }

    private void ApplyPathToLine(LineRenderer lr, Vector3[] points, float startWidth, float endWidth)
    {
        lr.positionCount = points.Length;
        lr.SetPositions(points);
        lr.startWidth = startWidth;
        lr.endWidth = endWidth;
        lr.enabled = true;
    }

    private IEnumerator FlashBoltRoutine(Vector3 strikePos)
    {
        isFlashing = true;

        // Play delayed thunder sound proportional to distance from camera
        if (thunderAudioSource != null && thunderClips != null && thunderClips.Length > 0)
        {
            StartCoroutine(PlayDelayedThunderRoutine(strikePos));
        }

        // First bright strike pulse
        SetBoltBrightness(1.0f);
        SetFlashIntensity(flashPeakIntensity);
        yield return new WaitForSeconds(0.065f);

        // Brief flicker dip
        SetBoltBrightness(0.28f);
        SetFlashIntensity(flashPeakIntensity * 0.25f);
        yield return new WaitForSeconds(0.04f);

        // Second brighter restrike pulse
        SetBoltBrightness(1.0f);
        SetFlashIntensity(flashPeakIntensity * 1.15f);
        yield return new WaitForSeconds(0.08f);

        // Smooth fade out
        float fadeDuration = 0.16f;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(elapsed / fadeDuration);
            SetBoltBrightness(k * k);
            SetFlashIntensity(flashPeakIntensity * k * k);
            yield return null;
        }

        HideAllBolts();
        isFlashing = false;
    }

    private IEnumerator PlayDelayedThunderRoutine(Vector3 strikePos)
    {
        Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        float dist = cam != null ? Vector3.Distance(cam.transform.position, strikePos) : 50f;
        float delay = Mathf.Clamp(dist / 140f, 0.2f, 1.1f);
        yield return new WaitForSeconds(delay);

        AudioClip clip = thunderClips[Random.Range(0, thunderClips.Length)];
        if (clip != null && thunderAudioSource != null)
        {
            thunderAudioSource.pitch = Random.Range(0.92f, 1.08f);
            thunderAudioSource.PlayOneShot(clip, thunderVolume);
        }
    }

    private void SetBoltBrightness(float alpha)
    {
        Color c = Color.Lerp(boltFadeColor, boltCoreColor, alpha);
        c.a = alpha;
        ApplyColor(mainBoltRenderer, c);

        Color branchCol = c;
        branchCol.a = alpha * 0.78f;
        for (int i = 0; i < branchRenderers.Count; i++)
        {
            if (branchRenderers[i].enabled)
                ApplyColor(branchRenderers[i], branchCol);
        }
    }

    private static void ApplyColor(LineRenderer lr, Color color)
    {
        lr.startColor = color;
        lr.endColor = new Color(color.r, color.g, color.b, color.a * 0.85f);
    }

    private void SetFlashIntensity(float intensity)
    {
        if (flashLight == null) return;
        flashLight.enabled = intensity > 0.01f;
        flashLight.intensity = intensity;
    }

    private void HideAllBolts()
    {
        if (mainBoltRenderer != null) mainBoltRenderer.enabled = false;
        for (int i = 0; i < branchRenderers.Count; i++)
            branchRenderers[i].enabled = false;
        SetFlashIntensity(0f);
    }

    private void EnsureLineRenderers()
    {
        Material mat = lightningMaterial;
        if (mat == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");
            mat = new Material(s);
            mat.color = Color.white;
        }

        mainBoltRenderer = GetComponent<LineRenderer>();
        if (mainBoltRenderer == null)
            mainBoltRenderer = gameObject.AddComponent<LineRenderer>();
        ConfigureLineRenderer(mainBoltRenderer, mat);

        branchRenderers.Clear();
        for (int i = 0; i < maxBranches; i++)
        {
            string bName = $"LightningBranch_{i + 1}";
            Transform existing = transform.Find(bName);
            GameObject bObj = existing != null ? existing.gameObject : new GameObject(bName);
            bObj.transform.SetParent(transform, false);

            LineRenderer lr = bObj.GetComponent<LineRenderer>();
            if (lr == null) lr = bObj.AddComponent<LineRenderer>();
            ConfigureLineRenderer(lr, mat);
            branchRenderers.Add(lr);
        }
    }

    private static void ConfigureLineRenderer(LineRenderer lr, Material mat)
    {
        lr.useWorldSpace = true;
        lr.sharedMaterial = mat;
        lr.numCapVertices = 3;
        lr.numCornerVertices = 2;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.alignment = LineAlignment.View;
    }

    private void EnsureFlashLight()
    {
        if (flashLight != null) return;

        Transform existing = transform.Find("LightningFlashLight");
        GameObject lightObj = existing != null ? existing.gameObject : new GameObject("LightningFlashLight");
        lightObj.transform.SetParent(transform, false);

        flashLight = lightObj.GetComponent<Light>();
        if (flashLight == null) flashLight = lightObj.AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.color = new Color(0.75f, 0.87f, 1.0f);
        flashLight.range = flashRange;
        flashLight.intensity = 0f;
        flashLight.shadows = LightShadows.None;
        flashLight.enabled = false;
    }

    private void EnsureAudioSource()
    {
        if (thunderAudioSource != null) return;

        thunderAudioSource = GetComponent<AudioSource>();
        if (thunderAudioSource == null)
            thunderAudioSource = gameObject.AddComponent<AudioSource>();

        thunderAudioSource.playOnAwake = false;
        thunderAudioSource.loop = false;
        thunderAudioSource.spatialBlend = 0.25f;
    }
}
