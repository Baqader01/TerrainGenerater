using UnityEngine;

public class World : MonoBehaviour
{
    [Header("Material")]
    public Material vertexColorMaterial;

    [Header("Block Types")]
    public BlockType[] blockTypes;
}

[System.Serializable]
public class BlockType
{
    public string name;
    public bool isSolid;
    public Color32 color;
}
