using UnityEngine;

public class WeatherFog : MonoBehaviour
{
    [SerializeField] private DayNightCycle dayNightCycle;
    [SerializeField, Range(0f, 0.1f)] private float maxDensity = 0.03f;
    [SerializeField] private Color dayColor = new Color(0.78f, 0.82f, 0.86f);
    [SerializeField] private Color nightColor = new Color(0.11f, 0.14f, 0.21f);
    [SerializeField, Range(0f, 1f)] private float stormDarkening = 0.5f;

    private void Awake()
    {
        if (dayNightCycle == null) dayNightCycle = FindAnyObjectByType<DayNightCycle>();
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
    }

    private void Update()
    {
        WeatherManager manager = WeatherManager.Instance;
        if (manager == null) return;

        WeatherValues values = manager.CurrentValues;

        float daylight = dayNightCycle != null ? dayNightCycle.Daylight : 1f;

        Color color = Color.Lerp(nightColor, dayColor, daylight);
        color *= Mathf.Lerp(1f, 1f - stormDarkening, values.CloudDarkness);
        color.a = 1f;

        RenderSettings.fogColor = color;
        RenderSettings.fogDensity = maxDensity * values.Fog;
    }
}