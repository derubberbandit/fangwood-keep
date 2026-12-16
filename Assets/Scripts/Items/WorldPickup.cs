using System.Collections.Generic;
using Fangwood.Data;
using Fangwood.World;
using UnityEngine;

namespace Fangwood.Items
{
    /// <summary>
    /// Something on the ground the party can take: gold and/or items. Used both for pickups placed in a scene
    /// (give them a SaveableId) and for loot piles monsters drop (spawned by LootManager).
    /// With no renderer of its own it makes a placeholder: a small box, gold-coloured for coin-only piles.
    /// Its collider is a trigger, so it never blocks movement, attacks or line of sight.
    /// A placed pickup can also hold random items of a treasure level (a chest); LootManager rolls them once, and
    /// from then on they are saved like any other contents.
    /// </summary>
    public class WorldPickup : WorldAction
    {
        public override float Range => LootManager.Instance != null ? LootManager.Instance.pickupRange : 3f;
        public override Vector3 UsePoint => transform.position + Vector3.up * 0.15f;
        public override string Prompt => HasUnrolledSlots ? "Search treasure" :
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

        public bool HasUnrolledSlots => !Rolled && treasureLevel > 0 && randomSlots > 0;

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

        private void Start()
        {
            if (GetComponentInChildren<Renderer>() == null) BuildPlaceholder();
            foreach (var c in GetComponentsInChildren<Collider>()) c.isTrigger = true;
        }

        private void BuildPlaceholder()
        {
            bool coinsOnly = Contents.Count == 0 && !HasUnrolledSlots;
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Placeholder";
            box.transform.SetParent(transform, false);
            box.transform.localScale = coinsOnly ? new Vector3(0.3f, 0.12f, 0.3f) : new Vector3(0.45f, 0.3f, 0.35f);
            box.transform.localPosition = new Vector3(0f, box.transform.localScale.y / 2f, 0f);
            box.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var renderer = box.GetComponent<Renderer>();
            var block = new MaterialPropertyBlock();
            var color = coinsOnly ? new Color(0.95f, 0.78f, 0.25f) : new Color(0.55f, 0.38f, 0.2f);
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
            // Bigger trigger than the box, so it is easy to click.
            var col = box.GetComponent<BoxCollider>();
            col.size = new Vector3(1.6f, 2.5f, 1.6f);
        }
    }
}
