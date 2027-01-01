using UnityEngine;

/// <summary>
/// Crossfades ambient weather audio clips smoothly based on WeatherManager values.
/// Thunder clips (Thunder1..3) are triggered per lightning strike by WeatherLightning.
/// </summary>
public class WeatherAudio : MonoBehaviour
{
    [Header("Weather Audio Clips")]
    [SerializeField] private AudioClip clearClip;
    [SerializeField] private AudioClip lightRainClip;
    [SerializeField] private AudioClip heavyRainClip;
    [SerializeField] private AudioClip lightWindClip;
    [SerializeField] private AudioClip heavyWindClip;
    [SerializeField] private AudioClip snowClip;
    [SerializeField] private AudioClip fogClip;

    [Header("Volume & Transitions")]
    [SerializeField, Range(0f, 1f)] private float masterVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float clearMaxVolume = 0.55f;
    [SerializeField, Range(0f, 1f)] private float rainMaxVolume = 0.85f;
    [SerializeField, Range(0f, 1f)] private float windMaxVolume = 0.70f;
    [SerializeField, Range(0f, 1f)] private float snowMaxVolume = 0.65f;
    [SerializeField, Range(0f, 1f)] private float fogMaxVolume = 0.55f;
    [SerializeField] private float fadeSpeed = 2.5f;

    private AudioSource clearSource;
    private AudioSource lightRainSource;
    private AudioSource heavyRainSource;
    private AudioSource lightWindSource;
    private AudioSource heavyWindSource;
    private AudioSource snowSource;
    private AudioSource fogSource;

    private AudioSource[] allSources;
    private bool wasPaused;

    private void Awake()
    {
        // Silence any unused default AudioSource on this root object
        AudioSource rootSource = GetComponent<AudioSource>();
        if (rootSource != null)
        {
            rootSource.playOnAwake = false;
            rootSource.volume = 0f;
        }

        clearSource = CreateLoopingLayer("Audio_Clear", clearClip);
        lightRainSource = CreateLoopingLayer("Audio_LightRain", lightRainClip);
        heavyRainSource = CreateLoopingLayer("Audio_HeavyRain", heavyRainClip);
        lightWindSource = CreateLoopingLayer("Audio_LightWind", lightWindClip);
        heavyWindSource = CreateLoopingLayer("Audio_HeavyWind", heavyWindClip);
        snowSource = CreateLoopingLayer("Audio_Snow", snowClip);
        fogSource = CreateLoopingLayer("Audio_Fog", fogClip);

        allSources = new[]
        {
            clearSource, lightRainSource, heavyRainSource,
            lightWindSource, heavyWindSource, snowSource, fogSource
        };
    }

    private void Update()
    {
        bool isPaused = Time.timeScale <= 0.0001f;
        if (isPaused != wasPaused)
        {
            wasPaused = isPaused;
            foreach (AudioSource src in allSources)
            {
                if (src == null) continue;
                if (isPaused) src.Pause();
                else if (src.volume > 0.001f) src.UnPause();
            }
        }
        if (isPaused) return;

        WeatherManager manager = WeatherManager.Instance;
        if (manager == null) return;

        WeatherValues values = manager.CurrentValues;

        // Rain: LightRain peaks around 0.45, crossfades smoothly into HeavyRain above 0.55
        float rain = Mathf.Clamp01(values.Rain);
        float heavyRainWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.90f, rain));
        float lightRainTarget = rain * (1f - heavyRainWeight * 0.75f) * rainMaxVolume;
        float heavyRainTarget = rain * heavyRainWeight * rainMaxVolume;

        // Wind: LightWind for gentle breeze / cloudy, HeavyWind for Windy & Storm
        float windNorm = Mathf.Clamp01(values.WindStrength / 1.5f);
        float heavyWindWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.85f, windNorm));
        float lightWindTarget = windNorm * (1f - heavyWindWeight * 0.7f) * windMaxVolume;
        float heavyWindTarget = windNorm * heavyWindWeight * windMaxVolume;

        // Snow & Fog
        float snowTarget = Mathf.Clamp01(values.Snow) * snowMaxVolume;
        float fogTarget = Mathf.Clamp01(values.Fog) * fogMaxVolume;

        // Clear ambience: audible when weather is calm/clear, fades out as other weather increases
        float activeWeather = Mathf.Max(rain, Mathf.Max(values.Snow, Mathf.Max(values.Fog, windNorm * 0.8f)));
        float clearTarget = Mathf.Clamp01(1f - activeWeather * 1.4f) * clearMaxVolume;

        float dt = Time.deltaTime;
        UpdateSourceVolume(clearSource, clearTarget * masterVolume, dt);
        UpdateSourceVolume(lightRainSource, lightRainTarget * masterVolume, dt);
        UpdateSourceVolume(heavyRainSource, heavyRainTarget * masterVolume, dt);
        UpdateSourceVolume(lightWindSource, lightWindTarget * masterVolume, dt);
        UpdateSourceVolume(heavyWindSource, heavyWindTarget * masterVolume, dt);
        UpdateSourceVolume(snowSource, snowTarget * masterVolume, dt);
        UpdateSourceVolume(fogSource, fogTarget * masterVolume, dt);
    }

    private AudioSource CreateLoopingLayer(string childName, AudioClip clip)
    {
        if (clip == null) return null;

        GameObject go = new GameObject(childName);
        go.transform.SetParent(transform, false);

        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 0f; // 2D ambient weather sound
        src.volume = 0f;
        return src;
    }

    private void UpdateSourceVolume(AudioSource src, float targetVolume, float dt)
    {
        if (src == null || src.clip == null) return;

        src.volume = Mathf.MoveTowards(src.volume, targetVolume, fadeSpeed * dt);

        if (src.volume > 0.002f)
        {
            if (!src.isPlaying) src.Play();
        }
        else if (src.isPlaying && targetVolume <= 0.001f)
        {
            src.Stop();
        }
    }
}
