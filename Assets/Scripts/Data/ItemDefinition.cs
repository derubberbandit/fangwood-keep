using UnityEngine;

namespace Fangwood.Data
{
    public enum ItemType { Misc, Weapon, Armor, Shield, Helm, Boots, Ring, Amulet, Potion, Scroll, Book }

    /// <summary>Equipment slots on a character. Helms, boots, rings and amulets can get slots later.</summary>
    public enum EquipSlot { None, Weapon, Armor, Shield }

    /// <summary>One line of a monster's loot table: an item and its independent chance to drop.</summary>
    [System.Serializable]
    public class LootDrop
    {
        public ItemDefinition item;
        [Range(0f, 100f)] public float chancePercent = 25f;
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

        [Header("Weapon (if type is Weapon)")]
        [Min(0)] public int damageDiceCount = 1;
        [Min(1)] public int damageDiceSides = 4;
        public int damageBonus;
        [Tooltip("Multiplies the wielder's base recovery after attacking. Lower is faster (0.8 = dagger, 1.1 = mace).")]
        [Min(0.05f)] public float recoveryMultiplier = 1.0f;
        public bool isRanged;

        [Header("Armor / shield (if wearable)")]
        [Min(0)] public int armorClass;

        [Header("Consumable (if type is Potion)")]
        [Tooltip("Hit points restored when drunk.")]
        [Min(0)] public int restoreHitPoints;
        [Tooltip("Spell points restored when drunk.")]
        [Min(0)] public int restoreSpellPoints;

        public bool IsWeapon => type == ItemType.Weapon;
        public bool IsArmor => type == ItemType.Armor;
        public bool IsShield => type == ItemType.Shield;
        public bool IsConsumable => type == ItemType.Potion;

        /// <summary>The paperdoll slot this item goes in, or None if it can't be equipped (yet).</summary>
        public EquipSlot Slot =>
            type == ItemType.Weapon ? EquipSlot.Weapon :
            type == ItemType.Armor ? EquipSlot.Armor :
            type == ItemType.Shield ? EquipSlot.Shield : EquipSlot.None;

        public bool IsEquippable => Slot != EquipSlot.None;
    }
}
