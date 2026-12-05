using UnityEngine;

public class WeatherWindSlant : MonoBehaviour
{
    [SerializeField] private WindController windController;
    [SerializeField] private float slantSpeed = 6f;
    [SerializeField, Range(0f, 1f)] private float stageStart = 0f;
    [SerializeField, Range(0f, 1f)] private float stageEnd = 0.6f;

    private ParticleSystem[] systems;

    private void Awake()
    {
        if (windController == null)
            windController = FindAnyObjectByType<WindController>();

        systems = GetComponentsInChildren<ParticleSystem>(true);
    }

    private void Update()
    {
        WeatherManager manager = WeatherManager.Instance;
        if (manager == null || windController == null) return;

        float strength = manager.GetValues(stageStart, stageEnd).WindStrength;
        Vector3 wind = windController.WindDirection * strength * slantSpeed;

        foreach (ParticleSystem system in systems)
        {
            Transform parent = system.transform.parent;
            if (parent != null && parent.GetComponentInParent<ParticleSystem>() != null) continue;

            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = wind.x;
            velocity.y = 0f;
            velocity.z = wind.z;
        }
    }
}