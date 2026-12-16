using System.Collections.Generic;
using UnityEngine;

namespace RailRush.Core
{
    /// <summary>
    /// Every texture in the game is generated at startup: gravel ballast, sleeper
    /// wood, brushed steel, concrete, platform tiles, city facades with lit windows,
    /// billboard posters and graffiti. Generated art keeps the project asset-free
    /// and keeps the download small, and the cache means each texture exists once.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static partial class ProceduralTextures
    {
        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        static readonly Color32[] FacadeWalls =
        {
            new Color32(226, 206, 178, 255),
            new Color32(196, 214, 226, 255),
            new Color32(226, 196, 196, 255),
            new Color32(206, 220, 198, 255),
            new Color32(214, 204, 226, 255)
        };

        static readonly Color32[] PosterBackgrounds =
        {
            new Color32(238, 92, 66, 255),
            new Color32(46, 132, 214, 255),
            new Color32(246, 190, 48, 255)
        };

        public static Texture2D Gravel() { return Cached("gravel", BuildGravel); }
        public static Texture2D Wood() { return Cached("wood", BuildWood); }
        public static Texture2D Steel() { return Cached("steel", BuildSteel); }
        public static Texture2D Concrete() { return Cached("concrete", BuildConcrete); }
        public static Texture2D Tiles() { return Cached("tiles", BuildTiles); }
        public static Texture2D Graffiti() { return Cached("graffiti", BuildGraffiti); }
        public static Texture2D Facade(int variant) { return Cached("facade" + variant, () => BuildFacade(variant)); }
        public static Texture2D Poster(int variant) { return Cached("poster" + variant, () => BuildPoster(variant)); }

        static Texture2D Cached(string key, System.Func<Texture2D> build)
        {
            Texture2D texture;
            if (Cache.TryGetValue(key, out texture) && texture != null) return texture;

            texture = build();
            texture.name = "RR_" + key;
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Bilinear;
            texture.anisoLevel = 4;
            texture.Apply(true, true);
            Cache[key] = texture;
            return texture;
        }

        static Texture2D New(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, true);
        }

        static void Fill(Color32[] pixels, Color32 color)
        {
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        }

        static void Disc(Color32[] pixels, int width, int height, int cx, int cy, int radius, Color32 color)
        {
            for (int y = -radius; y <= radius; y++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + y * y > radius * radius) continue;
                    int px = ((cx + x) % width + width) % width;
                    int py = ((cy + y) % height + height) % height;
                    pixels[py * width + px] = color;
                }
            }
        }

        static void Rect(Color32[] pixels, int width, int x0, int y0, int w, int h, Color32 color)
        {
            for (int y = y0; y < y0 + h; y++)
            {
                for (int x = x0; x < x0 + w; x++)
                {
                    if (x < 0 || y < 0 || x >= width) continue;
                    int index = y * width + x;
                    if (index < 0 || index >= pixels.Length) continue;
                    pixels[index] = color;
                }
            }
        }

        static Texture2D BuildGravel()
        {
            int size = 256;
            Color32[] pixels = new Color32[size * size];
            Fill(pixels, new Color32(70, 68, 64, 255));

            System.Random rng = new System.Random(1101);
            for (int i = 0; i < 2600; i++)
            {
                int value = rng.Next(46, 128);
                Disc(pixels, size, size, rng.Next(size), rng.Next(size), rng.Next(1, 4),
                     new Color32((byte)value, (byte)(value - 3), (byte)(value - 9), 255));
            }

            Texture2D texture = New(size, size);
            texture.SetPixels32(pixels);
            return texture;
        }

        static Texture2D BuildWood()
        {
            int width = 128, height = 128;
            Color32[] pixels = new Color32[width * height];
            System.Random rng = new System.Random(2202);

            for (int y = 0; y < height; y++)
            {
                int grain = rng.Next(-10, 11);
                for (int x = 0; x < width; x++)
                {
                    int wave = (int)(Mathf.Sin((y + grain) * 0.35f) * 7f);
                    byte r = (byte)Mathf.Clamp(88 + wave + grain, 40, 150);
                    byte g = (byte)Mathf.Clamp(64 + wave + grain, 28, 120);
                    byte b = (byte)Mathf.Clamp(44 + wave, 16, 96);
                    pixels[y * width + x] = new Color32(r, g, b, 255);
                }
            }

            for (int y = 0; y < height; y += 42)
            {
                Rect(pixels, width, 0, y, width, 2, new Color32(40, 28, 20, 255));
            }

            Texture2D texture = New(width, height);
            texture.SetPixels32(pixels);
            return texture;
        }

        static Texture2D BuildSteel()
        {
            int width = 128, height = 128;
            Color32[] pixels = new Color32[width * height];
            System.Random rng = new System.Random(3303);

            for (int x = 0; x < width; x++)
            {
                int streak = rng.Next(-14, 15);
                for (int y = 0; y < height; y++)
                {
                    int value = Mathf.Clamp(150 + streak + rng.Next(-6, 7), 90, 230);
                    pixels[y * width + x] = new Color32((byte)value, (byte)value, (byte)Mathf.Clamp(value + 8, 0, 255), 255);
                }
            }

            Texture2D texture = New(width, height);
            texture.SetPixels32(pixels);
            return texture;
        }

        static Texture2D BuildConcrete()
        {
            int size = 128;
            Color32[] pixels = new Color32[size * size];
            System.Random rng = new System.Random(4404);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int value = Mathf.Clamp(168 + rng.Next(-12, 13), 120, 220);
                    pixels[y * size + x] = new Color32((byte)value, (byte)value, (byte)Mathf.Clamp(value - 4, 0, 255), 255);
                }
            }

            for (int y = 0; y < size; y += 64)
            {
                Rect(pixels, size, 0, y, size, 2, new Color32(128, 128, 126, 255));
            }

            Texture2D texture = New(size, size);
            texture.SetPixels32(pixels);
            return texture;
        }

        static Texture2D BuildTiles()
        {
            int size = 128;
            Color32[] pixels = new Color32[size * size];
            System.Random rng = new System.Random(5505);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int value = Mathf.Clamp(196 + rng.Next(-8, 9), 150, 240);
                    pixels[y * size + x] = new Color32((byte)value, (byte)value, (byte)Mathf.Clamp(value - 6, 0, 255), 255);
                }
            }

            for (int i = 0; i < size; i += 32)
            {
                Rect(pixels, size, 0, i, size, 2, new Color32(150, 150, 148, 255));
                Rect(pixels, size, i, 0, 2, size, new Color32(150, 150, 148, 255));
            }

            Texture2D texture = New(size, size);
            texture.SetPixels32(pixels);
            return texture;
        }

        static Texture2D BuildGraffiti()
        {
            int size = 256;
            Color32[] pixels = new Color32[size * size];
            System.Random rng = new System.Random(6606);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int value = Mathf.Clamp(150 + rng.Next(-14, 15), 100, 200);
                    pixels[y * size + x] = new Color32((byte)value, (byte)value, (byte)Mathf.Clamp(value - 6, 0, 255), 255);
                }
            }

            Color32[] inks =
            {
                new Color32(232, 76, 96, 255),
                new Color32(64, 176, 232, 255),
                new Color32(248, 200, 64, 255),
                new Color32(120, 200, 120, 255)
            };

            for (int blob = 0; blob < 14; blob++)
            {
                Color32 ink = inks[rng.Next(inks.Length)];
                int cx = rng.Next(size), cy = rng.Next(size);
                int radius = rng.Next(10, 30);
                for (int i = 0; i < 3; i++)
                {
                    Disc(pixels, size, size, cx + rng.Next(-18, 19), cy + rng.Next(-18, 19), radius / 2 + rng.Next(4, 10), ink);
                }
            }

            for (int stripe = 0; stripe < 5; stripe++)
            {
                Color32 ink = inks[rng.Next(inks.Length)];
                int y0 = rng.Next(size);
                Rect(pixels, size, 0, y0, size, rng.Next(4, 9), ink);
            }

            Texture2D texture = New(size, size);
            texture.SetPixels32(pixels);
            return texture;
        }

        static Texture2D BuildFacade(int variant)
        {
            int width = 128, height = 256;
            Color32[] pixels = new Color32[width * height];
            System.Random rng = new System.Random(7707 + variant * 131);

            Color32 wall = FacadeWalls[variant % FacadeWalls.Length];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int jitter = rng.Next(-8, 9);
                    pixels[y * width + x] = new Color32(
                        (byte)Mathf.Clamp(wall.r + jitter, 0, 255),
                        (byte)Mathf.Clamp(wall.g + jitter, 0, 255),
                        (byte)Mathf.Clamp(wall.b + jitter, 0, 255), 255);
                }
            }

            const int columns = 4;
            const int rows = 10;
            int cellWidth = width / columns;
            int cellHeight = height / rows;

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    int x0 = column * cellWidth + 10;
                    int y0 = row * cellHeight + 8;
                    int w = cellWidth - 20;
                    int h = cellHeight - 16;

                    bool lit = rng.NextDouble() < 0.32;
                    Color32 glass = lit
                        ? new Color32(252, 224, 160, 255)
                        : new Color32(96, 116, 138, 255);

                    Rect(pixels, width, x0, y0, w, h, glass);
                    Rect(pixels, width, x0, y0, w, 3, new Color32(70, 78, 90, 255));
                    Rect(pixels, width, x0 + w / 2 - 1, y0, 2, h, new Color32(70, 78, 90, 255));
                }
            }

            Texture2D texture = New(width, height);
            texture.SetPixels32(pixels);
            return texture;
        }

        static Texture2D BuildPoster(int variant)
        {
            int size = 128;
            Color32[] pixels = new Color32[size * size];
            System.Random rng = new System.Random(8808 + variant * 97);

            Color32 background = PosterBackgrounds[variant % PosterBackgrounds.Length];
            Fill(pixels, background);

            Color32 accent = new Color32(250, 250, 245, 255);
            Color32 dark = new Color32(32, 34, 44, 255);

            Rect(pixels, size, 0, 0, size, 22, dark);
            Rect(pixels, size, 0, size - 14, size, 14, accent);

            for (int i = 0; i < 4; i++)
            {
                Rect(pixels, size, rng.Next(10, 70), rng.Next(30, 90), rng.Next(20, 46), rng.Next(8, 18), accent);
            }

            Disc(pixels, size, size, rng.Next(40, 90), rng.Next(40, 90), rng.Next(14, 26), dark);

            Texture2D texture = New(size, size);
            texture.SetPixels32(pixels);
            return texture;
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }
    }
}
