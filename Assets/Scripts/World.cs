using System;
using System.Collections.Generic;
using UnityEngine;

public enum NoiseAlgorithm
{
    Perlin,
    Simplex
}

public class World : MonoBehaviour
{
    [Header("Chunk")]
    public Chunk chunkPrefab;
    public int worldSizeInChunks = 3;

    [Header("Block Types")]
    public BlockType[] blockTypes;

    [Header("Noise Settings")]
    public int seed = 12345;
    public float noiseScale = 0.05f;
    public int groundHeight = 15;
    public int heightMultiplier = 15;

    [Header("Noise Algorithm")]
    public NoiseAlgorithm noiseAlgorithm = NoiseAlgorithm.Perlin;

    [Header("Noise (fBm)")]
    public int octaves = 4;
    [Range(0.1f, 0.9f)] public float persistence = 0.5f;
    public float lacunarity = 2.0f;

    [Header("Noise (Warp)")]
    public bool useDomainWarp = false;
    public float warpFrequency = 0.02f;
    public float warpAmplitude = 12f;

    private readonly Dictionary<Vector2Int, Chunk> chunks = new();

    // ONE definition only:
    public float OffsetX { get; private set; }
    public float OffsetZ { get; private set; }

    private SimplexNoise2D simplex;

    void Start()
    {
        RecomputeNoiseState();
        GenerateWorld();
    }

    public void RecomputeNoiseState()
    {
        var prng = new System.Random(seed);
        OffsetX = prng.Next(-100000, 100000);
        OffsetZ = prng.Next(-100000, 100000);

        simplex ??= new SimplexNoise2D();
        simplex.SetSeed(seed); 
    }

    public void GenerateWorld()
    {
        foreach (var kvp in chunks)
            if (kvp.Value) Destroy(kvp.Value.gameObject);
        chunks.Clear();

        for (int z = 0; z < worldSizeInChunks; z++)
            for (int x = 0; x < worldSizeInChunks; x++)
                CreateChunk(new Vector2Int(x, z));
    }

    public Chunk CreateChunk(Vector2Int coord)
    {
        var c = Instantiate(chunkPrefab, transform);
        c.name = $"Chunk_{coord.x}_{coord.y}";
        c.Init(this, coord);

        chunks.Add(coord, c);
        return c;
    }

    public void RegenerateWorld()
    {
        RecomputeNoiseState();
        foreach (var c in chunks)
            c.Value.Regenerate();
    }

    public float SampleNoise01(int worldX, int worldZ)
    {
        float freq = Mathf.Max(noiseScale, 0.0001f);

        float x = (worldX + OffsetX) * freq;
        float z = (worldZ + OffsetZ) * freq;

        switch (noiseAlgorithm)
        {
            case NoiseAlgorithm.Simplex:
                return simplex.Evaluate(x, z) * 0.5f + 0.5f; 
            case NoiseAlgorithm.Perlin:
            default:
                return Mathf.PerlinNoise(x, z);
        }
    }

    public float SampleHeight01(int worldX, int worldZ)
    {
        float baseFreq = Mathf.Max(noiseScale, 0.0001f);

        float x = worldX;
        float z = worldZ;

        if (useDomainWarp)
        {
            float wf = Mathf.Max(warpFrequency, 0.00001f);

            float wx = (Mathf.PerlinNoise((x + OffsetX) * wf, (z + OffsetZ) * wf) * 2f - 1f) * warpAmplitude;
            float wz = (Mathf.PerlinNoise((x + OffsetX + 1337f) * wf, (z + OffsetZ + 7331f) * wf) * 2f - 1f) * warpAmplitude;

            x += wx;
            z += wz;
        }

        float sum = 0f;
        float amp = 1f;
        float freq = baseFreq;
        float norm = 0f;

        int o = Mathf.Clamp(octaves, 1, 12);

        for (int i = 0; i < o; i++)
        {
            float n = SampleNoise01(worldX, worldZ);
            sum += n * amp;
            norm += amp;

            amp *= persistence;
            freq *= lacunarity;
        }

        return sum / Mathf.Max(norm, 0.0001f);
    }
}

[System.Serializable]
public class BlockType
{
    public string name;
    public bool isSolid = true;
    public Material material;
}