using UnityEngine;

[System.Serializable]
public struct WeatherValues
{
    [SerializeField, Range(0f, 1f)] private float rain;
    [SerializeField, Range(0f, 1f)] private float snow;
    [SerializeField, Range(0f, 1f)] private float clouds;
    [SerializeField, Range(0f, 1f)] private float cloudDarkness;
    [SerializeField, Range(0f, 1f)] private float fog;
    [SerializeField, Range(0f, 2f)] private float windStrength;
    [SerializeField, Range(0f, 1.5f)] private float sunIntensity;
    [SerializeField] private Color sunTint;
    [SerializeField, Range(0f, 1.5f)] private float ambientIntensity;
    [SerializeField, Range(0f, 1f)] private float lightningFrequency;
    [SerializeField, Range(0f, 1f)] private float wetness;
    [SerializeField] private float minTemperature;
    [SerializeField] private float maxTemperature;

    public float Rain => rain;
    public float Snow => snow;
    public float Clouds => clouds;
    public float CloudDarkness => cloudDarkness;
    public float Fog => fog;
    public float WindStrength => windStrength;
    public float SunIntensity => sunIntensity;
    public Color SunTint => sunTint;
    public float AmbientIntensity => ambientIntensity;
    public float LightningFrequency => lightningFrequency;
    public float Wetness => wetness;
    public float MinTemperature => minTemperature;
    public float MaxTemperature => maxTemperature;

    public static WeatherValues Lerp(WeatherValues a, WeatherValues b, float t)
    {
        t = Mathf.Clamp01(t);
        return new WeatherValues
        {
            rain = Mathf.Lerp(a.rain, b.rain, t),
            snow = Mathf.Lerp(a.snow, b.snow, t),
            clouds = Mathf.Lerp(a.clouds, b.clouds, t),
            cloudDarkness = Mathf.Lerp(a.cloudDarkness, b.cloudDarkness, t),
            fog = Mathf.Lerp(a.fog, b.fog, t),
            windStrength = Mathf.Lerp(a.windStrength, b.windStrength, t),
            sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
            sunTint = Color.Lerp(a.sunTint, b.sunTint, t),
            ambientIntensity = Mathf.Lerp(a.ambientIntensity, b.ambientIntensity, t),
            lightningFrequency = Mathf.Lerp(a.lightningFrequency, b.lightningFrequency, t),
            wetness = Mathf.Lerp(a.wetness, b.wetness, t),
            minTemperature = Mathf.Lerp(a.minTemperature, b.minTemperature, t),
            maxTemperature = Mathf.Lerp(a.maxTemperature, b.maxTemperature, t)
        };
    }

    public WeatherValues WithIntensity(float intensity)
    {
        intensity = Mathf.Clamp01(intensity);
        WeatherValues result = this;
        result.rain *= intensity;
        result.snow *= intensity;
        result.fog *= intensity;
        result.windStrength *= intensity;
        result.lightningFrequency *= intensity;
        result.clouds *= intensity;
        result.cloudDarkness *= intensity;
        result.wetness *= intensity;
        result.sunIntensity = Mathf.Lerp(1f, sunIntensity, intensity);
        result.ambientIntensity = Mathf.Lerp(1f, ambientIntensity, intensity);
        return result;
    }
}