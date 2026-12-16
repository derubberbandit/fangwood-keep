using Fangwood.Items;
using Fangwood.Save;
using Fangwood.World;
using UnityEngine;

namespace Fangwood.Editor
{
    /// <summary>Two small side rooms. The original north-south combat lane stays unobstructed.</summary>
    internal static class TestRoomDoors
    {
        internal static void Build(Transform level, Transform party, Transform pickups)
        {
            party.gameObject.AddComponent<WorldInteraction>();
            var stone = TestRoomBuilder.Material("Stone", new Color(0.42f, 0.40f, 0.38f));
            var trim = TestRoomBuilder.Material("Pillar", new Color(0.35f, 0.33f, 0.40f));
            var oak = TestRoomBuilder.Material("Oak", new Color(0.44f, 0.22f, 0.1f));
            var iron = TestRoomBuilder.Material("Iron", new Color(0.13f, 0.16f, 0.19f));
            var brass = TestRoomBuilder.Material("Brass", new Color(0.94f, 0.62f, 0.2f));

            Room(level, -1, stone, trim, oak, iron, brass);
            Room(level, 1, stone, trim, oak, iron, brass);

            // The original jerkin lies inside the west room.
            var cache = Child(pickups, "Pickup vault", new Vector3(5.35f, 0, -2f));
            cache.gameObject.AddComponent<SaveableId>().SetId("testroom.pickup.vault");
            var treasure = cache.gameObject.AddComponent<WorldPickup>();
            treasure.gold = 35;
            treasure.treasureLevel = 2;
            treasure.randomSlots = 2;
        }

        private static void Room(Transform level, int side, Material stone, Material trim, Material oak, Material iron, Material brass)
        {
            bool east = side > 0;
            var room = Child(level, east ? "East vault" : "West store", new Vector3(side * 5.35f, 0, -5.3f));
            Box(room, "Rear wall", new Vector3(0, 2, 4.45f), new Vector3(5.9f, 4, 0.4f), stone);
            Box(room, "Lintel", new Vector3(0, 3.4f, 0), new Vector3(2, 1.2f, 0.8f), stone);
            var frame = Child(room, east ? "Iron Gate" : "Oak Door", Vector3.up * 1.4f);
            frame.gameObject.AddComponent<SaveableId>().SetId(east ? "testroom.door.east" : "testroom.door.west");
            var door = frame.gameObject.AddComponent<SlidingDoor>();
            door.switchOnly = east;
            door.travel = side * 2.08f;
            foreach (int dir in new[] { -1, 1 })
            {
                Box(room, "Side wall", new Vector3(dir * 2.75f, 2, 2.3f), new Vector3(0.4f, 4, 4.2f), stone);
                float width = dir == side ? 2.25f : 1.95f;
                Box(room, "Front wall", new Vector3(dir * (1 + width / 2), 2, 0), new Vector3(width, 4, 0.8f), stone);
                Box(frame, "Jamb", new Vector3(dir * 1.15f, 0, 0), new Vector3(0.3f, 2.8f, 1.03f), trim);
            }
            Box(frame, "Crown", new Vector3(0, 1.52f, 0), new Vector3(2.84f, 0.3f, 1.06f), trim);
            var key = Box(frame, "Keystone", new Vector3(0, 1.56f, 0), new Vector3(0.33f, 0.33f, 1.1f), brass, false);
            key.localRotation = Quaternion.Euler(0, 0, 45);

            var leaf = Child(frame, "Sliding panel", Vector3.zero);
            door.leaf = leaf.gameObject.AddComponent<BoxCollider>();
            door.leaf.size = new Vector3(2, 2.8f, 0.25f);
            Box(leaf, "Core", Vector3.zero, new Vector3(2, 2.79f, 0.15f), iron, false);
            for (int i = -3; i <= 3; i++)
                Box(leaf, "Plank", new Vector3(i * 0.284f, 0, 0), new Vector3(0.268f, 2.76f, 0.19f), east ? trim : oak, false);
            foreach (int dir in new[] { -1, 1 })
            {
                Box(leaf, "Strap", new Vector3(0, dir * 0.86f, 0), new Vector3(2, 0.17f, 0.23f), iron, false);
                Box(leaf, "Edge", new Vector3(dir * 0.92f, 0, 0), new Vector3(0.11f, 2.8f, 0.24f), iron, false);
                if (east) Lever(room, door, dir, iron, brass);
            }
            var plate = Box(leaf, "Boss", new Vector3(east ? 0f : 0.55f, 0, 0), new Vector3(0.44f, 0.44f, 0.26f), iron, false);
            plate.localRotation = Quaternion.Euler(0, 0, 45);
            Box(leaf, "Grip", plate.localPosition, new Vector3(east ? 0.2f : 0.08f, 0.28f, 0.34f), brass, false);
        }

        private static void Lever(Transform room, SlidingDoor gate, int side, Material iron, Material brass)
        {
            var root = Child(room, side < 0 ? "Outer lever" : "Inner lever", new Vector3(-1.83f, 1.36f, side * 0.46f));
            if (side > 0) root.localRotation = Quaternion.Euler(0, 180, 0);
            var lever = root.gameObject.AddComponent<GateLever>();
            lever.gate = gate;
            var hit = root.gameObject.AddComponent<BoxCollider>();
            hit.center = new Vector3(0, 0, -0.15f);
            hit.size = new Vector3(0.64f, 1.08f, 0.42f);
            Box(root, "Brass rim", Vector3.zero, new Vector3(0.62f, 1.05f, 0.12f), brass, false);
            Box(root, "Socket", Vector3.back * 0.06f, new Vector3(0.52f, 0.95f, 0.08f), iron, false);
            lever.handle = Child(root, "Pivot", Vector3.back * 0.1f);
            lever.handle.localRotation = Quaternion.Euler(-45, 0, 0);
            Box(lever.handle, "Arm", Vector3.up * 0.2f, new Vector3(0.1f, 0.4f, 0.1f), brass, false);
            Box(lever.handle, "Handle", Vector3.up * 0.41f, new Vector3(0.34f, 0.15f, 0.15f), brass, false);
            var light = Child(root, "Amber glow", Vector3.back * 0.8f).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 3.5f;
            light.color = new Color(1f, 0.65f, 0.3f);
            light.intensity = 2f;
        }

        private static Transform Child(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        private static Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(go.GetComponent<BoxCollider>());
            return go.transform;
        }
    }
}
