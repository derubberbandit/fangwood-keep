using System;
using UnityEngine;

namespace Fangwood.Data
{
    /// <summary>What one treasure level (1-6) rolls. See docs/EQUIPMENT_TIERS.md section 4.</summary>
    [Serializable]
    public class TreasureLevelRow
    {
        [Tooltip("Relative chance of base tier 1, 2, 3, 4, 5.")]
        public int[] tierWeights = new int[5];
        [Tooltip("Chance (0-1) a rolled weapon or armor piece is enchanted. Rings and amulets always are.")]
        [Range(0f, 1f)] public float enchantChance;
        [Tooltip("Standard enchantment magnitude before the enchantment's own scale.")]
        public int magnitudeMin = 1, magnitudeMax = 1;
        [Tooltip("Chance (0-1) an enchanted item gets a special enchantment instead of a standard one.")]
        [Range(0f, 1f)] public float specialChance;
        [Tooltip("Chance (0-1) an enchanted item gets a second (standard) enchantment as well.")]
        [Range(0f, 1f)] public float secondEnchantChance;
        [Tooltip("Gold in a random chest slot.")]
        public int goldMin, goldMax;

        public TreasureLevelRow() { }

        public TreasureLevelRow(int[] tiers, float enchant, int magMin, int magMax, float special, float second, int gMin, int gMax)
        {
            tierWeights = tiers;
            enchantChance = enchant;
            magnitudeMin = magMin;
            magnitudeMax = magMax;
            specialChance = special;
            secondEnchantChance = second;
            goldMin = gMin;
            goldMax = gMax;
        }
    }

    /// <summary>Random loot tuning, kept on the GameDatabase so it can be tuned in the Inspector.</summary>
    [Serializable]
    public class TreasureSettings
    {
        [Range(0, 1)] public float uniqueChanceTL5 = 0.05f;
        [Range(0, 1)] public float uniqueChanceTL6 = 0.10f;

        [Tooltip("Treasure levels 1 to 6, in order.")]
        public TreasureLevelRow[] levels =
        {
            new TreasureLevelRow(new[] { 80, 20, 0, 0, 0 }, 0.00f, 1, 1, 0.00f, 0.00f, 5, 30),
            new TreasureLevelRow(new[] { 40, 50, 10, 0, 0 }, 0.15f, 1, 3, 0.00f, 0.00f, 20, 80),
            new TreasureLevelRow(new[] { 10, 45, 40, 5, 0 }, 0.30f, 3, 6, 0.10f, 0.00f, 60, 200),
            new TreasureLevelRow(new[] { 0, 20, 50, 30, 0 }, 0.40f, 6, 10, 0.20f, 0.00f, 150, 500),
            new TreasureLevelRow(new[] { 0, 0, 30, 50, 20 }, 0.50f, 10, 15, 0.30f, 0.25f, 400, 1200),
            new TreasureLevelRow(new[] { 0, 0, 10, 45, 45 }, 0.60f, 15, 20, 0.40f, 0.25f, 1000, 3000),
        };

        [Header("Random item category weights")]
        public int weaponWeight = 30;
        public int armorWeight = 35;
        public int jewelryWeight = 15;
        public int consumableWeight = 20;

        [Tooltip("Base tiers at or above this drop unidentified even without enchantments.")]
        [Range(1, 6)] public int unidentifiedFromTier = 4;

        /// <summary>The row for a treasure level, clamped to 1-6.</summary>
        public TreasureLevelRow Row(int treasureLevel)
        {
            if (levels == null || levels.Length == 0) return new TreasureLevelRow(new[] { 1, 0, 0, 0, 0 }, 0f, 1, 1, 0f, 0f, 0, 0);
            return levels[Mathf.Clamp(treasureLevel, 1, levels.Length) - 1];
        }

        public int CategoryWeight(LootCategory category)
        {
            switch (category)
            {
                case LootCategory.Weapon: return weaponWeight;
                case LootCategory.Armor: return armorWeight;
                case LootCategory.Jewelry: return jewelryWeight;
                case LootCategory.Consumable: return consumableWeight;
                default: return 0;
            }
        }
    }
}
