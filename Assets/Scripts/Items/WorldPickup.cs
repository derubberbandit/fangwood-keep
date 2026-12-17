using System.Collections.Generic;
using Fangwood.Data;
using Fangwood.World;
using Fangwood.Monsters;
using UnityEngine;

namespace Fangwood.Items
{
    /// <summary>
    /// Something on the ground the party can take: gold and/or items. Used both for pickups placed in a scene
    /// (give them a SaveableId) and for loot piles monsters drop (spawned by LootManager).
    /// Objects without a custom renderer get an illustrated billboard and a matching click target.
    /// Its collider is a trigger, so it never blocks movement, attacks or line of sight.
    /// A placed pickup can also hold random items of a treasure level (a chest); LootManager rolls them once, and
    /// from then on they are saved like any other contents.
    /// </summary>
    public class WorldPickup : WorldAction
    {
        public override float Range => LootManager.Instance != null ? LootManager.Instance.pickupRange : 3f;
        public override Vector3 UsePoint => transform.position + Vector3.up * 0.15f;
        public bool IsChest => treasureLevel > 0 && randomSlots > 0;
        public override string Prompt => IsChest ? "Search treasure" :
            Contents.Count == 1 && gold == 0 ? "Take " + Contents[0].Name :
            Contents.Count == 0 ? $"Take {gold} gold" : "Take loot";
        public override void Use()
        {
            if (LootManager.Instance != null) LootManager.Instance.Take(this);
        }

        private static readonly List<WorldPickup> all = new List<WorldPickup>();
        public static IReadOnlyList<WorldPickup> All => all;

        [Min(0)] public int gold;
        [Tooltip("Plain items placed here by hand.")]
        public List<ItemDefinition> items = new List<ItemDefinition>();

        [Header("Random contents (chests)")]
        [Tooltip("Treasure level 1-6 of the random slots. 0 = none.")]
        [Range(0, 6)] public int treasureLevel;
        [Tooltip("Random slots: each holds a random item of the treasure level, or sometimes gold.")]
        [Min(0)] public int randomSlots;

        private List<ItemInstance> contents;

        /// <summary>True for loot piles spawned during play (saved by position, not by id).</summary>
        public bool IsDropped { get; set; }

        /// <summary>True once the random slots have been rolled (or the contents came from a save).</summary>
        public bool Rolled { get; set; }

        public bool HasUnrolledSlots => !Rolled && IsChest;

        /// <summary>The real items here. Starts as copies of <see cref="items"/>.</summary>
        public List<ItemInstance> Contents
        {
            get
            {
                if (contents == null)
                {
                    contents = new List<ItemInstance>();
                    foreach (var definition in items)
                        if (definition != null) contents.Add(new ItemInstance(definition));
                }
                return contents;
            }
        }

        public bool IsEmpty => gold <= 0 && Contents.Count == 0 && !HasUnrolledSlots;

        /// <summary>"12 gold, Redroot Tonic" for prompts and logs.</summary>
        public string Describe()
        {
            var parts = new List<string>();
            if (gold > 0) parts.Add($"{gold} gold");
            foreach (var item in Contents) if (item != null) parts.Add(item.Name);
            if (HasUnrolledSlots) parts.Add("something");
            return parts.Count > 0 ? string.Join(", ", parts) : "nothing";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private SpriteRenderer illustration;
        private BoxCollider clickTarget;

        private void Start()
        {
            if (GetComponentInChildren<Renderer>() == null)
            {
                var art = new GameObject("Loot", typeof(SpriteRenderer), typeof(BillboardSprite));
                art.transform.SetParent(transform, false);
                illustration = art.GetComponent<SpriteRenderer>();
                clickTarget = gameObject.AddComponent<BoxCollider>();
                RefreshArt();
                if (illustration.sprite == null)
                {
                    // Small test scenes can omit the database. Keep their pickups visible and usable.
                    var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    marker.transform.SetParent(transform, false);
                    marker.transform.localScale = Vector3.one * 0.35f;
                    marker.transform.localPosition = Vector3.up * 0.18f;
                    Destroy(marker.GetComponent<Collider>());
                    clickTarget.size = Vector3.one * 0.65f;
                    clickTarget.center = Vector3.up * 0.2f;
                }
            }
            foreach (var c in GetComponentsInChildren<Collider>()) c.isTrigger = true;
        }

        public void RefreshArt()
        {
            if (illustration == null || LootManager.Instance == null) return;
            var sprite = LootManager.Instance.Art.ForPickup(this);
            if (sprite == null) return;
            illustration.sprite = sprite;
            float size = IsChest ? 1f : Contents.Count == 0 ? 0.43f : 0.62f;
            float scale = size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            illustration.transform.localScale = Vector3.one * scale;
            illustration.transform.localPosition = Vector3.up * (-sprite.bounds.min.y * scale);
            clickTarget.size = new Vector3(size + 0.12f, size + 0.12f, size);
            clickTarget.center = Vector3.up * (size * 0.5f);
        }
    }
}
