using System.Collections.Generic;
using UnityEngine;

namespace Fangwood.Data
{
    // Values are serialized by number in assets: only ever append.
    public enum UniqueKind { Ordinary, Artifact, Relic }
    public enum ItemType { Misc, Weapon, Armor, Shield, Helm, Boots, Ring, Amulet, Potion, Scroll, Book, Cloak, Gloves }

    /// <summary>Equipment slots on a character.</summary>
    public enum EquipSlot { None, MainHand, OffHand, Ranged, Armor, Helm, Cloak, Boots, Amulet, Ring1, Ring2, Gloves }

    /// <summary>What a random loot entry may produce.</summary>
    public enum LootCategory { Any, Weapon, Armor, Jewelry, Consumable }

    /// <summary>
    /// One line of a monster's loot table, rolled on its own. Either a fixed item, or (item empty and
    /// randomTreasureLevel set) one random item of that treasure level.
    /// </summary>
    [System.Serializable]
    public class LootDrop
    {
        public ItemDefinition item;
        [Range(0f, 100f)] public float chancePercent = 25f;
        [Tooltip("Only when Item is empty. 1-6 = a random item of that treasure level. -1 = the monster's treasure level. 0 = nothing.")]
        [Range(-1, 6)] public int randomTreasureLevel;
        [Tooltip("For random drops: what kind of item.")]
        public LootCategory randomCategory = LootCategory.Any;

        public bool IsRandom => item == null && randomTreasureLevel != 0;
    }

    [CreateAssetMenu(menuName = "Fangwood/Item", fileName = "NewItem")]
    public class ItemDefinition : GameDataAsset
    {
        protected override string IdPrefix => "item";

        public ItemType type = ItemType.Misc;
        [Min(0)] public int value = 1;

        [Header("Inventory grid footprint")]
        [Min(1)] public int width = 1;
        [Min(1)] public int height = 1;

        [Tooltip("Weapon, armor or shield skill used with this item (e.g. Sword, Plate). Empty = no skill bonus.")]
        public SkillDefinition skill;

        [Header("Tier (random loot)")]
        [Tooltip("Base tier 1-5 for random loot. 0 = never chosen at random (quest items, named loot).")]
        [Range(0, 5)] public int baseTier;
        [Tooltip("Can carry random enchantments when rolled as loot.")]
        public bool enchantable = true;
        public UniqueKind uniqueKind;
        public bool randomUnique;
        [Min(0)] public int luckPenalty;
        public bool blocksHealingPotions;
        public bool IsUnique => uniqueKind != UniqueKind.Ordinary;
        [Tooltip("Enchantments every copy of this item has (named items, later artifacts).")]
        public List<EnchantmentRoll> fixedEnchantments = new List<EnchantmentRoll>();

        [Header("Weapon (if type is Weapon)")]
        [Min(0)] public int damageDiceCount = 1;
        [Min(1)] public int damageDiceSides = 4;
        public int damageBonus;
        [Tooltip("Multiplies the wielder's base recovery after attacking. Lower is faster (0.8 = dagger, 1.1 = mace).")]
        [Min(0.05f)] public float recoveryMultiplier = 1.0f;
        [Tooltip("Goes in the ranged slot (bows, firearms).")]
        public bool isRanged;
        [Tooltip("Needs both hands: nothing can be held in the off hand.")]
        public bool twoHanded;
        [Tooltip("May be wielded in the off hand as a second weapon (daggers, one-handed swords).")]
        public bool offHandAllowed;

        [Header("Armor / shield / accessory (if wearable)")]
        [Min(0)] public int armorClass;
        [Tooltip("Spell points the item adds while equipped (staves, robes). Only adds to a real SP pool.")]
        [Min(0)] public int spellPointBonus;

        [Header("Consumable (if type is Potion)")]
        [Tooltip("Hit points restored when drunk.")]
        [Min(0)] public int restoreHitPoints;
        [Tooltip("Spell points restored when drunk.")]
        [Min(0)] public int restoreSpellPoints;

        public bool IsWeapon => type == ItemType.Weapon;
        public bool IsArmor => type == ItemType.Armor;
        public bool IsShield => type == ItemType.Shield;
        public bool IsConsumable => type == ItemType.Potion;
        public bool IsJewelry => type == ItemType.Ring || type == ItemType.Amulet;

        /// <summary>The slot this item normally goes in, or None if it can't be equipped. Rings start with Ring1.</summary>
        public EquipSlot Slot
        {
            get
            {
                switch (type)
                {
                    case ItemType.Weapon: return isRanged ? EquipSlot.Ranged : EquipSlot.MainHand;
                    case ItemType.Armor: return EquipSlot.Armor;
                    case ItemType.Shield: return EquipSlot.OffHand;
                    case ItemType.Helm: return EquipSlot.Helm;
                    case ItemType.Cloak: return EquipSlot.Cloak;
                    case ItemType.Gloves: return EquipSlot.Gloves;
                    case ItemType.Boots: return EquipSlot.Boots;
                    case ItemType.Amulet: return EquipSlot.Amulet;
                    case ItemType.Ring: return EquipSlot.Ring1;
                    default: return EquipSlot.None;
                }
            }
        }

        /// <summary>Can this item go in this slot? Rings fit either ring slot; off-hand weapons also fit the off hand.</summary>
        public bool Fits(EquipSlot slot)
        {
            if (slot == EquipSlot.None) return false;
            if (slot == Slot) return true;
            if (type == ItemType.Ring) return slot == EquipSlot.Ring2;
            return slot == EquipSlot.OffHand && IsWeapon && !isRanged && offHandAllowed && !twoHanded;
        }

        public bool IsEquippable => Slot != EquipSlot.None;

        /// <summary>Which enchantments may roll on this item.</summary>
        public EnchantTarget EnchantTarget
        {
            get
            {
                switch (type)
                {
                    case ItemType.Weapon: return isRanged ? EnchantTarget.RangedWeapon : EnchantTarget.MeleeWeapon;
                    case ItemType.Armor: return EnchantTarget.BodyArmor;
                    case ItemType.Shield: return EnchantTarget.Shield;
                    case ItemType.Helm: return EnchantTarget.Helm;
                    case ItemType.Cloak: return EnchantTarget.Cloak;
                    case ItemType.Gloves: return EnchantTarget.Gloves;
                    case ItemType.Boots: return EnchantTarget.Boots;
                    case ItemType.Ring: return EnchantTarget.Ring;
                    case ItemType.Amulet: return EnchantTarget.Amulet;
                    default: return EnchantTarget.None;
                }
            }
        }

        /// <summary>The random loot category this item belongs to (Any = never rolled at random).</summary>
        public LootCategory Category
        {
            get
            {
                switch (type)
                {
                    case ItemType.Weapon: return LootCategory.Weapon;
                    case ItemType.Armor: case ItemType.Shield: case ItemType.Helm: case ItemType.Cloak: case ItemType.Gloves: case ItemType.Boots:
                        return LootCategory.Armor;
                    case ItemType.Ring: case ItemType.Amulet: return LootCategory.Jewelry;
                    case ItemType.Potion: return LootCategory.Consumable;
                    default: return LootCategory.Any;
                }
            }
        }

        /// <summary>"Sword", "Ring", "Plate armor": the name shown while the item is unidentified.</summary>
        public string GenericName
        {
            get
            {
                if (IsWeapon && skill != null)
                    return twoHanded && skill.DisplayName != "Staff" ? "Great " + skill.DisplayName.ToLowerInvariant() : skill.DisplayName;
                if (IsArmor) return skill != null ? skill.DisplayName + " armor" : "Robe";
                return type.ToString();
            }
        }
    }
}
