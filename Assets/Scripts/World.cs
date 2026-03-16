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
    public bool useFBM = true;
    public int octaves = 4;
    [Range(0.1f, 0.9f)] public float persistence = 0.5f;
    public float lacunarity = 2.0f;

    [Header("Noise (Warp)")]
    public bool useDomainWarp = false;
    public float warpFrequency = 0.02f;
    public float warpAmplitude = 12f;

    private readonly Dictionary<Vector2Int, Chunk> chunks = new();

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

        if (simplex == null) simplex = new SimplexNoise2D();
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
        float sx = (worldX + OffsetX) * freq;
        float sz = (worldZ + OffsetZ) * freq;
        return BaseNoise01Scaled(sx, sz);
    }

    // Height sampler
    public float SampleHeight01(int worldX, int worldZ)
    {
        float baseFreq = Mathf.Max(noiseScale, 0.0001f);

        float x = worldX;
        float z = worldZ;

        if (useDomainWarp)
        {
            float wf = Mathf.Max(warpFrequency, 0.00001f);

            float wx = (BaseNoise01Scaled((x + OffsetX) * wf, (z + OffsetZ) * wf) * 2f - 1f) * warpAmplitude;
            float wz = (BaseNoise01Scaled((x + OffsetX + 1337f) * wf, (z + OffsetZ + 7331f) * wf) * 2f - 1f) * warpAmplitude;

            x += wx;
            z += wz;
        }

        // ✅ Toggle OFF: single octave
        if (!useFBM)
            return BaseNoise01Scaled((x + OffsetX) * baseFreq, (z + OffsetZ) * baseFreq);

        // ✅ Toggle ON: proper fBm
        float sum = 0f;
        float amp = 1f;
        float freq = baseFreq;
        float norm = 0f;

        int o = Mathf.Clamp(octaves, 1, 12);
        float p = Mathf.Clamp(persistence, 0.05f, 0.95f);
        float l = Mathf.Max(1.01f, lacunarity);

        for (int i = 0; i < o; i++)
        {
            float n = BaseNoise01Scaled((x + OffsetX) * freq, (z + OffsetZ) * freq);
            sum += n * amp;
            norm += amp;

            amp *= p;
            freq *= l;
        }

        return sum / Mathf.Max(norm, 0.0001f);
    }

    private float BaseNoise01Scaled(float sx, float sz)
    {
        switch (noiseAlgorithm)
        {
            case NoiseAlgorithm.Simplex:
                return simplex.Evaluate(sx, sz) * 0.5f + 0.5f; // [-1,1] -> [0,1]
            case NoiseAlgorithm.Perlin:
            default:
                return Mathf.PerlinNoise(sx, sz);
        }
    }
}

[System.Serializable]
public class BlockType
{
    public string name;
    public bool isSolid = true;
    public Material material;
}