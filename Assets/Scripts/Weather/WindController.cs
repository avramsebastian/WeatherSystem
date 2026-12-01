using UnityEngine;

/// <summary>
/// Synchronizes the Wind particle streaks, Unity WindZone, and global URP foliage shader
/// so wind lines, 3D grass blades, and tree crowns all move in the exact same direction
/// (this GameObject's forward +Z axis).
/// </summary>
[ExecuteAlways]
public class WindController : MonoBehaviour
{
    [Header("Wind Settings")]
    [Tooltip("Overall wind intensity (scales particle emission/speed and grass/tree bend).")]
    [Range(0f, 2f)]
    [SerializeField] private float windIntensity = 1.0f;

    [Tooltip("Wave propagation speed for grass ripples and canopy gusts.")]
    [Range(0.5f, 10f)]
    [SerializeField] private float waveSpeed = 3.2f;

    [Tooltip("High-frequency leaf/blade flutter amount.")]
    [Range(0f, 1f)]
    [SerializeField] private float turbulence = 0.45f;

    [Tooltip("Spatial frequency of wind waves rolling across the ground.")]
    [Range(0.05f, 1.0f)]
    [SerializeField] private float gustWaveFrequency = 0.22f;

    [Header("Particle System Scaling")]
    [SerializeField] private ParticleSystem mainWindParticles;
    [SerializeField] private ParticleSystem lowGrassWindParticles;
    [SerializeField] private float baseMainEmissionRate = 28f;
    [SerializeField] private float baseLowEmissionRate = 20f;
    [SerializeField] private float baseParticleSpeedMin = 15f;
    [SerializeField] private float baseParticleSpeedMax = 22f;

    [Header("Optional WindZone")]
    [SerializeField] private WindZone windZone;

    private static readonly int GlobalWindDirId = Shader.PropertyToID("_GlobalWindDir");
    private static readonly int GlobalWindParamsId = Shader.PropertyToID("_GlobalWindParams");

    public float WindIntensity => windIntensity;
    public Vector3 WindDirection
    {
        get
        {
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            return fwd.sqrMagnitude > 0.0001f ? fwd.normalized : Vector3.forward;
        }
    }

    private void OnEnable()
    {
        CacheComponents();
        ApplyWindState();
    }

    private void Update()
    {
        ApplyWindState();
    }

    private void OnValidate()
    {
        CacheComponents();
        ApplyWindState();
    }

    private void OnDisable()
    {
        // Reset global wind shader state when this wind prefab is disabled
        Shader.SetGlobalVector(GlobalWindDirId, Vector4.zero);
        Shader.SetGlobalVector(GlobalWindParamsId, Vector4.zero);
    }

    public void SetWindIntensity(float intensity)
    {
        windIntensity = Mathf.Clamp(intensity, 0f, 2f);
        ApplyWindState();
    }

    public void SetWindDirection(Vector3 worldDirection)
    {
        worldDirection.y = 0f;
        if (worldDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(worldDirection.normalized, Vector3.up);
            ApplyWindState();
        }
    }

    private void CacheComponents()
    {
        if (windZone == null)
            windZone = GetComponent<WindZone>();

        if (mainWindParticles == null || lowGrassWindParticles == null)
        {
            ParticleSystem[] systems = GetComponentsInChildren<ParticleSystem>(true);
            if (systems.Length > 0 && mainWindParticles == null)
                mainWindParticles = systems[0];
            if (systems.Length > 1 && lowGrassWindParticles == null)
                lowGrassWindParticles = systems[1];
        }
    }

    public void ApplyWindState()
    {
        Vector3 dir = WindDirection;

        // 1. Update Global Shader Uniforms for Grass & Tree Crowns
        Shader.SetGlobalVector(GlobalWindDirId, new Vector4(dir.x, 0f, dir.z, windIntensity > 0.001f ? 1f : 0f));
        Shader.SetGlobalVector(GlobalWindParamsId, new Vector4(windIntensity, waveSpeed, turbulence, gustWaveFrequency));

        // 2. Sync Unity WindZone
        if (windZone != null)
        {
            windZone.mode = WindZoneMode.Directional;
            windZone.windMain = 1.2f * windIntensity;
            windZone.windTurbulence = turbulence * windIntensity;
            windZone.windPulseMagnitude = 0.5f * windIntensity;
            windZone.windPulseFrequency = 0.25f;
        }

        // 3. Sync Particle Systems (local +Z velocity matches transform.forward = dir!)
        float speedScale = Mathf.Lerp(0.4f, 1.35f, Mathf.Clamp01(windIntensity / 1.5f));
        UpdateParticleLayer(mainWindParticles, baseMainEmissionRate * windIntensity, speedScale);
        UpdateParticleLayer(lowGrassWindParticles, baseLowEmissionRate * windIntensity, speedScale * 0.85f);
    }

    private void UpdateParticleLayer(ParticleSystem ps, float emissionRate, float speedMultiplier)
    {
        if (ps == null) return;

        var main = ps.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(
            baseParticleSpeedMin * speedMultiplier,
            baseParticleSpeedMax * speedMultiplier
        );

        var emission = ps.emission;
        emission.rateOverTime = emissionRate;
    }
}
