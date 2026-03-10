// World.cs
using System.Collections.Generic;
using UnityEngine;

public class World : MonoBehaviour
{
    [Header("Chunk")]
    public Chunk chunkPrefab;
    public int worldSizeInChunks = 3;

    [Header("Block Types")]
    public BlockType[] blockTypes;

    [Header("Noise Settings")]
    public int seed;
    public float noiseScale;
    public int groundHeight;
    public int heightMultiplier;

    [Header("Noise (fBm)")]
    public int octaves = 4;              // 3–6 is typical
    [Range(0.1f, 0.9f)] public float persistence = 0.5f;  // amplitude drop per octave
    public float lacunarity = 2.0f;      // frequency multiplier per octave

    [Header("Noise (Warp)")]
    public bool useDomainWarp = false;
    public float warpFrequency = 0.02f;  // separate from noiseScale
    public float warpAmplitude = 12f;    // in voxel units

    readonly Dictionary<Vector2Int, Chunk> chunks = new();

    void Start()
    {
        RecomputeNoiseOffsets();
        GenerateWorld();
    }

    public void GenerateWorld()
    {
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
        RecomputeNoiseOffsets();

        foreach(var c in chunks)
        {
            c.Value.Regenerate();
        }
    }

    private float offsetX;
    private float offsetZ;

    public float OffsetX => offsetX;
    public float OffsetZ => offsetZ;

    public void RecomputeNoiseOffsets()
    {
        var prng = new System.Random(seed);
        offsetX = prng.Next(-100000, 100000);
        offsetZ = prng.Next(-100000, 100000);
    }

    public float SampleHeight01(int worldX, int worldZ)
    {
        // Base frequency
        float baseFreq = Mathf.Max(noiseScale, 0.0001f);

        // Optional: domain warp to break up obvious Perlin structure
        float x = worldX;
        float z = worldZ;

        if (useDomainWarp)
        {
            float wf = Mathf.Max(warpFrequency, 0.00001f);

            // two different warp noises so we don't warp equally in X and Z
            float wx = (Mathf.PerlinNoise((x + offsetX) * wf, (z + offsetZ) * wf) * 2f - 1f) * warpAmplitude;
            float wz = (Mathf.PerlinNoise((x + offsetX + 1337f) * wf, (z + offsetZ + 7331f) * wf) * 2f - 1f) * warpAmplitude;

            x += wx;
            z += wz;
        }

        // multiple octaves of Perlin
        float sum = 0f;
        float amp = 1f;
        float freq = baseFreq;
        float norm = 0f;

        for (int i = 0; i < octaves; i++)
        {
            float n = Mathf.PerlinNoise((x + offsetX) * freq, (z + offsetZ) * freq); 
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