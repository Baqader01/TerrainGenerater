using System;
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
            Debug.LogError("HeightmapExporter: World reference is null.");
            return;
        }

        int width = world.worldSize * VoxelData.ChunkWidth;
        int height = world.worldSize * VoxelData.ChunkWidth;

        string path;

#if UNITY_EDITOR
        path = EditorUtility.SaveFilePanel(
            "Save Heightmap (PNG)",
            Application.dataPath,
            $"heightmap_{width}x{height}.png",
            "png"
        );

        if (string.IsNullOrEmpty(path))
            return;
#else
        path = Path.Combine(
            Application.persistentDataPath,
            $"heightmap_{width}x{height}_{DateTime.Now:yyyyMMdd_HHmmss}.png"
        );
#endif

        var tex = new Texture2D(width, height, TextureFormat.RGB24, false, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point
        };

        int maxY = Mathf.Max(1, VoxelData.ChunkHeight - 1);

        for (int z = 0; z < height; z++)
        {
            for (int x = 0; x < width; x++)
            {
                // Use the same height logic as chunk generation so the export matches the terrain.
                float n = world.SampleHeight01(x, z);
                int surfaceY = world.groundHeight + Mathf.FloorToInt(n * world.heightMultiplier);
                surfaceY = Mathf.Clamp(surfaceY, 0, maxY);

                float normalisedHeight = surfaceY / (float)maxY;
                byte value = (byte)Mathf.RoundToInt(normalisedHeight * 255f);

                tex.SetPixel(x, z, new Color32(value, value, value, 255));
            }
        }

        tex.Apply(false, false);

        try
        {
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(path, png);
            Debug.Log($"Heightmap saved to: {path}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Heightmap export failed: {ex.Message}");
        }
        finally
        {
            UnityEngine.Object.Destroy(tex);
        }
    }
}