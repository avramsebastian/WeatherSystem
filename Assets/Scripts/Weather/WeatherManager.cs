using System;
using UnityEngine;

public class WeatherManager : MonoBehaviour
{
    public static WeatherManager Instance { get; private set; }

    [SerializeField] private WeatherPreset[] presets;
    [SerializeField] private WeatherPreset startWeather;
    [SerializeField] private DayNightCycle dayNightCycle;
    [SerializeField] private float transitionDuration = 15f;
    [SerializeField, Range(0f, 1f)] private float intensity = 1f;
    [SerializeField, Range(0f, 24f)] private float resetHour = 12f;

    private WeatherPreset fromPreset;
    private WeatherPreset toPreset;
    private WeatherValues fromValues;
    private float transition;
    private bool isTransitioning;
    private bool isPaused;

    public event Action WeatherChanged;
    public event Action SimulationReset;

    public WeatherPreset[] Presets => presets;
    public WeatherPreset From => fromPreset;
    public WeatherPreset To => toPreset;
    public float Transition => transition;
    public float Intensity => intensity;
    public bool IsTransitioning => isTransitioning;
    public bool IsPaused => isPaused;
    public WeatherValues CurrentValues => GetValues(0f, 1f);
    public float Temperature => CalculateTemperature();

    public string CurrentWeatherName
    {
        get
        {
            if (fromPreset == null) return "-";
            if (transition <= 0f || toPreset == null || toPreset == fromPreset) return fromPreset.DisplayName;
            return $"{fromPreset.DisplayName} -> {toPreset.DisplayName} ({Mathf.RoundToInt(transition * 100f)}%)";
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (dayNightCycle == null) dayNightCycle = FindAnyObjectByType<DayNightCycle>();
        ApplyStartWeather();
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (isPaused || !isTransitioning) return;

        transition += Time.deltaTime / Mathf.Max(transitionDuration, 0.01f);
        if (transition >= 1f) CompleteTransition();
    }

    public WeatherValues GetValues(float stageStart, float stageEnd)
    {
        WeatherValues target = toPreset != null ? toPreset.Values : fromValues;
        float smooth = Mathf.SmoothStep(0f, 1f, transition);
        float staged = Mathf.InverseLerp(stageStart, stageEnd, smooth);
        return WeatherValues.Lerp(fromValues, target, staged).WithIntensity(intensity);
    }

    public WeatherPreset GetPreset(WeatherType type)
    {
        foreach (WeatherPreset preset in presets)
            if (preset != null && preset.Type == type) return preset;
        return null;
    }

    public void SetFrom(WeatherPreset preset)
    {
        if (preset == null) return;

        fromPreset = preset;
        fromValues = preset.Values;
        transition = 0f;
        isTransitioning = false;
        NotifyChanged();
    }

    public void SetTo(WeatherPreset preset)
    {
        if (preset == null || preset == toPreset) return;

        if (transition > 0f && toPreset != null)
        {
            fromValues = WeatherValues.Lerp(fromValues, toPreset.Values, Mathf.SmoothStep(0f, 1f, transition));
            if (transition >= 0.5f) fromPreset = toPreset;
        }

        toPreset = preset;
        transition = 0f;
        NotifyChanged();
    }

    public void StartTransition()
    {
        if (toPreset == null || (toPreset == fromPreset && transition <= 0f)) return;
        isTransitioning = true;
        NotifyChanged();
    }

    public void TransitionTo(WeatherPreset preset)
    {
        SetTo(preset);
        StartTransition();
    }

    public void SetTransition(float value)
    {
        transition = Mathf.Clamp01(value);
        isTransitioning = false;
    }

    public void SetIntensity(float value)
    {
        intensity = Mathf.Clamp01(value);
    }

    public void SetPaused(bool paused)
    {
        isPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        NotifyChanged();
    }

    public void TogglePause()
    {
        SetPaused(!isPaused);
    }

    public void ResetSimulation()
    {
        isPaused = false;
        Time.timeScale = 1f;
        intensity = 1f;
        ApplyStartWeather();
        if (dayNightCycle != null) dayNightCycle.SetTime(resetHour);
        SimulationReset?.Invoke();
        NotifyChanged();
    }

    private void ApplyStartWeather()
    {
        WeatherPreset preset = startWeather != null ? startWeather : (presets != null && presets.Length > 0 ? presets[0] : null);
        if (preset == null) return;

        fromPreset = preset;
        toPreset = preset;
        fromValues = preset.Values;
        transition = 0f;
        isTransitioning = false;
    }

    private void CompleteTransition()
    {
        fromPreset = toPreset;
        fromValues = toPreset.Values;
        transition = 0f;
        isTransitioning = false;
        NotifyChanged();
    }

    private float CalculateTemperature()
    {
        WeatherValues values = CurrentValues;
        float hour = dayNightCycle != null ? dayNightCycle.CurrentHour : 12f;
        float daily = (Mathf.Cos((hour - 15f) / 24f * Mathf.PI * 2f) + 1f) * 0.5f;
        return Mathf.Lerp(values.MinTemperature, values.MaxTemperature, daily);
    }

    private void NotifyChanged()
    {
        WeatherChanged?.Invoke();
    }
}