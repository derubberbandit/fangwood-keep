using UnityEngine;

namespace Fangwood.Data
{
    public enum ItemType { Misc, Weapon, Armor, Shield, Helm, Boots, Ring, Amulet, Potion, Scroll, Book }

    [CreateAssetMenu(menuName = "Fangwood/Item", fileName = "NewItem")]
    public class ItemDefinition : GameDataAsset
    {
        protected override string IdPrefix => "item";

        public ItemType type = ItemType.Misc;
        [Min(0)] public int value = 1;

        [Header("Inventory grid footprint")]
        [Min(1)] public int width = 1;
        [Min(1)] public int height = 1;

        [Header("Weapon (if type is Weapon)")]
        [Min(0)] public int damageDiceCount = 1;
        [Min(1)] public int damageDiceSides = 4;
        public int damageBonus;
        [Tooltip("Recovery added after attacking with this weapon. Lower is faster.")]
        [Min(0f)] public float recovery = 1.0f;
        public bool isRanged;

        [Header("Armor (if wearable)")]
        public int armorClass;
    }
}
