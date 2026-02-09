using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Chunk : MonoBehaviour
{
    public Vector2Int chunkCoord { get; private set; }

    MeshFilter meshFilter;
    MeshRenderer meshRenderer;
    Mesh mesh;

    int vertexIndex;

    readonly List<Vector3> vertices = new();
    readonly List<int> triangles = new();
    readonly List<Vector2> uvs = new();
    readonly List<Color32> colors = new();

    byte[,,] voxelMap = new byte[VoxelData.ChunkWidth, VoxelData.ChunkHeight, VoxelData.ChunkWidth];
    World world;

    public void Init(World world, Vector2Int coord)
    {
        this.world = world;
        this.chunkCoord = coord;

        // Place this chunk in world space
        transform.position = new Vector3(
            coord.x * VoxelData.ChunkWidth,
            0f,
            coord.y * VoxelData.ChunkWidth
        );

        // Build test terrain (uses WORLD coords to prove continuity across chunks)
        PopulateVoxelMap();
        BuildMesh();
    }

    void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        world = FindFirstObjectByType<World>();

        mesh = new Mesh { name = "ChunkMesh" };
        mesh.indexFormat = IndexFormat.UInt32; 
        meshFilter.sharedMesh = mesh;

        // Assign the vertex-colour material
        if (world != null && world.vertexColorMaterial != null)
            meshRenderer.sharedMaterial = world.vertexColorMaterial;
    }
    void PopulateVoxelMap()
    {
        float offsetX = world.seed * 0.001f;
        float offsetZ = world.seed * 0.002f;

        for (int x = 0; x < VoxelData.ChunkWidth; x++)
        for (int z = 0; z < VoxelData.ChunkWidth; z++)
        {
            int worldX = x + chunkCoord.x * VoxelData.ChunkWidth;
            int worldZ = z + chunkCoord.y * VoxelData.ChunkWidth;

            float n = Mathf.PerlinNoise(
                (worldX + offsetX) * world.noiseScale,
                (worldZ + offsetZ) * world.noiseScale);

            int surfaceY = world.groundHeight + Mathf.FloorToInt(n * world.heightMultiplier);

                for (int y = 0; y < VoxelData.ChunkHeight; y++)
            {
                if (y > surfaceY) voxelMap[x, y, z] = 2;           // air
                else if (y == surfaceY) voxelMap[x, y, z] = 0;     // grass
                else voxelMap[x, y, z] = 1;                        // dirt
            }
        }
    }

    bool IsSolid(Vector3Int p)
    {
        if (p.x < 0 || p.x >= VoxelData.ChunkWidth ||
            p.y < 0 || p.y >= VoxelData.ChunkHeight ||
            p.z < 0 || p.z >= VoxelData.ChunkWidth)
            return false;

        return world.blockTypes[voxelMap[p.x, p.y, p.z]].isSolid;
    }

    void BuildMesh()
    {
        vertices.Clear();
        triangles.Clear();
        uvs.Clear();
        colors.Clear();
        vertexIndex = 0;

        for (int y = 0; y < VoxelData.ChunkHeight; y++)
        for (int x = 0; x < VoxelData.ChunkWidth; x++)
        for (int z = 0; z < VoxelData.ChunkWidth; z++)
        {
            var p = new Vector3Int(x, y, z);
            if (!IsSolid(p)) continue;      // air produces nothing
            AddVoxel(p);
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(colors);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    void AddVoxel(Vector3Int position)
    {
        byte id = voxelMap[position.x, position.y, position.z];
        Color32 c = world.blockTypes[id].color;

        for (int face = 0; face < 6; face++)
        {
            // neighbour solid? skip face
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

            // 4 vertex colours per quad
            colors.Add(c); colors.Add(c); colors.Add(c); colors.Add(c);

            // triangulation that matches the voxelTris ordering above
            triangles.Add(vertexIndex + 0);
            triangles.Add(vertexIndex + 1);
            triangles.Add(vertexIndex + 2);
            triangles.Add(vertexIndex + 2);
            triangles.Add(vertexIndex + 1);
            triangles.Add(vertexIndex + 3);

            vertexIndex += 4;
        }
    }
}
