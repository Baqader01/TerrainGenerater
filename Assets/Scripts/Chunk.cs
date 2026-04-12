using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Chunk : MonoBehaviour
{
    public Vector2Int chunkCoord { get; private set; }

    private MeshFilter filter;
    private MeshRenderer renderer;
    private Mesh mesh;

    private int vertexIndex;

    private readonly List<Vector3> vertices = new();
    private readonly List<Vector2> uvs = new();
    private List<int>[] submeshTris;

    private byte[,,] voxelMap;
    private World world;

    void Awake()
    {
        // Cache components once.
        filter = GetComponent<MeshFilter>();
        renderer = GetComponent<MeshRenderer>();

        mesh = new Mesh { name = "ChunkMesh" };
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.MarkDynamic();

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

        SetupMaterials();
        Regenerate();
    }

    public void Regenerate()
    {
        PopulateVoxelMap();
        BuildMesh();
    }

    private void SetupMaterials()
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

    private void PopulateVoxelMap()
    {
        for (int x = 0; x < VoxelData.ChunkWidth; x++)
        for (int z = 0; z < VoxelData.ChunkWidth; z++)
        {
            // Convert local chunk coords to world coords so terrain stays continuous.
            int worldX = x + chunkCoord.x * VoxelData.ChunkWidth;
            int worldZ = z + chunkCoord.y * VoxelData.ChunkWidth;

            float n = world.SampleHeight01(worldX, worldZ);
            int surfaceY = world.groundHeight + Mathf.FloorToInt(n * world.heightMultiplier);
            surfaceY = Mathf.Clamp(surfaceY, 0, VoxelData.ChunkHeight - 1);

            // Reset the whole column first.
            for (int y = 0; y < VoxelData.ChunkHeight; y++)
                voxelMap[x, y, z] = (byte)BlockId.Air;

            // Fill below the surface.
            for (int y = 0; y < surfaceY; y++)
                voxelMap[x, y, z] = (byte)BlockId.Dirt;

            // Top layer.
            voxelMap[x, surfaceY, z] = (byte)BlockId.Grass;
        }
    }

    private bool IsSolid(Vector3Int p)
    {
        // Above or below the world counts as air.
        if (p.y < 0 || p.y >= VoxelData.ChunkHeight)
            return false;

        // Fast path for blocks inside this chunk.
        if (p.x >= 0 && p.x < VoxelData.ChunkWidth &&
            p.z >= 0 && p.z < VoxelData.ChunkWidth)
        {
            byte id = voxelMap[p.x, p.y, p.z];
            return world.blockTypes[id].isSolid;
        }

        // If the neighbour is outside this chunk, ask the world.
        int worldX = p.x + chunkCoord.x * VoxelData.ChunkWidth;
        int worldZ = p.z + chunkCoord.y * VoxelData.ChunkWidth;

        byte neighbourId = world.GetBlockId(worldX, p.y, worldZ);
        return world.blockTypes[neighbourId].isSolid;
    }

    private void BuildMesh()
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

                    if (!IsSolid(p))
                        continue;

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

    private void AddVoxel(Vector3Int position)
    {
        byte id = voxelMap[position.x, position.y, position.z];
        var triangles = submeshTris[id];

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

            triangles.Add(vertexIndex + 0);
            triangles.Add(vertexIndex + 1);
            triangles.Add(vertexIndex + 2);

            triangles.Add(vertexIndex + 2);
            triangles.Add(vertexIndex + 1);
            triangles.Add(vertexIndex + 3);

            vertexIndex += 4;
        }
    }

    public byte GetLocalBlockId(int x, int y, int z)
    {
        if (x < 0 || x >= VoxelData.ChunkWidth ||
            y < 0 || y >= VoxelData.ChunkHeight ||
            z < 0 || z >= VoxelData.ChunkWidth)
        {
            return (byte)BlockId.Air;
        }

        return voxelMap[x, y, z];
    }
}