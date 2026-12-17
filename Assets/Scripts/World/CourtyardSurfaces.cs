using UnityEngine;

namespace Fangwood.World
{
    /// <summary>Scale the blockout's UVs by wall length so long walls and short piers share a stone size.</summary>
    public class CourtyardSurfaces : MonoBehaviour
    {
        public Material wall, pillar, ground, oak;
        public Texture2D masonry, pavement, grain;

        private void Awake()
        {
            var props = new MaterialPropertyBlock();
            foreach (var mesh in GetComponentsInChildren<MeshRenderer>())
            {
                var mat = mesh.sharedMaterial;
                if (mat != wall && mat != pillar && mat != ground && mat != oak) continue;
                var size = mesh.transform.lossyScale;
                var texture = mat == oak ? grain : mat == ground ? pavement : masonry;
                if (texture == null) continue;
                float u = mat == ground ? size.x / 3.2f : Mathf.Max(size.x, size.z) / 4f;
                float v = mat == ground ? size.z / 3.2f : size.y / 4f;
                float tint = mat == ground ? 0.83f : mat == pillar ? 0.72f : 1f;
                mesh.GetPropertyBlock(props);
                props.SetTexture("_BaseMap", texture);
                props.SetVector("_BaseMap_ST", mat == oak ? new Vector4(1, 1, 0, 0) : new Vector4(u, v, 0, 0));
                props.SetColor("_BaseColor", new Color(tint, tint, tint));
                props.SetFloat("_Smoothness", 0.12f);
                mesh.SetPropertyBlock(props);
            }
        }
    }
}
