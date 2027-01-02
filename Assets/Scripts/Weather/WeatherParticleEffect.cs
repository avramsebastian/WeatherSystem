using System.Collections.Generic;
using UnityEngine;

public enum WeatherChannel
{
    Rain,
    Snow,
    Clouds,
    Fog
}

public class WeatherParticleEffect : MonoBehaviour
{
    [SerializeField] private WeatherChannel channel;
    [SerializeField, Range(0f, 1f)] private float stageStart = 0f;
    [SerializeField, Range(0f, 1f)] private float stageEnd = 1f;
    [SerializeField, Range(0f, 1f)] private float fadeOutStart = 0f;
    [SerializeField, Range(0f, 1f)] private float fadeOutEnd = 0.6f;
    [SerializeField] private bool tintByCloudDarkness;
    [SerializeField] private Color lightColor = Color.white;
    [SerializeField] private Color darkColor = new Color(0.35f, 0.37f, 0.42f, 1f);

    private readonly List<ParticleSystem> systems = new List<ParticleSystem>();
    private readonly List<float> baseRates = new List<float>();

    private void Awake()
    {
        foreach (ParticleSystem system in GetComponentsInChildren<ParticleSystem>(true))
        {
            Transform parent = system.transform.parent;
            if (parent != null && parent.GetComponentInParent<ParticleSystem>() != null) continue;

            systems.Add(system);
            baseRates.Add(system.emission.rateOverTimeMultiplier);
        }
    }

    private void Start()
    {
        ApplyWeather();
        foreach (ParticleSystem system in systems) system.Play();
    }

    private void Update()
    {
        ApplyWeather();
    }

    private void ApplyWeather()
    {
        WeatherManager manager = WeatherManager.Instance;
        if (manager == null) return;

        WeatherValues values = manager.GetValues(stageStart, stageEnd);
        WeatherValues fadeOutValues = manager.GetValues(fadeOutStart, fadeOutEnd);
        float amount = Mathf.Min(GetAmount(values), GetAmount(fadeOutValues));

        for (int i = 0; i < systems.Count; i++)
        {
            ParticleSystem.EmissionModule emission = systems[i].emission;
            emission.rateOverTimeMultiplier = baseRates[i] * amount;

            if (tintByCloudDarkness)
            {
                ParticleSystem.MainModule main = systems[i].main;
                main.startColor = Color.Lerp(lightColor, darkColor, values.CloudDarkness);
            }
        }
    }

    private float GetAmount(WeatherValues values)
    {
        switch (channel)
        {
            case WeatherChannel.Rain: return values.Rain;
            case WeatherChannel.Snow: return values.Snow;
            case WeatherChannel.Clouds: return values.Clouds;
            case WeatherChannel.Fog: return values.Fog;
            default: return 0f;
        }
    }
}