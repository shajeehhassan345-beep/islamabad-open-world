using UnityEngine;

namespace IslamabadOpenWorld.World
{
    public static class ProceduralTextureFactory
    {
        public static Texture2D CreateAsphaltTexture(bool withLaneMarkings = true)
        {
            int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
                    float n2 = Mathf.PerlinNoise(x * 0.35f, y * 0.35f);
                    float baseV = 0.14f + n1 * 0.05f + n2 * 0.04f;

                    // Subtle road cracks
                    float crack = Mathf.PerlinNoise(x * 0.03f + 12f, y * 0.18f);
                    if (crack > 0.78f && crack < 0.80f) baseV *= 0.62f;

                    Color c = new Color(baseV, baseV, baseV + 0.01f, 1f);

                    if (withLaneMarkings)
                    {
                        float u = x / (float)size;
                        float v = y / (float)size;

                        // Yellow edge lines
                        if (u < 0.03f || u > 0.97f)
                        {
                            c = new Color(0.88f, 0.70f, 0.14f, 1f);
                        }
                        // Dashed white center divider
                        else if (Mathf.Abs(u - 0.5f) < 0.014f && (v % 0.25f) < 0.14f)
                        {
                            c = new Color(0.92f, 0.92f, 0.90f, 1f);
                        }
                    }

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 8;
            return tex;
        }

        public static Texture2D CreateSidewalkTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.15f, y * 0.15f);
                    float v = 0.58f + n * 0.10f;
                    bool seam = (x % 64 < 3) || (y % 64 < 3);
                    if (seam) v *= 0.72f;
                    pixels[y * size + x] = new Color(v, v * 0.98f, v * 0.94f, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            return tex;
        }

        public static Texture2D CreateGrassTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.06f, y * 0.06f);
                    float n2 = Mathf.PerlinNoise(x * 0.25f, y * 0.25f);
                    Color dry = new Color(0.24f, 0.36f, 0.14f, 1f);
                    Color lush = new Color(0.16f, 0.44f, 0.18f, 1f);
                    Color c = Color.Lerp(dry, lush, n1 * 0.7f + n2 * 0.3f);
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            return tex;
        }

        public static Texture2D CreateBuildingFacadeTexture(Color wallTint, out Texture2D emissionMap)
        {
            int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            emissionMap = new Texture2D(size, size, TextureFormat.RGBA32, true);

            Color[] pixels = new Color[size * size];
            Color[] emPixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float noise = Mathf.PerlinNoise(x * 0.12f, y * 0.12f) * 0.08f;

                    // Ground-level dirt/grime gradient
                    float grime = v < 0.16f ? Mathf.Lerp(0.62f, 1f, v / 0.16f) : 1f;

                    // Window grid (8x8)
                    float cellX = (u * 8f) % 1f;
                    float cellY = (v * 8f) % 1f;
                    bool isWindow = cellX > 0.20f && cellX < 0.80f && cellY > 0.24f && cellY < 0.78f && v > 0.10f;

                    if (isWindow)
                    {
                        int wx = Mathf.FloorToInt(u * 8f);
                        int wy = Mathf.FloorToInt(v * 8f);
                        bool lit = ((wx * 13 + wy * 7) % 3) != 0;
                        pixels[y * size + x] = new Color(0.16f, 0.24f, 0.32f, 1f);
                        emPixels[y * size + x] = lit ? new Color(1.0f, 0.84f, 0.52f, 1f) : Color.black;
                    }
                    else
                    {
                        Color wall = wallTint * (0.94f + noise) * grime;
                        wall.a = 1f;
                        pixels[y * size + x] = wall;
                        emPixels[y * size + x] = Color.black;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;

            emissionMap.SetPixels(emPixels);
            emissionMap.Apply(true);
            emissionMap.wrapMode = TextureWrapMode.Repeat;
            emissionMap.filterMode = FilterMode.Trilinear;
            return tex;
        }
    }
}
