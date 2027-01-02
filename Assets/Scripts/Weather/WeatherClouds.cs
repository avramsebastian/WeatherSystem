using UnityEngine;

public class WeatherClouds : MonoBehaviour
{
    private const int PuffsPerCloud = 8;
    private const float ParticleLifetime = 1000f;

    [SerializeField] private ParticleSystem cloudParticles;
    [SerializeField] private WindController windController;
    [SerializeField] private DayNightCycle dayNightCycle;
    [SerializeField, Range(10, 120)] private int cloudCount = 60;
    [SerializeField] private float areaSize = 900f;
    [SerializeField] private float altitude = 140f;
    [SerializeField] private float stormAltitude = 115f;
    [SerializeField] private float horizonDrop = 45f;
    [SerializeField] private float driftSpeed = 1f;
    [SerializeField] private float windSpeed = 8f;
    [SerializeField] private float changeSpeed = 0.5f;
    [SerializeField, Range(0f, 1f)] private float opacity = 0.75f;
    [SerializeField] private Color lightColor = Color.white;
    [SerializeField] private Color darkColor = new Color(0.35f, 0.37f, 0.42f);
    [SerializeField] private Color sunsetColor = new Color(1f, 0.68f, 0.5f);
    [SerializeField] private Color nightColor = new Color(0.14f, 0.17f, 0.25f);

    private ParticleSystem.Particle[] particles;
    private Vector2[] cloudPositions;
    private Vector3[] puffOffsets;
    private float[] puffSizes;
    private float[] puffShades;
    private Vector2 drift;
    private float clouds;
    private float darkness;
    private bool hasWeather;

    private void Awake()
    {
        if (cloudParticles == null) cloudParticles = GetComponent<ParticleSystem>();
        if (windController == null) windController = FindAnyObjectByType<WindController>();
        if (dayNightCycle == null) dayNightCycle = FindAnyObjectByType<DayNightCycle>();

        CreateClouds();
    }

    private void LateUpdate()
    {
        WeatherManager manager = WeatherManager.Instance;
        Camera activeCamera = Camera.main;
        if (manager == null || activeCamera == null) return;

        UpdateWeather(manager);
        UpdateDrift(manager);
        UpdateParticles(activeCamera.transform.position, GetColor(manager.CurrentValues.Fog));
    }

    private void CreateClouds()
    {
        int puffCount = cloudCount * PuffsPerCloud;
        particles = new ParticleSystem.Particle[puffCount];
        cloudPositions = new Vector2[cloudCount];
        puffOffsets = new Vector3[puffCount];
        puffSizes = new float[puffCount];
        puffShades = new float[puffCount];

        ParticleSystem.MainModule main = cloudParticles.main;
        main.maxParticles = puffCount;

        Vector2 start = new Vector2(Random.value, Random.value);
        for (int i = 0; i < cloudCount; i++)
        {
            cloudPositions[i] = new Vector2(
                Mathf.Repeat(start.x + i * 0.7549f, 1f),
                Mathf.Repeat(start.y + i * 0.5698f, 1f)) * areaSize;
            CreatePuffs(i);
        }
    }

    private void CreatePuffs(int cloud)
    {
        float length = Random.Range(80f, 140f);
        Quaternion heading = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        for (int i = 0; i < PuffsPerCloud; i++)
        {
            int index = cloud * PuffsPerCloud + i;
            float along = i / (PuffsPerCloud - 1f) * 2f - 1f;
            float middle = 1f - along * along;
            float height = Random.value;
            float size = Mathf.Lerp(38f, 68f, middle) * Random.Range(0.85f, 1.15f);

            Vector3 offset = new Vector3(
                along * length * 0.5f,
                size * 0.3f + height * middle * 25f,
                Random.Range(-0.2f, 0.2f) * length);

            puffOffsets[index] = heading * offset;
            puffSizes[index] = size;
            puffShades[index] = Mathf.Lerp(0.82f, 1f, height);
            particles[index].rotation = Random.Range(0f, 360f);
            particles[index].startLifetime = ParticleLifetime;
        }
    }

    private void UpdateWeather(WeatherManager manager)
    {
        WeatherValues early = manager.GetValues(0f, 0.4f);
        WeatherValues late = manager.GetValues(0.4f, 1f);
        float targetClouds = Mathf.Max(early.Clouds, late.Clouds);
        float targetDarkness = Mathf.Max(early.CloudDarkness, late.CloudDarkness);

        float step = hasWeather ? changeSpeed * Time.unscaledDeltaTime : 1f;
        clouds = Mathf.MoveTowards(clouds, targetClouds, step);
        darkness = Mathf.MoveTowards(darkness, targetDarkness, step);
        hasWeather = true;
    }

    private void UpdateDrift(WeatherManager manager)
    {
        Vector3 direction = windController != null ? windController.WindDirection : Vector3.forward;
        float speed = driftSpeed + manager.GetValues(0f, 0.6f).WindStrength * windSpeed;
        drift += new Vector2(direction.x, direction.z) * (speed * Time.deltaTime);
        drift.x = Mathf.Repeat(drift.x, areaSize);
        drift.y = Mathf.Repeat(drift.y, areaSize);
    }

    private Color GetColor(float fog)
    {
        float daylight = dayNightCycle != null ? dayNightCycle.Daylight : 1f;
        float sunset = (1f - Mathf.Abs(daylight * 2f - 1f)) * (1f - darkness);

        Color color = Color.Lerp(lightColor, darkColor, darkness);
        color *= Color.Lerp(nightColor, Color.white, daylight);
        color = Color.Lerp(color, color * sunsetColor, sunset);
        return Color.Lerp(color, RenderSettings.fogColor, fog * fog * 0.8f);
    }

    private void UpdateParticles(Vector3 center, Color color)
    {
        float half = areaSize * 0.5f;
        float height = Mathf.Lerp(altitude, stormAltitude, darkness);
        float weatherScale = Mathf.Lerp(0.75f, 1.35f, clouds);

        for (int i = 0; i < cloudCount; i++)
        {
            float x = Mathf.Repeat(cloudPositions[i].x + drift.x - center.x + half, areaSize) - half;
            float z = Mathf.Repeat(cloudPositions[i].y + drift.y - center.z + half, areaSize) - half;
            float distance = Mathf.Clamp01((x * x + z * z) / (half * half));
            Vector3 position = new Vector3(center.x + x, height - horizonDrop * distance, center.z + z);

            float visible = Mathf.SmoothStep(0f, 1f, (clouds * 1.12f - (float)i / cloudCount) / 0.12f);
            float edge = Mathf.Clamp01((half - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z))) / 120f);
            float scale = weatherScale * Mathf.Lerp(0.5f, 1f, visible);

            for (int j = 0; j < PuffsPerCloud; j++)
            {
                int index = i * PuffsPerCloud + j;
                Color puffColor = color * puffShades[index];
                puffColor.a = opacity * visible * edge;

                particles[index].position = position + puffOffsets[index] * scale;
                particles[index].startSize = puffSizes[index] * scale;
                particles[index].startColor = puffColor;
                particles[index].remainingLifetime = ParticleLifetime;
            }
        }

        cloudParticles.SetParticles(particles, particles.Length);
    }
}
