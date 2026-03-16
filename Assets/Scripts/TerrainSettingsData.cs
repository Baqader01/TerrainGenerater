using System;
using UnityEngine;

[Serializable]
public class TerrainSettingsData
{
    public int version = 1;

    public int seed;
    public float noiseScale;
    public int groundHeight;
    public int heightMultiplier;

    // store as string so enum order changes don’t break old saves
    public string noiseAlgorithm;

    public bool useFBM;
    public int octaves;
    public float persistence;
    public float lacunarity;

    public bool useDomainWarp;
    public float warpFrequency;
    public float warpAmplitude;
}