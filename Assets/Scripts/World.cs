using System.Collections.Generic;
using UnityEngine;

public class World : MonoBehaviour
{

    [Header("Chunk")]
    public Chunk chunkPrefab;
    public int worldSizeInChunks = 3;

    [Header("Material")]
    public Material vertexColorMaterial;

    [Header("Block Types")]
    public BlockType[] blockTypes;

    [Header("Noise Settings")]
    public int seed;
    public float noiseScale;
    public int groundHeight;
    public int heightMultiplier;


    readonly Dictionary<Vector2Int, Chunk> chunks = new();

    private void Start()
    {
        GenerateWorlds();
    }

    void GenerateWorlds()
    {
        for (int z = 0; z < worldSizeInChunks; z++)
        for (int x = 0; x < worldSizeInChunks; x++)
        {
            CreateChunk(new Vector2Int(x, z));
        }
    }

   public Chunk CreateChunk(Vector2Int coord)
    {
        if(chunks.ContainsKey(coord)) return chunks[coord];

        Chunk c = Instantiate(chunkPrefab, transform);
        c.name = $"Chunk_{coord.x}_{coord.y}";
        c.Init(this, coord);

        chunks.Add(coord, c);
        return c;
    }
}

[System.Serializable]
public class BlockType
{
    public string name;
    public bool isSolid;
    public Color32 color;
}
