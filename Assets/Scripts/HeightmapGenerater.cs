using UnityEngine;

public class HeightmapGenerater : MonoBehaviour
{
    [Header("Noise Settings")]
    public int seed = 0;
    public float scale = 20f;
    public float heightMultiplier = 20f;

    [Header("Heightmap Resolution")]
    public int resolution = 513;

    private Terrain terrain;
    private TerrainData terrainData;

    void Start()
    {
        terrain = GetComponent<Terrain>();
        terrainData = GetComponent<TerrainData>();

        GenerateTerrain();
    }

    public void GenerateTerrain()
    {
        float[,] heights = GenerateHeights();
        terrainData.heightmapResolution = resolution;
        terrainData.SetHeights(0, 0, heights);
    }

    float[,] GenerateHeights()
    {
        float[,] heights = new float[resolution, resolution];

        System.Random prng = new System.Random(seed);
        float offsetX = prng.Next(-100000, 100000);
        float offsetZ = prng.Next(-100000, 100000);

        for (int x = 0; x < resolution; x++)
        {
            for (int z = 0; z < resolution; z++)
            {
                float xCoord = (float)x / resolution * scale + offsetX;
                float zCoord = (float)z / resolution * scale + offsetZ;

                float noiseValue = Mathf.PerlinNoise(xCoord, zCoord);

                heights[z, x] = noiseValue * (heightMultiplier / terrainData.size.y);
            }
        }

        return heights;
    }

    void Update()
    {
        
    }
}
