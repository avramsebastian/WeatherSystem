using UnityEngine;

public class WeatherGround : MonoBehaviour
{
    [SerializeField] private Transform[] puddles;
    [SerializeField] private GroundCover waterLayer;
    [SerializeField] private GroundCover snowLayer;
    [SerializeField, Range(0f, 1f)] private float stageStart = 0.5f;
    [SerializeField, Range(0f, 1f)] private float stageEnd = 1f;
    [SerializeField, Range(0f, 1f)] private float puddleStart = 0.4f;
    [SerializeField, Range(0f, 1f)] private float waterStart = 0.15f;
    [SerializeField] private float wetSpeed = 0.1f;
    [SerializeField] private float drySpeed = 0.03f;
    [SerializeField] private float snowDelay = 8f;
    [SerializeField] private float snowSpeed = 0.02f;
    [SerializeField] private float meltSpeed = 0.04f;

    private float wetness;
    private float snowCover;
    private float snowingTime;
    private float appliedWetness = -1f;
    private float appliedSnow = -1f;
    private Vector3[] puddleScales;
    private WeatherManager manager;

    public float Wetness => wetness;
    public float SnowCover => snowCover;

    private void Awake()
    {
        puddleScales = new Vector3[puddles.Length];
        for (int i = 0; i < puddles.Length; i++)
            puddleScales[i] = puddles[i].localScale;
    }

    private void Start()
    {
        manager = WeatherManager.Instance;
        if (manager != null) manager.SimulationReset += Clear;
        ApplyGround();
    }

    private void OnDestroy()
    {
        if (manager != null) manager.SimulationReset -= Clear;
    }

    private void Update()
    {
        if (manager == null || manager.IsPaused) return;

        WeatherValues values = manager.GetValues(stageStart, stageEnd);
        float wetChange = values.Wetness > wetness ? wetSpeed : drySpeed;
        wetness = Mathf.MoveTowards(wetness, values.Wetness, wetChange * Time.deltaTime);

        bool isSnowing = values.Snow > 0.05f;
        snowingTime = isSnowing ? snowingTime + Time.deltaTime : 0f;

        if (isSnowing && snowingTime > snowDelay)
            snowCover += values.Snow * snowSpeed * Time.deltaTime;
        else if (!isSnowing && manager.Temperature > 0f)
            snowCover -= meltSpeed * Time.deltaTime;
        snowCover = Mathf.Clamp01(snowCover);

        ApplyGround();
    }

    private void Clear()
    {
        wetness = 0f;
        snowCover = 0f;
        snowingTime = 0f;
        ApplyGround();
    }

    private void ApplyGround()
    {
        if (Mathf.Approximately(appliedWetness, wetness) && Mathf.Approximately(appliedSnow, snowCover)) return;
        appliedWetness = wetness;
        appliedSnow = snowCover;

        float puddleSize = Mathf.InverseLerp(puddleStart, 1f, wetness) * (1f - snowCover);
        for (int i = 0; i < puddles.Length; i++)
        {
            puddles[i].gameObject.SetActive(puddleSize > 0.01f);
            puddles[i].localScale = puddleScales[i] * puddleSize;
        }

        float water = Mathf.InverseLerp(waterStart, 1f, wetness) * (1f - snowCover);
        if (waterLayer != null) waterLayer.SetOpacity(water);
        if (snowLayer != null) snowLayer.SetAmount(snowCover);
    }
}
