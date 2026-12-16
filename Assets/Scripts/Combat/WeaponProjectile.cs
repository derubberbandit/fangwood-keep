using System;
using UnityEngine;

namespace Fangwood.Combat
{
    /// <summary>
    /// Placeholder arrow, bolt or shot: a thin stick that flies point first in a straight line, calls back on
    /// arrival and removes itself. Pure presentation; PlayerAttack decides the outcome.
    /// </summary>
    public class WeaponProjectile : MonoBehaviour
    {
        private Vector3 from, to;
        private float flightTime, elapsed;
        private Action onArrive;
        private Material material;

        public static WeaponProjectile Launch(Vector3 from, Vector3 to, float flightTime, Color color, float length, Action onArrive)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Arrow";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from;
            go.transform.localScale = new Vector3(0.035f, 0.035f, Mathf.Max(0.05f, length));
            Vector3 direction = to - from;
            if (direction.sqrMagnitude > 1e-6f) go.transform.rotation = Quaternion.LookRotation(direction);

            var projectile = go.AddComponent<WeaponProjectile>();
            projectile.from = from;
            projectile.to = to;
            projectile.flightTime = Mathf.Max(0.01f, flightTime);
            projectile.onArrive = onArrive;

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
            return projectile;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flightTime);
            transform.position = Vector3.Lerp(from, to, t);
            if (t < 1f) return;

            try { onArrive?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
            onArrive = null;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
