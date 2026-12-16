using System;
using UnityEngine;

namespace Fangwood.Combat
{
    /// <summary>
    /// Placeholder arrow, bolt or shot: a thin stick that flies point first in a straight line, calls back on
    /// arrival and removes itself. Pure presentation; PlayerAttack decides the outcome.
    /// </summary>
    public class WeaponProjectile : ProjectileFlight
    {
        private Material material;

        public static WeaponProjectile Launch(Vector3 from, Vector3 to, float flightTime, Color color, float length, Action onArrive)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Arrow";
            go.GetComponent<Collider>().enabled = false;
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from;
            go.transform.localScale = new Vector3(0.035f, 0.035f, Mathf.Max(0.05f, length));
            Vector3 direction = to - from;
            if (direction.sqrMagnitude > 1e-6f) go.transform.rotation = Quaternion.LookRotation(direction);

            var projectile = go.AddComponent<WeaponProjectile>();
            projectile.BeginFlight(from, to, flightTime, onArrive);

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
            if (Arrived()) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
