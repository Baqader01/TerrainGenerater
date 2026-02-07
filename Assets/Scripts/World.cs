using UnityEngine;

public class World : MonoBehaviour
{
    public Material vertexColorMaterial;
    public BlockType[] blockTypes;

    void Awake()
    {
        if (blockTypes == null || blockTypes.Length < 3)
        {
            if (blockTypes == null || blockTypes.Length == 0)
                Debug.LogError("World.blockTypes is empty. Set it in the Inspector.");
        }
    }
}

[System.Serializable]
public class BlockType
{
    public string name;
    public bool isSolid;
    public Color32 color;

    public BlockType(string name, bool isSolid, Color32 color)
    {
        this.name = name;
        this.isSolid = isSolid;
        this.color = color;
    }
}
