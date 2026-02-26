using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Chunk : MonoBehaviour
{
    public Vector2Int chunkCoord { get; private set; }

    MeshFilter filter;
    MeshRenderer renderer;
    Mesh mesh;

    int vertexIndex;

    readonly List<Vector3> vertices = new();
    readonly List<Vector2> uvs = new();
    List<int>[] submeshTris;

    byte[,,] voxelMap;
    World world;

    void Awake()
    {
        filter = GetComponent<MeshFilter>();
        renderer = GetComponent<MeshRenderer>();

        mesh = new Mesh { name = "ChunkMesh" };
        mesh.indexFormat = IndexFormat.UInt32;
        filter.sharedMesh = mesh;

        voxelMap = new byte[VoxelData.ChunkWidth, VoxelData.ChunkHeight, VoxelData.ChunkWidth];
    }

    public void Init(World world, Vector2Int coord)
    {
        this.world = world;
        chunkCoord = coord;

        transform.position = new Vector3(
            coord.x * VoxelData.ChunkWidth,
            0f,
            coord.y * VoxelData.ChunkWidth
        );

        Regenerate();
    }
    public void Regenerate()
    {
        SetupMaterials();
        PopulateVoxelMap();
        BuildMesh();
    }

    void SetupMaterials()
    {
        int count = world.blockTypes.Length;

        submeshTris = new List<int>[count];
        for (int i = 0; i < count; i++)
            submeshTris[i] = new List<int>();

        var mats = new Material[count];
        for (int i = 0; i < count; i++)
            mats[i] = world.blockTypes[i].material;

        renderer.sharedMaterials = mats;
    }

    void PopulateVoxelMap()
    {
        float scale = Mathf.Max(world.noiseScale, 0.0001f);

        float offsetX = world.seed * 0.001f;
        float offsetZ = world.seed * 0.002f;

        const byte GRASS = 2;
        const byte Dirt = 1;
        const byte Air = 0;

        for (int x = 0; x < VoxelData.ChunkWidth; x++)
        for (int z = 0; z < VoxelData.ChunkWidth; z++)
        {
            int worldX = x + chunkCoord.x * VoxelData.ChunkWidth;
            int worldZ = z + chunkCoord.y * VoxelData.ChunkWidth;

            float n = Mathf.PerlinNoise((worldX + offsetX) * scale, (worldZ + offsetZ) * scale);

            int surfaceY = world.groundHeight + Mathf.FloorToInt(n * world.heightMultiplier);
            surfaceY = Mathf.Clamp(surfaceY, 0, VoxelData.ChunkHeight - 1);

            for (int y = 0; y < VoxelData.ChunkHeight; y++)
            {
                //reset blocks to air
                voxelMap[x, y, z] = Air;
            }

            for (int y = 0; y < surfaceY; y++)
            {
                voxelMap[x, y, z] = Dirt; // dirt
            }

             voxelMap[x, surfaceY, z] = GRASS;
          }
    }

    bool IsSolid(Vector3Int p)
    {
        if (p.x < 0 || p.x >= VoxelData.ChunkWidth ||
            p.y < 0 || p.y >= VoxelData.ChunkHeight ||
            p.z < 0 || p.z >= VoxelData.ChunkWidth)
            return false;

        byte id = voxelMap[p.x, p.y, p.z];
        return world.blockTypes[id].isSolid;
    }

    void BuildMesh()
    {
        vertices.Clear();
        uvs.Clear();
        vertexIndex = 0;

        for (int i = 0; i < submeshTris.Length; i++)
            submeshTris[i].Clear();

        for (int y = 0; y < VoxelData.ChunkHeight; y++)
            for (int x = 0; x < VoxelData.ChunkWidth; x++)
                for (int z = 0; z < VoxelData.ChunkWidth; z++)
                {
                    var p = new Vector3Int(x, y, z);
                    if (!IsSolid(p)) continue;
                    AddVoxel(p);
                }

        mesh.Clear();
        mesh.subMeshCount = submeshTris.Length;

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);

        for (int i = 0; i < submeshTris.Length; i++)
            mesh.SetTriangles(submeshTris[i], i);

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    void AddVoxel(Vector3Int position)
    {
        byte id = voxelMap[position.x, position.y, position.z];
        var t = submeshTris[id];

        for (int face = 0; face < 6; face++)
        {
            if (IsSolid(position + VoxelData.faceChecks[face]))
                continue;

            int v0 = VoxelData.voxelTris[face, 0];
            int v1 = VoxelData.voxelTris[face, 1];
            int v2 = VoxelData.voxelTris[face, 2];
            int v3 = VoxelData.voxelTris[face, 3];

            vertices.Add(position + VoxelData.voxelVerts[v0]);
            vertices.Add(position + VoxelData.voxelVerts[v1]);
            vertices.Add(position + VoxelData.voxelVerts[v2]);
            vertices.Add(position + VoxelData.voxelVerts[v3]);

            uvs.Add(VoxelData.voxelUvs[0]);
            uvs.Add(VoxelData.voxelUvs[1]);
            uvs.Add(VoxelData.voxelUvs[2]);
            uvs.Add(VoxelData.voxelUvs[3]);

            t.Add(vertexIndex + 0);
            t.Add(vertexIndex + 1);
            t.Add(vertexIndex + 2);

            t.Add(vertexIndex + 2);
            t.Add(vertexIndex + 1);
            t.Add(vertexIndex + 3);

            vertexIndex += 4;
        }
    }
}