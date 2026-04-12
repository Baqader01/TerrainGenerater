using System;
using System.Collections.Generic;
using UnityEngine;

public enum NoiseAlgorithm { Perlin, Simplex, Value }
public enum NoiseStyle { Normal, Ridged, WorleyMask }

public enum BlockId : byte
{
    Air = 0,
    Dirt = 1,
    Grass = 2
}

public class World : MonoBehaviour
{
    [Header("Chunk")]
    public Chunk chunkPrefab;
    public int worldSize = 3;

    [Header("Block Types")]
    public BlockType[] blockTypes;

    [Header("Noise Settings")]
    public NoiseAlgorithm noiseAlgorithm = NoiseAlgorithm.Perlin;
    public int seed = 12345;
    public float noiseScale = 0.01f;
    public int groundHeight = 10;
    public int heightMultiplier = 10;
    public NoiseStyle noiseStyle = NoiseStyle.Normal;

    [Header("fBm")]
    public bool useFBM = false;
    public int octaves = 4;
    [Range(0.1f, 0.9f)] public float persistence = 0.5f;
    public float lacunarity = 2.0f;

    [Header("Domain Warp")]
    public bool useDomainWarp = false;
    public float warpFrequency = 0.02f;
    public float warpAmplitude = 12f;

    [Header("Worley")]
    public float worleyFrequency = 0.06f;
    [Range(0f, 2f)] public float worleyStrength = 1.0f;
    [Range(0f, 1f)] public float worleyJitter = 1.0f;

    private readonly Dictionary<Vector2Int, Chunk> chunks = new();

    public float OffsetX { get; private set; }
    public float OffsetZ { get; private set; }

    private SimplexNoise2D simplex;

    void Start()
    {
        GenerateWorld();
    }

    void OnValidate()
    {
        ValidateSettings();

        if (!Application.isPlaying)
            return;

        if (chunks.Count == 0)
            return;

        int expectedChunkCount = worldSize * worldSize;

        // If the world size changed, rebuild the chunk grid.
        if (chunks.Count != expectedChunkCount)
            GenerateWorld();
        else
            RegenerateWorld();
    }

    private void ValidateSettings()
    {
        worldSize = Mathf.Max(1, worldSize);
        noiseScale = Mathf.Max(0.0001f, noiseScale);
        groundHeight = Mathf.Clamp(groundHeight, 0, VoxelData.ChunkHeight - 1);
        heightMultiplier = Mathf.Max(0, heightMultiplier);

        octaves = Mathf.Clamp(octaves, 1, 12);
        persistence = Mathf.Clamp(persistence, 0.05f, 0.95f);
        lacunarity = Mathf.Max(1.01f, lacunarity);

        warpFrequency = Mathf.Max(0.00001f, warpFrequency);
        warpAmplitude = Mathf.Max(0f, warpAmplitude);

        worleyFrequency = Mathf.Max(0.00001f, worleyFrequency);
        worleyStrength = Mathf.Clamp(worleyStrength, 0f, 2f);
        worleyJitter = Mathf.Clamp01(worleyJitter);

        if (blockTypes == null || blockTypes.Length <= (int)BlockId.Grass)
        {
            Debug.LogWarning("blockTypes should contain at least Air, Dirt, and Grass in that order.");
        }
    }

    public void RecomputeNoiseState()
    {
        var prng = new System.Random(seed);
        OffsetX = prng.Next(-100000, 100000);
        OffsetZ = prng.Next(-100000, 100000);

        if (simplex == null)
            simplex = new SimplexNoise2D();

        simplex.SetSeed(seed);
    }

    public void GenerateWorld()
    {
        ValidateSettings();
        RecomputeNoiseState();

        foreach (var kvp in chunks)
        {
            if (kvp.Value != null)
                Destroy(kvp.Value.gameObject);
        }

        chunks.Clear();

        for (int z = 0; z < worldSize; z++)
        {
            for (int x = 0; x < worldSize; x++)
            {
                CreateChunk(new Vector2Int(x, z));
            }
        }
    }

    public Chunk CreateChunk(Vector2Int coord)
    {
        var chunk = Instantiate(chunkPrefab, transform);
        chunk.name = $"Chunk_{coord.x}_{coord.y}";
        chunk.Init(this, coord);
        chunks.Add(coord, chunk);
        return chunk;
    }

    public void RegenerateWorld()
    {
        ValidateSettings();
        RecomputeNoiseState();

        foreach (var chunk in chunks.Values)
            chunk.Regenerate();
    }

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

        switch (noiseStyle)
        {
            case NoiseStyle.Ridged:
                return Ridged01(x, z, baseFreq);

            case NoiseStyle.WorleyMask:
                {
                    float baseN = useFBM
                        ? FBM01(x, z, baseFreq)
                        : BaseNoise01Scaled((x + OffsetX) * baseFreq, (z + OffsetZ) * baseFreq);

                    float wf = Mathf.Max(worleyFrequency, 0.00001f);
                    float w = WorleyF1_01((x + OffsetX) * wf, (z + OffsetZ) * wf, seed, worleyJitter);
                    float mask = 1f - w;

                    float t = Mathf.Clamp01(mask * worleyStrength);
                    float output = Mathf.Lerp(baseN * 0.6f, baseN * 1.4f, t);
                    return Mathf.Clamp01(output);
                }

            case NoiseStyle.Normal:
            default:
                return useFBM
                    ? FBM01(x, z, baseFreq)
                    : BaseNoise01Scaled((x + OffsetX) * baseFreq, (z + OffsetZ) * baseFreq);
        }
    }

    private float BaseNoise01Scaled(float sx, float sz)
    {
        switch (noiseAlgorithm)
        {
            case NoiseAlgorithm.Simplex:
                return simplex.Evaluate(sx, sz) * 0.5f + 0.5f;

            case NoiseAlgorithm.Value:
                return ValueNoise01Scaled(sx, sz);

            case NoiseAlgorithm.Perlin:
            default:
                return Mathf.PerlinNoise(sx, sz);
        }
    }

    private float ValueNoise01Scaled(float sx, float sz)
    {
        int x0 = Mathf.FloorToInt(sx);
        int z0 = Mathf.FloorToInt(sz);
        int x1 = x0 + 1;
        int z1 = z0 + 1;

        float fx = sx - x0;
        float fz = sz - z0;

        float u = Fade(fx);
        float v = Fade(fz);

        float v00 = Hash01(x0, z0, seed, 0);
        float v10 = Hash01(x1, z0, seed, 0);
        float v01 = Hash01(x0, z1, seed, 0);
        float v11 = Hash01(x1, z1, seed, 0);

        float a = Mathf.Lerp(v00, v10, u);
        float b = Mathf.Lerp(v01, v11, u);

        return Mathf.Lerp(a, b, v);
    }

    private static float Fade(float t)
    {
        return t * t * (3f - 2f * t);
    }

    private float FBM01(float x, float z, float baseFreq)
    {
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

    private float Ridged01(float x, float z, float baseFreq)
    {
        int o = useFBM ? Mathf.Clamp(octaves, 1, 12) : 1;
        float p = Mathf.Clamp(persistence, 0.05f, 0.95f);
        float l = Mathf.Max(1.01f, lacunarity);

        float sum = 0f;
        float amp = 1f;
        float freq = baseFreq;
        float norm = 0f;

        for (int i = 0; i < o; i++)
        {
            float n01 = BaseNoise01Scaled((x + OffsetX) * freq, (z + OffsetZ) * freq);
            float v = n01 * 2f - 1f;
            float ridge = 1f - Mathf.Abs(v);
            ridge *= ridge;

            sum += ridge * amp;
            norm += amp;

            amp *= p;
            freq *= l;
        }

        return sum / Mathf.Max(norm, 0.0001f);
    }

    private static float WorleyF1_01(float sx, float sz, int seed, float jitter)
    {
        int ix = Mathf.FloorToInt(sx);
        int iz = Mathf.FloorToInt(sz);

        float minDistSq = float.MaxValue;

        for (int dz = -1; dz <= 1; dz++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                int cx = ix + dx;
                int cz = iz + dz;

                float rx = Hash01(cx, cz, seed, 0);
                float rz = Hash01(cx, cz, seed, 1);

                float px = cx + Mathf.Lerp(0.5f, rx, jitter);
                float pz = cz + Mathf.Lerp(0.5f, rz, jitter);

                float dxp = sx - px;
                float dzp = sz - pz;
                float d2 = dxp * dxp + dzp * dzp;

                if (d2 < minDistSq)
                    minDistSq = d2;
            }
        }

        float d = Mathf.Sqrt(minDistSq);
        return Mathf.Clamp01(d / 1.41421356f);
    }

    private static float Hash01(int x, int z, int seed, int salt)
    {
        unchecked
        {
            uint h = 2166136261u;
            h = (h ^ (uint)x) * 16777619u;
            h = (h ^ (uint)z) * 16777619u;
            h = (h ^ (uint)seed) * 16777619u;
            h = (h ^ (uint)salt) * 16777619u;

            h ^= h >> 16;
            h *= 0x7feb352du;
            h ^= h >> 15;
            h *= 0x846ca68bu;
            h ^= h >> 16;

            return (h & 0x00FFFFFFu) / 16777216f;
        }
    }

    public byte GetBlockId(int worldX, int worldY, int worldZ)
    {
        if (worldY < 0 || worldY >= VoxelData.ChunkHeight)
            return (byte)BlockId.Air;

        int cw = VoxelData.ChunkWidth;

        int cx = Mathf.FloorToInt(worldX / (float)cw);
        int cz = Mathf.FloorToInt(worldZ / (float)cw);

        var chunkCoord = new Vector2Int(cx, cz);

        if (!chunks.TryGetValue(chunkCoord, out var chunk) || chunk == null)
            return (byte)BlockId.Air;

        int lx = worldX - cx * cw;
        int lz = worldZ - cz * cw;

        return chunk.GetLocalBlockId(lx, worldY, lz);
    }
}

[System.Serializable]
public class BlockType
{
    public string name;
    public bool isSolid = true;
    public Material material;
}