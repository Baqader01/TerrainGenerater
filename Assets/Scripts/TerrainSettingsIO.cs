using System.IO;
using UnityEngine;

public static class TerrainSettingsIO
{
    private const string FileName = "terrain_settings.json";

    public static string GetPath() =>
        Path.Combine(Application.persistentDataPath, FileName);

    public static void Save(World world)
    {
        var data = new TerrainSettingsData
        {
            seed = world.seed,
            noiseScale = world.noiseScale,
            groundHeight = world.groundHeight,
            heightMultiplier = world.heightMultiplier,
            noiseAlgorithm = world.noiseAlgorithm.ToString(),

            // Optional (only if your World has these fields)
            useFBM = world.useFBM,
            octaves = world.octaves,
            persistence = world.persistence,
            lacunarity = world.lacunarity,

            useDomainWarp = world.useDomainWarp,
            warpFrequency = world.warpFrequency,
            warpAmplitude = world.warpAmplitude
        };

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(GetPath(), json);
        Debug.Log($"Saved settings: {GetPath()}");
    }

    public static bool Load(World world)
    {
        string path = GetPath();
        if (!File.Exists(path))
        {
            Debug.LogWarning($"No settings file found at: {path}");
            return false;
        }

        string json = File.ReadAllText(path);
        var data = JsonUtility.FromJson<TerrainSettingsData>(json);

        if (data == null)
        {
            Debug.LogError("SFailed to parse settings JSON.");
            return false;
        }

        // Apply
        world.seed = data.seed;
        world.noiseScale = data.noiseScale;
        world.groundHeight = data.groundHeight;
        world.heightMultiplier = data.heightMultiplier;

        if (!string.IsNullOrEmpty(data.noiseAlgorithm) &&
            System.Enum.TryParse(data.noiseAlgorithm, true, out NoiseAlgorithm algo))
        {
            world.noiseAlgorithm = algo;
        }

        // Optional
        world.useFBM= data.useFBM;
        world.octaves = data.octaves;
        world.persistence = data.persistence;
        world.lacunarity = data.lacunarity;

        world.useDomainWarp = data.useDomainWarp;
        world.warpFrequency = data.warpFrequency;
        world.warpAmplitude = data.warpAmplitude;

        Debug.Log($"Loaded settings: {path}");
        return true;
    }
}