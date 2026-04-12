using System;

public sealed class SimplexNoise2D
{
    // 2D simplex skew/unskew factors
    private const float F2 = 0.3660254037844386f;   // (sqrt(3) - 1) / 2
    private const float G2 = 0.21132486540518713f;  // (3 - sqrt(3)) / 6

    private readonly int[] perm = new int[512];

    // 8 gradient directions for 2D
    private static readonly int[,] Grad2 =
    {
        { 1,  1 }, { -1,  1 }, { 1, -1 }, { -1, -1 },
        { 1,  0 }, { -1,  0 }, { 0,  1 }, {  0, -1 }
    };

    public SimplexNoise2D()
    {
    }

    public SimplexNoise2D(int seed)
    {
        SetSeed(seed);
    }

    public void SetSeed(int seed)
    {
        int[] p = new int[256];
        for (int i = 0; i < 256; i++)
            p[i] = i;

        var rng = new Random(seed);

        for (int i = 255; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (p[i], p[j]) = (p[j], p[i]);
        }

        for (int i = 0; i < 512; i++)
            perm[i] = p[i & 255];
    }

    public float Evaluate(float x, float y)
    {
        float s = (x + y) * F2;
        int i = FastFloor(x + s);
        int j = FastFloor(y + s);

        float t = (i + j) * G2;
        float x0Origin = i - t;
        float y0Origin = j - t;

        float x0 = x - x0Origin;
        float y0 = y - y0Origin;

        int i1, j1;
        if (x0 > y0)
        {
            i1 = 1;
            j1 = 0;
        }
        else
        {
            i1 = 0;
            j1 = 1;
        }

        float x1 = x0 - i1 + G2;
        float y1 = y0 - j1 + G2;
        float x2 = x0 - 1f + 2f * G2;
        float y2 = y0 - 1f + 2f * G2;

        int ii = i & 255;
        int jj = j & 255;

        float n0 = Corner(ii, jj, x0, y0);
        float n1 = Corner(ii + i1, jj + j1, x1, y1);
        float n2 = Corner(ii + 1, jj + 1, x2, y2);

        return 70f * (n0 + n1 + n2);
    }

    private float Corner(int ii, int jj, float x, float y)
    {
        float t = 0.5f - x * x - y * y;
        if (t <= 0f)
            return 0f;

        int h = perm[ii + perm[jj]] & 7;
        float gx = Grad2[h, 0];
        float gy = Grad2[h, 1];

        float dot = gx * x + gy * y;
        t *= t;

        return t * t * dot;
    }

    private static int FastFloor(float value)
    {
        int i = (int)value;
        return value < i ? i - 1 : i;
    }
}