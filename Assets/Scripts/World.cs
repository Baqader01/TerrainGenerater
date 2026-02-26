// World.cs
using System.Collections.Generic;
using UnityEngine;

public class World : MonoBehaviour
{
    [Header("Chunk")]
    public Chunk chunkPrefab;
    public int worldSizeInChunks = 3;

    [Header("Block Types")]
    public BlockType[] blockTypes; // 0 grass, 1 dirt, 2 air

    [Header("Noise Settings")]
    public int seed;
    public float noiseScale;
    public int groundHeight;
    public int heightMultiplier;

    readonly Dictionary<Vector2Int, Chunk> chunks = new();

    void Start()
    {
        GenerateWorld();
    }

    public void GenerateWorld()
    {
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
        foreach(var c in chunks)
        {
            c.Value.Regenerate();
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