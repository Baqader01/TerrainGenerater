using System;
using UnityEngine;

[Serializable]
public class TerrainSettingsData
{
    public int version = 1;

    public int worldSize;

    public int seed;
    public float noiseScale;
    public int groundHeight;
    public int heightMultiplier;

    public string noiseAlgorithm;
    public string noiseStyle;

    public bool useFBM;
    public int octaves;
    public float persistence;
    public float lacunarity;

    public bool useDomainWarp;
    public float warpFrequency;
    public float warpAmplitude;

    public float worleyFrequency;
    public float worleyStrength;
    public float worleyJitter;
}