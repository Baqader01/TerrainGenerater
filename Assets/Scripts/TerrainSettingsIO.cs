using System;
using System.IO;
using UnityEngine;

public static class TerrainSettingsIO
{
    private const string FileName = "terrain_settings.json";

    public static string GetPath()
    {
        return Path.Combine(Application.persistentDataPath, FileName);
    }

    public static void Save(World world)
    {
        if (world == null)
        {
            Debug.LogError("TerrainSettingsIO: World reference is null.");
            return;
        }

        var data = new TerrainSettingsData
        {
            worldSize = world.worldSize,

            seed = world.seed,
            noiseScale = world.noiseScale,
            groundHeight = world.groundHeight,
            heightMultiplier = world.heightMultiplier,

            noiseAlgorithm = world.noiseAlgorithm.ToString(),
            noiseStyle = world.noiseStyle.ToString(),

            useFBM = world.useFBM,
            octaves = world.octaves,
            persistence = world.persistence,
            lacunarity = world.lacunarity,

            useDomainWarp = world.useDomainWarp,
            warpFrequency = world.warpFrequency,
            warpAmplitude = world.warpAmplitude,

            worleyFrequency = world.worleyFrequency,
            worleyStrength = world.worleyStrength,
            worleyJitter = world.worleyJitter
        };

        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(GetPath(), json);
            Debug.Log($"Saved terrain settings to: {GetPath()}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to save terrain settings: {ex.Message}");
        }
    }

    public static bool Load(World world)
    {
        if (world == null)
        {
            Debug.LogError("TerrainSettingsIO: World reference is null.");
            return false;
        }

        string path = GetPath();

        if (!File.Exists(path))
        {
            Debug.LogWarning($"No settings file found at: {path}");
            return false;
        }

        try
        {
            string json = File.ReadAllText(path);
            var data = JsonUtility.FromJson<TerrainSettingsData>(json);

            if (data == null)
            {
                Debug.LogError("Failed to parse terrain settings JSON.");
                return false;
            }

            world.worldSize = Mathf.Max(1, data.worldSize);

            world.seed = data.seed;
            world.noiseScale = data.noiseScale;
            world.groundHeight = data.groundHeight;
            world.heightMultiplier = data.heightMultiplier;

            if (!string.IsNullOrEmpty(data.noiseAlgorithm) &&
                Enum.TryParse(data.noiseAlgorithm, true, out NoiseAlgorithm algorithm))
            {
                world.noiseAlgorithm = algorithm;
            }

            if (!string.IsNullOrEmpty(data.noiseStyle) &&
                Enum.TryParse(data.noiseStyle, true, out NoiseStyle style))
            {
                world.noiseStyle = style;
            }

            world.useFBM = data.useFBM;
            world.octaves = data.octaves;
            world.persistence = data.persistence;
            world.lacunarity = data.lacunarity;

            world.useDomainWarp = data.useDomainWarp;
            world.warpFrequency = data.warpFrequency;
            world.warpAmplitude = data.warpAmplitude;

            world.worleyFrequency = data.worleyFrequency;
            world.worleyStrength = data.worleyStrength;
            world.worleyJitter = data.worleyJitter;

            Debug.Log($"Loaded terrain settings from: {path}");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to load terrain settings: {ex.Message}");
            return false;
        }
    }
}