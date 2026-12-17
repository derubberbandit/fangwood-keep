using Fangwood.Monsters;
using Fangwood.Save;
using Fangwood.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fangwood.Editor
{
    internal static class TestRoomLighting
    {
        private static Material Surface(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/" + name + ".mat");

        private static Texture2D Texture(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/" + name + ".png");

        internal static void Build(Transform level)
        {
            var surfaces = level.gameObject.AddComponent<CourtyardSurfaces>();
            surfaces.wall = Surface("Stone");
            surfaces.pillar = Surface("Pillar");
            surfaces.ground = Surface("Floor");
            surfaces.oak = Surface("Oak");
            surfaces.masonry = Texture("Ashlar");
            surfaces.pavement = Texture("Flags");
            surfaces.grain = Texture("Timber");

            RenderSettings.skybox = Surface("Vesper");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.44f, 0.49f, 0.66f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.33f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.21f, 0.24f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.024f;
            RenderSettings.fogColor = new Color(0.35f, 0.32f, 0.43f);
            var sun = GameObject.Find("Directional Light");
            if (sun != null && sun.TryGetComponent<Light>(out var light))
            {
                light.color = new Color(0.74f, 0.79f, 1f);
                light.intensity = 0.85f;
                light.shadowStrength = 0.7f;
                EditorUtility.SetDirty(light);
            }

            var trim = new GameObject("Parapets").transform;
            trim.SetParent(level, false);
            for (int side = 0; side < 4; side++)
            {
                var edge = new GameObject("Wall trim").transform;
                edge.SetParent(trim, false);
                edge.localRotation = Quaternion.Euler(0, 90 * side, 0);
                Block(edge, "Coping", new Vector3(0, 3.94f, 15), new Vector3(30, 0.25f, 1.28f), surfaces.pillar);
                for (int i = -5; i <= 5; i++)
                    Block(edge, "Merlon", new Vector3(i * 2.7f, 4.52f, 15), new Vector3(1.48f, 0.96f, 1), surfaces.wall);
            }
            Torch(level, "west", new Vector3(-2.2f, 1.8f, -4.25f), -90);
            Torch(level, "east", new Vector3(2.2f, 1.8f, -4.25f), 90);
            Torch(level, "northwest", new Vector3(-6, 1.8f, 14.15f), 0);
            Torch(level, "northeast", new Vector3(6, 1.8f, 14.15f), 0);
            Torch(level, "store", new Vector3(-6, 1.8f, -0.3f), 180);
            Torch(level, "vault", new Vector3(6, 1.8f, -0.3f), 180);
        }

        private static void Torch(Transform parent, string id, Vector3 at, float yaw)
        {
            var root = new GameObject("Torch " + id).transform;
            root.SetParent(parent, false);
            root.localPosition = at;
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            root.gameObject.AddComponent<SaveableId>().SetId("testroom.torch." + id);
            var trigger = root.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(0.46f, 1.25f, 0.5f);
            trigger.center = Vector3.up * 0.1f;
            var torch = root.gameObject.AddComponent<WallTorch>();
            var metal = Surface("Iron");
            Block(root, "Mount", new Vector3(0, -0.22f, 0.3f), new Vector3(0.24f, 0.54f, 0.14f), metal);
            Block(root, "Bracket", new Vector3(0, -0.33f, 0.14f), new Vector3(0.1f, 0.12f, 0.38f), metal);
            Block(root, "Shaft", new Vector3(0, -0.15f, 0), new Vector3(0.12f, 0.68f, 0.12f), Surface("Oak"));
            Block(root, "Cup", new Vector3(0, 0.12f, 0), new Vector3(0.26f, 0.2f, 0.26f), metal);
            Block(root, "Lip", new Vector3(0, 0.21f, 0), new Vector3(0.32f, 0.06f, 0.32f), Surface("Brass"));
            var fire = new GameObject("Flame", typeof(SpriteRenderer), typeof(BillboardSprite));
            fire.transform.SetParent(root, false);
            fire.transform.localPosition = new Vector3(0, 0.22f, 0);
            torch.flame = fire.GetComponent<SpriteRenderer>();
            var glow = new GameObject("Firelight");
            glow.transform.SetParent(root, false);
            glow.transform.localPosition = new Vector3(0, 0.42f, -0.23f);
            torch.glow = glow.AddComponent<Light>();
            torch.glow.type = LightType.Point;
            torch.glow.color = new Color(1f, 0.52f, 0.21f);
            torch.glow.range = 6.6f;
            torch.glow.intensity = 5f;
        }

        private static void Block(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = pos;
            block.transform.localScale = size;
            block.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(block.GetComponent<BoxCollider>());
        }
    }
}
