using UnityEngine;

[CreateAssetMenu(fileName = "WeatherPreset", menuName = "Weather/Weather Preset")]
public class WeatherPreset : ScriptableObject
{
    [SerializeField] private WeatherType type;
    [SerializeField] private string displayName;
    [SerializeField] private WeatherValues values;

    public WeatherType Type => type;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? type.ToString() : displayName;
    public WeatherValues Values => values;
}