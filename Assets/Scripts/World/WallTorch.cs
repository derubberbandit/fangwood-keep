using Fangwood.Save;
using UnityEngine;

namespace Fangwood.World
{
    /// <summary>A persistent wall sconce. Its animation uses scaled time and never rolls combat RNG.</summary>
    [RequireComponent(typeof(SaveableId))]
    public class WallTorch : WorldAction
    {
        public Light glow;
        public SpriteRenderer flame;
        public bool Lit { get; private set; }
        public override string Prompt => Lit ? "Extinguish torch" : "Light torch";
        private static readonly Sprite[] Frames = new Sprite[6];
        private string key;
        private float intensity;
        private float phase;

        private void Start()
        {
            key = GetComponent<SaveableId>().Id;
            intensity = glow.intensity;
            phase = transform.position.x * 17f + transform.position.z * 13f;
            SetLit(SaveManager.Instance == null || SaveManager.Instance.World.GetBool(key, true));
        }

        public override void Use()
        {
            SetLit(!Lit);
            if (SaveManager.Instance != null) SaveManager.Instance.World.SetBool(key, Lit);
        }

        private void SetLit(bool lit)
        {
            Lit = lit;
            glow.enabled = flame.enabled = lit;
            if (lit) Animate();
        }

        private void Update()
        {
            if (Lit && Time.deltaTime > 0) Animate();
        }

        private void Animate()
        {
            float t = Time.time + phase;
            glow.intensity = intensity * (1f + 0.06f * Mathf.Sin(15f * t) + 0.10f * Mathf.Sin(8.7f * t));
            int i = Mathf.FloorToInt(Mathf.Repeat(t * 11f, Frames.Length));
            if (Frames[i] == null) Frames[i] = MakeFlame(i);
            flame.sprite = Frames[i];
        }

        private static Sprite MakeFlame(int index)
        {
            const int w = 20, h = 32;
            var pixels = new Color32[w * h];
            float phase = index * Mathf.PI / 3;
            for (int y = 0; y < h; y++)
            {
                float t = y / 31f;
                float center = 9.5f + Mathf.Sin(t * 8 + phase) * t * 5f;
                float radius = 8f * (1 - t) * (0.82f + 0.2f * Mathf.Sin(t * 12 - phase));
                for (int x = 0; x < w; x++)
                {
                    float d = Mathf.Abs(x - center);
                    if (d > radius || t > 0.89f + 0.1f * Mathf.Cos(phase)) continue;
                    pixels[y*w+x] = d < radius * 0.58f && t < 0.41f ? new Color32(255, 249, 191, 255) :
                        d < radius * 0.78f && t < 0.65f ? new Color32(255, 187, 44, 255) :
                        new Color32(249, 78, 20, 230);
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Torch flame", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0), 54f);
        }
    }
}
