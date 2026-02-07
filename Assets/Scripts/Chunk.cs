using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using static UnityEditor.Searcher.SearcherWindow.Alignment;

public class Chunk : MonoBehaviour
{
    public MeshRenderer meshRenderer;
    public MeshFilter meshFilter;

    int vertexIndex = 0;
    List<Vector3> vertices = new List<Vector3>();
    List<int> triangles = new List<int>();
    List<Vector2> uvs = new List<Vector2>();
    List<Color> colors = new();


    byte[,,] voxelMap = new byte[VoxelData.ChunkWidth, VoxelData.ChunkHeight, VoxelData.ChunkWidth];
    World world;

    void Start()
    {
        world = FindFirstObjectByType<World>();

        PopulateVoxelMap();
        CreateCubes();
        CreateMesh();
    }

    void PopulateVoxelMap()
    {
        for (int y = 0; y < VoxelData.ChunkHeight; y++)
        for (int x = 0; x < VoxelData.ChunkWidth; x++)
        for (int z = 0; z < VoxelData.ChunkWidth; z++)
        { 
            voxelMap[x, y, z] = 0;
        }
    }
    void CreateCubes()
    {
        for (int y = 0; y < VoxelData.ChunkHeight; y++)
        for (int x = 0; x < VoxelData.ChunkWidth; x++)
        for (int z = 0; z < VoxelData.ChunkWidth; z++)
        {
            var p = new Vector3Int(x, y, z);
            if (!IsSolid(p)) continue; 
            AddVoxelData(p);
        } 
    }

    bool IsSolid (Vector3 pos)
    {
        int x = Mathf.FloorToInt(pos.x);
        int y = Mathf.FloorToInt(pos.y);
        int z = Mathf.FloorToInt(pos.z);

        if (x < 0 || x > VoxelData.ChunkWidth  - 1 ||
            y < 0 || y > VoxelData.ChunkHeight - 1 || 
            z < 0 || z > VoxelData.ChunkWidth  - 1)
            return false;

        return world.blockTypes[voxelMap[x, y, z]].isSolid;
    }

    void AddVoxelData(Vector3Int position)
    {
        for (int p = 0; p < 6; p++)
        {
            if (IsSolid(position + VoxelData.faceChunks[p]))
                continue;

            vertices.Add(position + VoxelData.voxelVerts[VoxelData.voxelTris[p, 0]]);
            vertices.Add(position + VoxelData.voxelVerts[VoxelData.voxelTris[p, 1]]);
            vertices.Add(position + VoxelData.voxelVerts[VoxelData.voxelTris[p, 2]]);
            vertices.Add(position + VoxelData.voxelVerts[VoxelData.voxelTris[p, 3]]);

            uvs.Add(VoxelData.voxelUvs[0]);
            uvs.Add(VoxelData.voxelUvs[1]);
            uvs.Add(VoxelData.voxelUvs[2]);
            uvs.Add(VoxelData.voxelUvs[3]);

            triangles.Add(vertexIndex);
            triangles.Add(vertexIndex + 1);
            triangles.Add(vertexIndex + 2);
            triangles.Add(vertexIndex + 2);
            triangles.Add(vertexIndex + 1);
            triangles.Add(vertexIndex + 3);
            vertexIndex += 4;
        }
    }

    void CreateMesh()
    {
        Mesh mesh = new Mesh();
        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.uv = uvs.ToArray();

        mesh.RecalculateBounds();
        mesh.RecalculateNormals();

        meshFilter.mesh = mesh;
    }
}
