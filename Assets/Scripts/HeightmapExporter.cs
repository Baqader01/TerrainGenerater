using System.IO;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public static class HeightmapExporter
{
    public static void ExportPng(World world)
    {
        if (world == null)
        {
            Debug.LogError("HeightmapExporterPNG: world is null.");
            return;
        }

        int width = world.worldSizeInChunks * VoxelData.ChunkWidth;  // X
        int height = world.worldSizeInChunks * VoxelData.ChunkWidth;  // Z

        string path;
#if UNITY_EDITOR
        path = EditorUtility.SaveFilePanel(
            "Save Heightmap (PNG)",
            Application.dataPath,
            $"heightmap_{width}x{height}.png",
            "png"
        );
        if (string.IsNullOrEmpty(path)) return;
#else
        path = Path.Combine(Application.persistentDataPath,
            $"heightmap_{width}x{height}_{System.DateTime.Now:yyyyMMdd_HHmmss}.png");
#endif

        var tex = new Texture2D(width, height, TextureFormat.RGB24, false, true);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Point;

        int maxY = Mathf.Max(1, VoxelData.ChunkHeight - 1);

        // Fill pixels
        for (int z = 0; z < height; z++)
        {
            for (int x = 0; x < width; x++)
            {
                // Use the SAME sampler your chunks use
                float n = world.SampleHeight01(x, z); // or SampleNoise01(x,z)

                int surfaceY = world.groundHeight + Mathf.FloorToInt(n * world.heightMultiplier);
                surfaceY = Mathf.Clamp(surfaceY, 0, maxY);

                float norm = surfaceY / (float)maxY;  // 0..1
                byte v = (byte)Mathf.RoundToInt(norm * 255f);

                tex.SetPixel(x, z, new Color32(v, v, v, 255));
            }
        }

        tex.Apply(false, false);
        byte[] png = tex.EncodeToPNG();
        Object.Destroy(tex);

        File.WriteAllBytes(path, png);
        Debug.Log($"PNG heightmap saved: {path}");
    }
}