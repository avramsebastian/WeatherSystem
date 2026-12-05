using UnityEngine;

public class WeatherWindLink : MonoBehaviour
{
    [SerializeField] private WindController windController;
    [SerializeField, Range(0f, 1f)] private float stageStart = 0f;
    [SerializeField, Range(0f, 1f)] private float stageEnd = 0.6f;

    private void Update()
    {
        WeatherManager manager = WeatherManager.Instance;
        if (manager == null || windController == null) return;

        windController.SetWindIntensity(manager.GetValues(stageStart, stageEnd).WindStrength);
    }
}