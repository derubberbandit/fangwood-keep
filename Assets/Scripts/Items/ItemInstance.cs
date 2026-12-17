using System.Collections.Generic;
using Fangwood.Data;
using Fangwood.Save;
using UnityEngine;

namespace Fangwood.Items
{
    /// <summary>
    /// One real item: what it is (its definition), what was rolled on it, its condition, and (when it sits in a
    /// backpack) its top-left grid cell. Names, values and bonuses are worked out from this by ItemRules and are
    /// never stored, so re-tuning content changes them; the rolled enchantments themselves are kept as rolled.
    /// </summary>
    public class ItemInstance
    {
        public ItemDefinition Definition { get; }
        public int X { get; internal set; }
        public int Y { get; internal set; }

        /// <summary>False until someone with enough Appraisal looks at it. Unidentified gear works with base stats only.</summary>
        public bool Identified { get; set; } = true;
        /// <summary>A broken item gives nothing (no AC, no damage, no enchantments) until repaired.</summary>
        public bool Broken { get; set; }
        /// <summary>Treasure level the item was rolled at (0 = not rolled: starting gear, placed items).</summary>
        public int TreasureLevel { get; set; }

        /// <summary>Enchantments rolled on this copy. The definition's fixed enchantments come on top.</summary>
        public List<EnchantmentRoll> Enchantments { get; } = new List<EnchantmentRoll>();

        public ItemInstance(ItemDefinition definition) { Definition = definition; Identified = definition == null || !definition.IsUnique; }

        public int Width => Definition != null ? System.Math.Max(1, Definition.width) : 1;
        public int Height => Definition != null ? System.Math.Max(1, Definition.height) : 1;

        public bool Covers(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Height;

        /// <summary>Fixed (definition) enchantments, then rolled ones.</summary>
        public IEnumerable<EnchantmentRoll> AllEnchantments
        {
            get
            {
                if (Definition != null && Definition.fixedEnchantments != null)
                    foreach (var e in Definition.fixedEnchantments)
                        if (e != null && e.enchantment != null) yield return e;
                foreach (var e in Enchantments)
                    if (e != null && e.enchantment != null) yield return e;
            }
        }

        public bool HasEnchantment(EnchantEffect effect)
        {
            foreach (var e in AllEnchantments)
                if (e.enchantment.effect == effect) return true;
            return false;
        }

        /// <summary>Display name: "Emberbrand Felling Axe of the Oakheart", or "Axe (unidentified)".</summary>
        public string Name => ItemRules.Name(this);

        // ---------------------------------------------------------------- save

        public T ToSave<T>() where T : ItemSave, new()
        {
            var save = new T
            {
                id = Definition != null ? Definition.Id : null,
                identified = Identified,
                broken = Broken,
                treasureLevel = TreasureLevel,
            };
            foreach (var e in Enchantments)
                if (e != null && e.enchantment != null)
                    save.enchantments.Add(new EnchantmentSave { id = e.enchantment.Id, magnitude = e.magnitude });
            return save;
        }

        /// <summary>Rebuilds an item from a save. Null (with a warning) if its definition is unknown.</summary>
        public static ItemInstance FromSave(ItemSave save, GameDatabase database)
        {
            if (save == null || database == null) return null;
            var definition = database.Get<ItemDefinition>(save.id);
            if (definition == null)
            {
                if (!string.IsNullOrEmpty(save.id)) Debug.LogWarning($"Save references unknown item id '{save.id}'; it is skipped.");
                return null;
            }
            var item = new ItemInstance(definition)
            {
                Identified = save.identified,
                Broken = save.broken,
                TreasureLevel = save.treasureLevel,
            };
            if (save.enchantments != null)
                foreach (var e in save.enchantments)
                {
                    if (e == null) continue;
                    var enchantment = database.Get<EnchantmentDefinition>(e.id);
                    if (enchantment != null) item.Enchantments.Add(new EnchantmentRoll(enchantment, e.magnitude));
                    else Debug.LogWarning($"Save references unknown enchantment id '{e.id}' on '{save.id}'; it is dropped.");
                }
            return item;
        }
    }
}
