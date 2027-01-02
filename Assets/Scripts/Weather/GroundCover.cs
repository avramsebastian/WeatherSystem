using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GroundCover : MonoBehaviour
{
    [SerializeField] private Terrain terrain;
    [SerializeField, Range(16, 512)] private int resolution = 256;
    [SerializeField] private float depth = 0.35f;
    [SerializeField] private float unevenness = 0.25f;
    [SerializeField] private float patchSize = 6f;
    [SerializeField, Range(0f, 90f)] private float maxSlope = 90f;

    private MeshRenderer meshRenderer;
    private Mesh mesh;
    private Material material;
    private Color baseColor;

    private void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        meshRenderer.enabled = false;
        material = meshRenderer.material;
        baseColor = material.color;

        if (terrain == null) terrain = Terrain.activeTerrain;
        if (terrain == null) return;

        mesh = BuildMesh();
        GetComponent<MeshFilter>().sharedMesh = mesh;
        transform.SetPositionAndRotation(terrain.transform.position, Quaternion.identity);
    }

    private void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
        if (material != null) Destroy(material);
    }

    public void SetAmount(float amount)
    {
        if (mesh == null) return;

        meshRenderer.enabled = amount > 0.001f;
        Vector3 position = terrain.transform.position;
        position.y += Mathf.Lerp(-0.05f, depth, amount);
        transform.position = position;
    }

    public void SetOpacity(float opacity)
    {
        if (mesh == null) return;

        SetAmount(opacity > 0.001f ? 1f : 0f);
        Color color = baseColor;
        color.a *= opacity;
        material.color = color;
    }

    private Mesh BuildMesh()
    {
        TerrainData data = terrain.terrainData;
        int side = resolution + 1;
        Vector3[] vertices = new Vector3[side * side];
        Vector3[] normals = new Vector3[side * side];
        Vector2[] uvs = new Vector2[side * side];
        int[] triangles = new int[resolution * resolution * 6];

        for (int z = 0; z < side; z++)
        {
            for (int x = 0; x < side; x++)
            {
                float u = (float)x / resolution;
                float v = (float)z / resolution;
                float worldX = u * data.size.x;
                float worldZ = v * data.size.z;
                float noise = Mathf.Clamp01(Mathf.PerlinNoise(worldX / patchSize, worldZ / patchSize));
                float height = data.GetInterpolatedHeight(u, v) - noise * unevenness;
                if (data.GetSteepness(u, v) > maxSlope) height -= 0.5f;

                vertices[z * side + x] = new Vector3(worldX, height, worldZ);
                uvs[z * side + x] = new Vector2(worldX, worldZ);
                normals[z * side + x] = data.GetInterpolatedNormal(u, v);
            }
        }

        int index = 0;
        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                int corner = z * side + x;
                triangles[index++] = corner;
                triangles[index++] = corner + side;
                triangles[index++] = corner + 1;
                triangles[index++] = corner + 1;
                triangles[index++] = corner + side;
                triangles[index++] = corner + side + 1;
            }
        }

        Mesh result = new Mesh { name = "GroundCover", indexFormat = IndexFormat.UInt32 };
        result.vertices = vertices;
        result.normals = normals;
        result.uv = uvs;
        result.triangles = triangles;
        result.RecalculateBounds();
        return result;
    }
}
