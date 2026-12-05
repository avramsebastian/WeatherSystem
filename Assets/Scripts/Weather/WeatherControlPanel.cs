using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WeatherControlPanel : MonoBehaviour
{
    [SerializeField] private DayNightCycle dayNightCycle;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Dropdown fromDropdown;
    [SerializeField] private TMP_Dropdown toDropdown;
    [SerializeField] private Slider transitionSlider;
    [SerializeField] private TMP_Text transitionValue;
    [SerializeField] private Button startTransitionButton;
    [SerializeField] private Slider intensitySlider;
    [SerializeField] private TMP_Text intensityValue;
    [SerializeField] private Toggle autoCycleToggle;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resetButton;
    [SerializeField] private Button mainMenuButton;

    private WeatherManager manager;
    private TMP_Text pauseButtonText;

    private void Start()
    {
        manager = WeatherManager.Instance;
        if (manager == null)
        {
            Debug.LogWarning("WeatherControlPanel: no WeatherManager in the scene.");
            enabled = false;
            return;
        }

        if (dayNightCycle == null) dayNightCycle = FindAnyObjectByType<DayNightCycle>();
        if (pauseButton != null) pauseButtonText = pauseButton.GetComponentInChildren<TMP_Text>();

        FillDropdowns();
        SetupSliders();
        AddListeners();

        manager.WeatherChanged += RefreshFromManager;
        RefreshFromManager();
    }

    private void OnDestroy()
    {
        if (manager != null) manager.WeatherChanged -= RefreshFromManager;
    }

    private void Update()
    {
        if (statusText != null)
        {
            string time = dayNightCycle != null ? dayNightCycle.FormattedTime : "--:--";
            statusText.text = $"{manager.CurrentWeatherName}  |  {time}  |  {manager.Temperature:0}°C";
        }

        if (transitionSlider != null) transitionSlider.SetValueWithoutNotify(manager.Transition);
        if (transitionValue != null) transitionValue.text = $"{Mathf.RoundToInt(manager.Transition * 100f)}%";

        if (intensitySlider != null) intensitySlider.SetValueWithoutNotify(manager.Intensity);
        if (intensityValue != null) intensityValue.text = $"{Mathf.RoundToInt(manager.Intensity * 100f)}%";
    }

    private void FillDropdowns()
    {
        List<string> names = new List<string>();
        foreach (WeatherPreset preset in manager.Presets)
            names.Add(preset != null ? preset.DisplayName : "-");

        foreach (TMP_Dropdown dropdown in new[] { fromDropdown, toDropdown })
        {
            if (dropdown == null) continue;
            dropdown.ClearOptions();
            dropdown.AddOptions(names);
        }
    }

    private void SetupSliders()
    {
        foreach (Slider slider in new[] { transitionSlider, intensitySlider })
        {
            if (slider == null) continue;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
        }
    }

    private void AddListeners()
    {
        if (fromDropdown != null) fromDropdown.onValueChanged.AddListener(OnFromChanged);
        if (toDropdown != null) toDropdown.onValueChanged.AddListener(OnToChanged);
        if (transitionSlider != null) transitionSlider.onValueChanged.AddListener(manager.SetTransition);
        if (intensitySlider != null) intensitySlider.onValueChanged.AddListener(manager.SetIntensity);
        if (startTransitionButton != null) startTransitionButton.onClick.AddListener(manager.StartTransition);
        if (pauseButton != null) pauseButton.onClick.AddListener(manager.TogglePause);
        if (resetButton != null) resetButton.onClick.AddListener(manager.ResetSimulation);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OpenMainMenu);
    }

    private void OnFromChanged(int index)
    {
        manager.SetFrom(manager.Presets[index]);
    }

    private void OnToChanged(int index)
    {
        manager.SetTo(manager.Presets[index]);
    }

    private void RefreshFromManager()
    {
        SetDropdown(fromDropdown, manager.From);
        SetDropdown(toDropdown, manager.To);

        if (pauseButtonText != null) pauseButtonText.text = manager.IsPaused ? "Resume" : "Pause";
    }

    private void SetDropdown(TMP_Dropdown dropdown, WeatherPreset preset)
    {
        if (dropdown == null || preset == null) return;
        int index = System.Array.IndexOf(manager.Presets, preset);
        if (index >= 0) dropdown.SetValueWithoutNotify(index);
    }

    private void OpenMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}