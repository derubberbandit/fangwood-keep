using System;
using UnityEngine;

namespace Fangwood.Magic
{
    /// <summary>
    /// Placeholder spell bolt: a glowing ball with a light that flies in a straight line, calls back on arrival,
    /// then flashes (bigger for bursts) and removes itself. Pure presentation; the caster decides the outcome.
    /// </summary>
    public class SpellProjectile : MonoBehaviour
    {
        private Vector3 from, to;
        private float flightTime, elapsed;
        private float burstRadius;
        private Action onArrive;
        private bool arrived;
        private float flashTime;
        private Light glow;
        private Material material;
        private Color color;

        private const float FlashDuration = 0.25f;

        public static SpellProjectile Launch(Vector3 from, Vector3 to, float flightTime, Color color, float burstRadius, Action onArrive)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Spell Bolt";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from;
            go.transform.localScale = Vector3.one * 0.3f;

            var projectile = go.AddComponent<SpellProjectile>();
            projectile.from = from;
            projectile.to = to;
            projectile.flightTime = Mathf.Max(0.01f, flightTime);
            projectile.burstRadius = burstRadius;
            projectile.onArrive = onArrive;
            projectile.color = color;

            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var renderer = go.GetComponent<MeshRenderer>();
            if (shader != null)
            {
                projectile.material = new Material(shader);
                if (projectile.material.HasProperty("_BaseColor")) projectile.material.SetColor("_BaseColor", color);
                else projectile.material.color = color;
                renderer.sharedMaterial = projectile.material;
            }
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            projectile.glow = go.AddComponent<Light>();
            projectile.glow.type = LightType.Point;
            projectile.glow.color = color;
            projectile.glow.range = 6f;
            projectile.glow.intensity = 3f;
            return projectile;
        }

        private void Update()
        {
            if (!arrived)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / flightTime);
                transform.position = Vector3.Lerp(from, to, t);
                if (t < 1f) return;

                arrived = true;
                try { onArrive?.Invoke(); }
                catch (Exception e) { Debug.LogException(e); }
            }

            // Impact flash.
            flashTime += Time.deltaTime;
            float f = Mathf.Clamp01(flashTime / FlashDuration);
            float size = Mathf.Lerp(0.3f, burstRadius > 0f ? burstRadius * 2f : 0.9f, f);
            transform.localScale = Vector3.one * size;
            var faded = new Color(color.r, color.g, color.b, 1f - f);
            if (material != null)
            {
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", faded * (1f - f));
                else material.color = faded;
            }
            glow.intensity = Mathf.Lerp(burstRadius > 0f ? 8f : 4f, 0f, f);
            glow.range = Mathf.Max(6f, size * 2f);
            if (f >= 1f) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
