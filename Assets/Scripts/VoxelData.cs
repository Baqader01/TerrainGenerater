using UnityEngine;

public static class VoxelData
{
    public const int ChunkWidth  = 16;
    public const int ChunkHeight = 32;

    public static readonly Vector3[] voxelVerts =
    {
        new Vector3(0f, 0f, 0f), // 0
        new Vector3(1f, 0f, 0f), // 1
        new Vector3(1f, 1f, 0f), // 2
        new Vector3(0f, 1f, 0f), // 3
        new Vector3(0f, 0f, 1f), // 4
        new Vector3(1f, 0f, 1f), // 5
        new Vector3(1f, 1f, 1f), // 6
        new Vector3(0f, 1f, 1f)  // 7
    };

    public static readonly int[,] voxelTris =
    {
        { 0, 3, 1, 2 }, // back  (z = 0)
        { 5, 6, 4, 7 }, // front (z = 1)
        { 3, 7, 2, 6 }, // top   (y = 1)
        { 1, 5, 0, 4 }, // bottom(y = 0)
        { 4, 7, 0, 3 }, // left  (x = 0)
        { 1, 2, 5, 6 }  // right (x = 1)
    };

    public static readonly Vector2[] voxelUvs =
    {
        new Vector2(0f, 0f),
        new Vector2(0f, 1f),
        new Vector2(1f, 0f),
        new Vector2(1f, 1f)
    };

    public static readonly Vector3Int[] faceChecks =
    {
        new Vector3Int(0, 0, -1),
        new Vector3Int(0, 0,  1),
        new Vector3Int(0, 1,  0),
        new Vector3Int(0, -1, 0),
        new Vector3Int(-1, 0, 0),
        new Vector3Int(1, 0,  0)
    };
}
