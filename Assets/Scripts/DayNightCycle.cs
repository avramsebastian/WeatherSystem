using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    private const float MinLightIntensity = 0.001f;
    private static readonly int SkyExposureId = Shader.PropertyToID("_Exposure");

    [SerializeField] private Light sunLight;
    [SerializeField, Range(0f, 24f)] private float currentHour = 14.5f;
    [SerializeField] private float hoursPerSecond = 0.5f;
    [SerializeField] private Vector3 sunAxis = Vector3.right;
    [SerializeField] private Gradient sunColorByTime;
    [SerializeField]
    private AnimationCurve sunIntensityByTime = new AnimationCurve(
        new Keyframe(0f, 0.05f),
        new Keyframe(5.5f, 0.2f),
        new Keyframe(7f, 1.5f),
        new Keyframe(12f, 2.5f),
        new Keyframe(18f, 1.5f),
        new Keyframe(20f, 0.2f),
        new Keyframe(24f, 0.05f)
    );

    [SerializeField, Range(0f, 1f)] private float sunBrightness = 0.5f;
    [SerializeField, Range(4f, 9f)] private float sunriseHour = 6f;
    [SerializeField, Range(16f, 22f)] private float sunsetHour = 20f;
    [SerializeField] private Light moonLight;
    [SerializeField] private Color moonColor = new Color(0.55f, 0.68f, 1f);
    [SerializeField, Range(0f, 1f)] private float moonIntensity = 0.35f;
    [SerializeField, Range(0f, 1f)] private float nightReflection = 0.3f;
    [SerializeField, Range(0f, 1f)] private float nightAmbient = 0.48f;

    private Material defaultSkybox;
    private Material skybox;
    private float defaultSkyExposure;
    private float defaultAmbientIntensity;
    private float defaultReflectionIntensity;
    private Color defaultAmbientColor;

    public float CurrentHour => currentHour;
    public float Daylight => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.4f, 0.65f, SunHeight));

    private float SunHeight => Mathf.Sin(SunAngle * Mathf.Deg2Rad);

    private float SunAngle
    {
        get
        {
            float dayLength = sunsetHour - sunriseHour;
            float hoursSinceSunrise = Mathf.Repeat(currentHour - sunriseHour, 24f);
            if (hoursSinceSunrise < dayLength) return hoursSinceSunrise / dayLength * 180f;
            return 180f + (hoursSinceSunrise - dayLength) / (24f - dayLength) * 180f;
        }
    }

    public string FormattedTime
    {
        get
        {
            int totalMinutes = Mathf.FloorToInt((currentHour % 24f) * 60f);
            int hours = (totalMinutes / 60) % 24;
            int minutes = totalMinutes % 60;
            return $"{hours:00}:{minutes:00}";
        }
    }

    private void Awake()
    {
        defaultAmbientIntensity = RenderSettings.ambientIntensity;
        defaultReflectionIntensity = RenderSettings.reflectionIntensity;
        defaultAmbientColor = RenderSettings.ambientLight;

        defaultSkybox = RenderSettings.skybox;
        if (defaultSkybox != null && defaultSkybox.HasFloat(SkyExposureId))
        {
            skybox = new Material(defaultSkybox);
            defaultSkyExposure = skybox.GetFloat(SkyExposureId);
            RenderSettings.skybox = skybox;
        }

        if (sunLight == null)
        {
            sunLight = RenderSettings.sun != null ? RenderSettings.sun : FindAnyObjectByType<Light>();
        }

        if (sunColorByTime == null || sunColorByTime.colorKeys.Length == 0)
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(0.15f, 0.22f, 0.45f), 0.0f),
                    new GradientColorKey(new Color(1.0f, 0.55f, 0.35f), 0.25f),
                    new GradientColorKey(new Color(1.0f, 0.96f, 0.88f), 0.50f),
                    new GradientColorKey(new Color(1.0f, 0.48f, 0.25f), 0.75f),
                    new GradientColorKey(new Color(0.15f, 0.22f, 0.45f), 1.0f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                }
            );
            sunColorByTime = gradient;
        }
    }

    private void OnDestroy()
    {
        if (skybox == null) return;
        if (RenderSettings.skybox == skybox) RenderSettings.skybox = defaultSkybox;
        Destroy(skybox);
    }

    private void Start()
    {
        if (moonLight != null) return;

        GameObject moon = new GameObject("Moon");
        moon.transform.SetParent(transform);
        moonLight = moon.AddComponent<Light>();
        moonLight.type = LightType.Directional;
        moonLight.shadows = LightShadows.None;
        moonLight.intensity = MinLightIntensity;
    }

    private void Update()
    {
        if (hoursPerSecond > 0f)
        {
            currentHour = (currentHour + hoursPerSecond * Time.deltaTime) % 24f;
        }

        ApplySunState();
    }

    private void OnValidate()
    {
        currentHour = (currentHour % 24f + 24f) % 24f;
        if (Application.isPlaying)
        {
            ApplySunState();
        }
    }

    public void SetTime(float hour)
    {
        currentHour = (hour % 24f + 24f) % 24f;
        ApplySunState();
    }

    private void ApplySunState()
    {
        if (sunLight == null) return;

        float dayProgress = currentHour / 24f;
        float sunAngle = SunAngle;
        sunLight.transform.localRotation = Quaternion.Euler(sunAngle, -30f, 0f);

        Color baseColor = sunColorByTime.Evaluate(dayProgress);
        float sunHeight = SunHeight;
        float daylight = Daylight;
        float sunFade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.05f, 0.6f, sunHeight));
        float baseIntensity = sunIntensityByTime.Evaluate(currentHour) * sunFade * sunBrightness;
        float reflection = Mathf.Lerp(nightReflection, 1f, daylight);
        float moonlight = moonIntensity * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0f, sunHeight));

        WeatherManager manager = WeatherManager.Instance;
        if (manager != null)
        {
            WeatherValues weather = manager.GetValues(0f, 0.5f);
            sunLight.color = baseColor * weather.SunTint;
            sunLight.intensity = Mathf.Max(baseIntensity * weather.SunIntensity, MinLightIntensity);
            RenderSettings.ambientIntensity = Mathf.Lerp(nightAmbient * Mathf.Lerp(0.9f, 1f, weather.AmbientIntensity), weather.AmbientIntensity, daylight);
            RenderSettings.reflectionIntensity = reflection * Mathf.Lerp(1f, weather.AmbientIntensity, 0.5f);
            moonlight *= Mathf.Lerp(0.7f, 1f, weather.SunIntensity);
        }
        else
        {
            sunLight.color = baseColor;
            sunLight.intensity = baseIntensity;
            RenderSettings.ambientIntensity = defaultAmbientIntensity;
            RenderSettings.reflectionIntensity = defaultReflectionIntensity;
            RenderSettings.ambientLight = defaultAmbientColor;
        }

        if (skybox != null)
        {
            float skyBrightness = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.1f, 0.6f, sunHeight));
            skybox.SetFloat(SkyExposureId, defaultSkyExposure * Mathf.Lerp(0.1f, 1f, skyBrightness));
        }

        if (moonLight != null)
        {
            moonLight.transform.rotation = Quaternion.Euler(65f, -30f, 0f);
            moonLight.color = moonColor;
            moonLight.intensity = Mathf.Max(moonlight, MinLightIntensity);
        }

        if (RenderSettings.sun == null)
        {
            RenderSettings.sun = sunLight;
        }
    }
}