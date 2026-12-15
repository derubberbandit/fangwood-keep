using System.Collections.Generic;
using UnityEngine;

namespace Fangwood.Monsters
{
    /// <summary>
    /// Generates simple original placeholder art at runtime (a white humanoid silhouette that the
    /// SpriteRenderer tints). Replace with real sprites via MonsterDefinition.sprite.
    /// </summary>
    public static class PlaceholderSprites
    {
        private const int Width = 64;
        private const int Height = 128;
        private static Texture2D silhouetteTexture;
        private static readonly Dictionary<float, Sprite> byHeight = new Dictionary<float, Sprite>();

        public static Sprite Silhouette(float worldHeight)
        {
            worldHeight = Mathf.Max(0.1f, worldHeight);
            if (byHeight.TryGetValue(worldHeight, out var cached) && cached != null) return cached;

            if (silhouetteTexture == null) silhouetteTexture = BuildSilhouette();
            var sprite = Sprite.Create(silhouetteTexture, new Rect(0, 0, Width, Height),
                new Vector2(0.5f, 0f), Height / worldHeight);
            sprite.name = "PlaceholderSilhouette";
            byHeight[worldHeight] = sprite;
            return sprite;
        }

        private static Texture2D BuildSilhouette()
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "PlaceholderSilhouette"
            };

            var pixels = new Color32[Width * Height];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    bool inside =
                        InEllipse(x, y, 32, 108, 11, 13) ||          // head
                        InEllipse(x, y, 32, 68, 17, 28) ||           // torso
                        InBox(x, y, 20, 4, 28, 46) ||                // left leg
                        InBox(x, y, 36, 4, 44, 46) ||                // right leg
                        InBox(x, y, 9, 48, 15, 90) ||                // left arm
                        InBox(x, y, 49, 48, 55, 90);                 // right arm
                    bool eye = InEllipse(x, y, 27, 110, 2, 2) || InEllipse(x, y, 37, 110, 2, 2);
                    pixels[y * Width + x] = !inside ? new Color32(0, 0, 0, 0)
                        : eye ? new Color32(40, 10, 10, 255)
                        : new Color32(255, 255, 255, 255);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static bool InEllipse(int x, int y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return dx * dx + dy * dy <= 1f;
        }

        private static bool InBox(int x, int y, int x0, int y0, int x1, int y1) =>
            x >= x0 && x <= x1 && y >= y0 && y <= y1;
    }
}
