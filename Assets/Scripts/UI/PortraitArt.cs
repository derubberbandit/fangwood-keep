using System.Collections.Generic;
using UnityEngine;

namespace Fangwood.UI
{
    /// <summary>
    /// Shared starter portraits for the HUD and sheet, with deterministic pixel art for other members.
    /// </summary>
    public static class PortraitArt
    {
        internal static int StarterIndex(string name) =>
            name == "Aldric" ? 0 : name == "Maren" ? 1 : name == "Vex" ? 2 : name == "Oriel" ? 3 : -1;

        // Each starter has a quarter of the atlas. Custom characters keep the procedural fallback.
        public static void Apply(UnityEngine.UI.RawImage image, string name, Fangwood.Data.CharacterClassDefinition type, Texture2D atlas)
        {
            int slot = StarterIndex(name);
            if (atlas == null || slot < 0)
            {
                image.texture = Portrait(name, type == null ? "" : type.Id + " " + type.DisplayName);
                image.uvRect = new Rect(0, 0, 1, 1);
                return;
            }
            image.texture = atlas;
            image.uvRect = new Rect(slot * 0.25f + 0.002f, 0, 0.246f, 1);
        }

        public const int Width = 64;
        public const int Height = 80;

        private static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        private static readonly Color32[] Skins =
        {
            new Color32(241, 194, 155, 255), new Color32(224, 172, 128, 255), new Color32(198, 142, 98, 255),
            new Color32(160, 108, 70, 255), new Color32(112, 74, 50, 255), new Color32(236, 204, 184, 255),
        };

        private static readonly Color32[] Hairs =
        {
            new Color32(38, 26, 18, 255), new Color32(92, 56, 30, 255), new Color32(150, 100, 52, 255),
            new Color32(206, 176, 112, 255), new Color32(168, 62, 30, 255), new Color32(28, 28, 34, 255),
            new Color32(150, 148, 144, 255),
        };

        private static readonly Color32[] Eyes =
        {
            new Color32(60, 110, 190, 255), new Color32(70, 130, 70, 255), new Color32(90, 60, 30, 255), new Color32(110, 120, 130, 255),
        };

        /// <summary>FNV-1a; unlike string.GetHashCode it is the same on every run and platform.</summary>
        public static uint StableHash(string text)
        {
            uint hash = 2166136261;
            if (text != null)
                foreach (char c in text) { hash ^= c; hash *= 16777619; }
            return hash;
        }

        /// <summary>Backdrop colour of a portrait: fixed for the four starting classes, otherwise derived from the class id.</summary>
        public static Color32 ClassColor(string classKey)
        {
            string key = (classKey ?? "").ToLowerInvariant();
            if (key.Contains("fighter")) return new Color32(150, 52, 40, 255);
            if (key.Contains("cleric")) return new Color32(186, 156, 70, 255);
            if (key.Contains("rogue")) return new Color32(62, 112, 64, 255);
            if (key.Contains("mage")) return new Color32(64, 82, 172, 255);
            return Color.HSVToRGB(StableHash(key) % 360 / 360f, 0.55f, 0.6f);
        }

        /// <summary>Cached portrait texture (point filtered, so it reads as pixel art).</summary>
        public static Texture2D Portrait(string name, string classKey)
        {
            string key = name + "|" + classKey;
            if (cache.TryGetValue(key, out var existing) && existing != null) return existing;
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "Portrait " + name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            tex.SetPixels32(PortraitPixels(name, classKey));
            tex.Apply(false, true);
            cache[key] = tex;
            return tex;
        }

        /// <summary>The portrait as raw pixels (row 0 is the bottom), oval-masked by alpha.</summary>
        public static Color32[] PortraitPixels(string name, string classKey)
        {
            uint h = StableHash(name);
            var skin = Skins[h % Skins.Length];
            var hair = Hairs[(h >> 4) % Hairs.Length];
            var eye = Eyes[(h >> 8) % Eyes.Length];
            int style = (int)((h >> 12) % 3); // 0 short, 1 long, 2 cropped
            bool beard = ((h >> 16) % 5) < 2;
            var back = ClassColor(classKey);

            var px = new Color32[Width * Height];
            for (int y = 0; y < Height; y++)
            {
                var row = Color32.Lerp(Scale(back, 0.45f), Scale(back, 1.1f), y / (float)Height);
                for (int x = 0; x < Width; x++) px[y * Width + x] = row;
            }

            var tunic = Scale(back, 0.55f);
            var shade = Scale(skin, 0.78f);
            var brow = Scale(hair, 0.8f);
            var white = new Color32(235, 232, 225, 255);
            var pupil = new Color32(15, 12, 10, 255);
            if (style == 1) FillRect(px, 13, 16, 51, 58, Scale(hair, 0.85f)); // long hair falls behind the head
            FillEllipse(px, 32, -2, 34, 20, tunic, 0, Height); // shoulders
            FillRect(px, 20, 14, 44, 16, Scale(back, 0.95f)); // collar trim
            FillRect(px, 26, 12, 38, 26, shade); // neck
            FillEllipse(px, 14.5f, 44, 3, 6, shade, 0, Height); // ears
            FillEllipse(px, 49.5f, 44, 3, 6, shade, 0, Height);
            FillEllipse(px, 32, 44, 17, 22, skin, 0, Height); // head
            FillEllipse(px, 32, 27, 11, 5, shade, 0, 26); // jaw shadow

            switch (style)
            {
                case 0:
                    FillEllipse(px, 32, 58, 18, 11, hair, 55, Height);
                    FillRect(px, 15, 48, 18, 57, hair);
                    FillRect(px, 46, 48, 49, 57, hair);
                    break;
                case 1:
                    FillEllipse(px, 32, 57, 19, 12, hair, 54, Height);
                    FillRect(px, 14, 36, 18, 56, hair);
                    FillRect(px, 46, 36, 50, 56, hair);
                    break;
                default:
                    FillEllipse(px, 32, 60, 17, 7, hair, 58, Height);
                    break;
            }

            if (beard)
            {
                FillEllipse(px, 32, 30, 16, 12, hair, 0, 36);
                FillRect(px, 27, 35, 37, 36, hair); // moustache
            }

            // Brows, eyes, nose, mouth.
            FillRect(px, 22, 52, 29, 53, brow);
            FillRect(px, 35, 52, 42, 53, brow);
            FillRect(px, 23, 47, 29, 49, white);
            FillRect(px, 35, 47, 41, 49, white);
            FillRect(px, 25, 47, 27, 49, eye);
            FillRect(px, 37, 47, 39, 49, eye);
            FillRect(px, 26, 48, 26, 48, pupil);
            FillRect(px, 38, 48, 38, 48, pupil);
            FillRect(px, 23, 50, 29, 50, shade); // eyelids
            FillRect(px, 35, 50, 41, 50, shade);
            FillRect(px, 32, 40, 33, 46, shade); // nose
            FillRect(px, 30, 39, 34, 39, shade);
            FillRect(px, 28, 33, 36, 33, Color32.Lerp(Scale(skin, 0.55f), new Color32(140, 40, 40, 255), 0.45f)); // mouth
            FillRect(px, 29, 32, 35, 32, Color32.Lerp(skin, new Color32(170, 70, 60, 255), 0.3f));

            // Light from the upper left, then the oval mask.
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                int i = y * Width + x;
                float light = 1.08f - 0.3f * x / Width + 0.08f * y / Height;
                var c = Scale(px[i], light);
                c.a = OvalAlpha(x, y, Width, Height, 0.5f);
                px[i] = c;
            }
            return px;
        }

        /// <summary>White oval ring (alpha only) for frames; tint it with an Image colour.</summary>
        public static Sprite Ring(int width, int height, float thickness)
        {
            var px = new Color32[width * height];
            float rx = width / 2f, ry = height / 2f;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float outer = OvalEdge(x, y, rx, ry, rx, ry);
                float inner = OvalEdge(x, y, rx, ry, rx - thickness, ry - thickness);
                float a = Mathf.Clamp01(outer) * Mathf.Clamp01(-inner);
                px[y * width + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            return MakeSprite(px, width, height, "Ring");
        }

        /// <summary>Filled soft white oval.</summary>
        public static Sprite Oval(int width, int height)
        {
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                px[y * width + x] = new Color32(255, 255, 255, OvalAlpha(x, y, width, height, 1f));
            return MakeSprite(px, width, height, "Oval");
        }

        /// <summary>A small upward-pointing triangle (the party marker on the minimap).</summary>
        public static Sprite Arrow(int size)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float half = (size - 1 - y) / 2f * 0.6f; // narrow dart: wide at the bottom, point at the top
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - size / 2f);
                    float inside = half - dx + 0.5f;
                    float a = Mathf.Clamp01(inside + 2f); // dark rim around a white core, readable on any floor
                    byte v = inside > 1.5f && y > 1 ? (byte)255 : (byte)20;
                    px[y * size + x] = new Color32(v, v, v, (byte)(a * 255));
                }
            }
            return MakeSprite(px, size, size, "Arrow");
        }

        private static Sprite MakeSprite(Color32[] px, int width, int height, string name)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        // Signed distance (in pixels, roughly) inside an oval: positive inside.
        private static float OvalEdge(int x, int y, float cx, float cy, float rx, float ry)
        {
            if (rx <= 0f || ry <= 0f) return -1f;
            float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
            return (1f - Mathf.Sqrt(dx * dx + dy * dy)) * Mathf.Min(rx, ry);
        }

        private static byte OvalAlpha(int x, int y, int width, int height, float softness)
        {
            float d = OvalEdge(x, y, width / 2f, height / 2f, width / 2f, height / 2f);
            return (byte)(Mathf.Clamp01(d / softness) * 255);
        }

        private static Color32 Scale(Color32 c, float f) =>
            new Color32((byte)Mathf.Clamp(c.r * f, 0, 255), (byte)Mathf.Clamp(c.g * f, 0, 255), (byte)Mathf.Clamp(c.b * f, 0, 255), c.a);

        private static void FillRect(Color32[] px, int x0, int y0, int x1, int y1, Color32 c)
        {
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(Height - 1, y1); y++)
            for (int x = Mathf.Max(0, x0); x <= Mathf.Min(Width - 1, x1); x++)
                px[y * Width + x] = c;
        }

        // Ellipse clipped to rows [minY, maxY).
        private static void FillEllipse(Color32[] px, float cx, float cy, float rx, float ry, Color32 c, int minY, int maxY)
        {
            for (int y = Mathf.Max(0, minY); y < Mathf.Min(Height, maxY); y++)
            for (int x = 0; x < Width; x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f) px[y * Width + x] = c;
            }
        }
    }
}
