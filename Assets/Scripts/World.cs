using System;
using System.Collections.Generic;
using UnityEngine;

public enum NoiseAlgorithm { Perlin, Simplex, Value }
public enum NoiseStyle { Normal, Ridged, WorleyMask }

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

    [Header("Noise Mode")]
    public NoiseAlgorithm noiseAlgorithm = NoiseAlgorithm.Perlin;
    public bool useFBM = true;
    public NoiseStyle noiseStyle = NoiseStyle.Normal;

    [Header("fBm")]
    public int octaves = 4;
    [Range(0.1f, 0.9f)] public float persistence = 0.5f;
    public float lacunarity = 2.0f;

    [Header("Domain Warp")]
    public bool useDomainWarp = false;
    public float warpFrequency = 0.02f;
    public float warpAmplitude = 12f;

    [Header("Worley")]
    public float worleyFrequency = 0.06f;     // cells per voxel-unit
    [Range(0f, 2f)] public float worleyStrength = 1.0f; // how much mask affects height
    [Range(0f, 1f)] public float worleyJitter = 1.0f;   // 1 = random in cell, 0 = cell center\

    private readonly Dictionary<Vector2Int, Chunk> chunks = new();

    public float OffsetX { get; private set; }
    public float OffsetZ { get; private set; }

    private SimplexNoise2D simplex;

    void Start()
    {
        RecomputeNoiseState();
        GenerateWorld();
    }

    void OnValidate()
    {
        if (!Application.isPlaying)
            return;

        if (chunks == null || chunks.Count == 0)
            return;

        RegenerateWorld();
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

    // ---- Public sampler used by Chunk ----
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
                    float baseN = useFBM ? FBM01(x, z, baseFreq) : BaseNoise01Scaled((x + OffsetX) * baseFreq, (z + OffsetZ) * baseFreq);

                    float wf = Mathf.Max(worleyFrequency, 0.00001f);
                    float w = WorleyF1_01((x + OffsetX) * wf, (z + OffsetZ) * wf, seed, worleyJitter); // 0..1 (0 near feature)
                    float mask = 1f - w; // 1 near feature, 0 far

                    // Modulate height with the mask
                    float t = Mathf.Clamp01(mask * worleyStrength);
                    float outN = Mathf.Lerp(baseN * 0.6f, baseN * 1.4f, t);
                    return Mathf.Clamp01(outN);
                }

            case NoiseStyle.Normal:
            default:
                return useFBM ? FBM01(x, z, baseFreq)
                              : BaseNoise01Scaled((x + OffsetX) * baseFreq, (z + OffsetZ) * baseFreq);
        }
    }

    // ---- Core noise helpers ----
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

        // Smooth interpolation (fade)
        float u = Fade(fx);
        float v = Fade(fz);

        // Random lattice values (deterministic from seed)
        float v00 = Hash01(x0, z0, seed, 0);
        float v10 = Hash01(x1, z0, seed, 0);
        float v01 = Hash01(x0, z1, seed, 0);
        float v11 = Hash01(x1, z1, seed, 0);

        float a = Mathf.Lerp(v00, v10, u);
        float b = Mathf.Lerp(v01, v11, u);
        return Mathf.Lerp(a, b, v); // 0..1
    }

    private static float Fade(float t) => t * t * (3f - 2f * t);

    private float FBM01(float x, float z, float baseFreq)
    {
        float sum = 0f, amp = 1f, freq = baseFreq, norm = 0f;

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

        float sum = 0f, amp = 1f, freq = baseFreq, norm = 0f;

        for (int i = 0; i < o; i++)
        {
            float n01 = BaseNoise01Scaled((x + OffsetX) * freq, (z + OffsetZ) * freq);
            float v = n01 * 2f - 1f;           // [-1,1]
            float ridge = 1f - Mathf.Abs(v);   // [0,1]
            ridge *= ridge;                    // sharpen ridges

            sum += ridge * amp;
            norm += amp;

            amp *= p;
            freq *= l;
        }

        return sum / Mathf.Max(norm, 0.0001f);
    }

    // ---- Worley (F1) helper ----
    private static float WorleyF1_01(float sx, float sz, int seed, float jitter)
    {
        int ix = Mathf.FloorToInt(sx);
        int iz = Mathf.FloorToInt(sz);

        float minDistSq = float.MaxValue;

        // check neighboring cells
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int cx = ix + dx;
                int cz = iz + dz;

                float rx = Hash01(cx, cz, seed, 0);
                float rz = Hash01(cx, cz, seed, 1);

                // jitter=1 => random point in cell, jitter=0 => center
                float px = cx + Mathf.Lerp(0.5f, rx, jitter);
                float pz = cz + Mathf.Lerp(0.5f, rz, jitter);

                float dxp = sx - px;
                float dzp = sz - pz;
                float d2 = dxp * dxp + dzp * dzp;

                if (d2 < minDistSq) minDistSq = d2;
            }

        float d = Mathf.Sqrt(minDistSq);
        // normalize roughly 
        return Mathf.Clamp01(d / 1.41421356f); // /sqrt(2)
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

            // mix
            h ^= h >> 16;
            h *= 0x7feb352du;
            h ^= h >> 15;
            h *= 0x846ca68bu;
            h ^= h >> 16;

            return (h & 0x00FFFFFFu) / 16777216f; // 0..1
        }
    }

    public byte GetBlockId(int worldX, int worldY, int worldZ)
    {
        if (worldY < 0 || worldY >= VoxelData.ChunkHeight)
            return 0; // Air

        int cw = VoxelData.ChunkWidth;

        // Works for positive and negative coords
        int cx = Mathf.FloorToInt(worldX / (float)cw);
        int cz = Mathf.FloorToInt(worldZ / (float)cw);

        var cCoord = new Vector2Int(cx, cz);

        if (!chunks.TryGetValue(cCoord, out var chunk) || chunk == null)
            return 0; // Air if chunk not found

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