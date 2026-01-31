using UnityEngine;

public class PerlinNoise : MonoBehaviour
{
    public int width = 1000;
    public int height = 1000;

    void Start()
    {
       Renderer renderer = GetComponent<Renderer>();
        renderer.material.mainTexture = GenerateTexture();

    }

    Texture2D GenerateTexture()
    {
        Texture2D texture = new Texture2D(width, height);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Color color = CalculateColour(x, y);
                texture.SetPixel(x, y, color);

            }

        }
        texture.Apply();
        return texture;
    }

    Color CalculateColour(int x, int y)
    {
        float xCoord = (float)x / width; 
        float yCoord = (float)y / height;

        float sample = Mathf.PerlinNoise(x, y);
        return new Color(sample, sample, sample);
    }
}
