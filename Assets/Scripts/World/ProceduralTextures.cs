using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Runtime-generated surfaces for the terrain and blockout buildings. The old 16x16
    /// terrain noise read as flat white from the air; these carry enough detail to hold up
    /// at 1080p without shipping imported texture files.
    /// </summary>
    public static class ProceduralTextures
    {
        /// <summary>Tileable grass/ground albedo: layered noise, dirt patches, blade-scale grain.</summary>
        public static Texture2D Grass(int size = 512)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "TerrainGrass",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
            };

            Color baseGrass = new Color(0.255f, 0.365f, 0.165f);
            Color dryGrass = new Color(0.435f, 0.475f, 0.235f);
            Color dirt = new Color(0.385f, 0.310f, 0.200f);
            Color darkMoss = new Color(0.125f, 0.205f, 0.090f);

            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    // Tileable noise via frequency that wraps across the seam.
                    float n1 = TileNoise(u, v, 4, 0.37f);
                    float n2 = TileNoise(u, v, 11, 1.73f);
                    float n3 = TileNoise(u, v, 31, 3.11f);
                    float n4 = TileNoise(u, v, 67, 5.53f);

                    float patch = Mathf.Clamp01(n1 * 0.55f + n2 * 0.30f + n3 * 0.15f);
                    Color c = Color.Lerp(baseGrass, dryGrass, patch);
                    if (n4 > 0.58f) c = Color.Lerp(c, dirt, Mathf.Clamp01((n4 - 0.58f) * 2.2f));
                    if (n3 > 0.66f) c = Color.Lerp(c, darkMoss, Mathf.Clamp01((n3 - 0.66f) * 1.8f));
                    // fine blade grain
                    float grain = 0.82f + 0.36f * n4;
                    c.r *= grain; c.g *= grain; c.b *= grain;
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }

        /// <summary>Tileable concrete panel albedo for the blockout buildings.</summary>
        public static Texture2D Concrete(int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "BuildingConcrete",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
            };

            Color light = new Color(0.560f, 0.545f, 0.510f);
            Color mid = new Color(0.470f, 0.455f, 0.425f);
            Color dark = new Color(0.360f, 0.350f, 0.330f);
            Color stain = new Color(0.310f, 0.290f, 0.250f);

            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float n1 = TileNoise(u, v, 3, 0.11f);
                    float n2 = TileNoise(u, v, 13, 2.31f);
                    float n3 = TileNoise(u, v, 47, 4.77f);

                    Color c = Color.Lerp(mid, light, Mathf.Clamp01(n1 * 0.6f + n2 * 0.4f));
                    if (n2 > 0.68f) c = Color.Lerp(c, dark, (n2 - 0.68f) * 1.6f);
                    if (n3 > 0.80f) c = Color.Lerp(c, stain, (n3 - 0.80f) * 1.4f);

                    // Panel seams: every quarter tile a fine darker groove.
                    float gx = Mathf.Min(Frac(u * 4f), 1f - Frac(u * 4f));
                    float gy = Mathf.Min(Frac(v * 4f), 1f - Frac(v * 4f));
                    float seam = Mathf.Min(gx, gy);
                    if (seam < 0.012f) c = Color.Lerp(c, dark * 0.82f, 1f - seam / 0.012f);

                    float grain = 0.93f + 0.14f * n3;
                    c.r *= grain; c.g *= grain; c.b *= grain;
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }

        private static float TileNoise(float u, float v, int freq, float seed)
        {
            // Blend four samples offset by the tile so the surface wraps without a seam.
            float a = Mathf.PerlinNoise(u * freq + seed, v * freq + seed);
            float b = Mathf.PerlinNoise((u - 1f) * freq + seed, v * freq + seed);
            float c = Mathf.PerlinNoise(u * freq + seed, (v - 1f) * freq + seed);
            float d = Mathf.PerlinNoise((u - 1f) * freq + seed, (v - 1f) * freq + seed);
            float lx = u, ly = v;
            float top = Mathf.Lerp(a, b, lx);
            float bottom = Mathf.Lerp(c, d, lx);
            return Mathf.Lerp(top, bottom, ly);
        }

        private static float Frac(float x) => x - Mathf.Floor(x);
    }
}
