using UnityEngine;

public static class VoxelData
{
    public const int ChunkWidth = 16;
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
        { 0, 3, 1, 2 }, // Back
        { 5, 6, 4, 7 }, // Front
        { 3, 7, 2, 6 }, // Top
        { 1, 5, 0, 4 }, // Bottom
        { 4, 7, 0, 3 }, // Left
        { 1, 2, 5, 6 }  // Right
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
        new Vector3Int(0, 0, -1), // Back
        new Vector3Int(0, 0,  1), // Front
        new Vector3Int(0, 1,  0), // Top
        new Vector3Int(0, -1, 0), // Bottom
        new Vector3Int(-1, 0, 0), // Left
        new Vector3Int(1, 0,  0)  // Right
    };
}