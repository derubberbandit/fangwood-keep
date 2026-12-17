using System;
using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Data;
using Fangwood.Save;

namespace Fangwood.Items
{
    /// <summary>Gold and items a monster leaves behind.</summary>
    public class LootRoll
    {
        public int gold;
        public readonly List<ItemInstance> items = new List<ItemInstance>();
        public bool IsEmpty => gold <= 0 && items.Count == 0;
    }

    /// <summary>
    /// Pure loot rules: gold in [min, max], each loot table entry rolled on its own, and random items by treasure
    /// level (base tier, enchantments, identification). See docs/EQUIPMENT_TIERS.md section 4.
    /// </summary>
    public static class LootRules
    {
        /// <summary>Chance a random chest slot holds gold instead of an item.</summary>
        public const float ChestGoldChance = 0.25f;

        public static int RollGold(IRandomSource random, int min, int max)
        {
            if (max <= 0) return 0;
            if (min < 0) min = 0;
            if (min > max) min = max;
            return random.Range(min, max + 1);
        }

        private static bool Passes(IRandomSource random, LootDrop drop) =>
            drop.chancePercent >= 100f || random.Value() * 100f < drop.chancePercent;

        /// <summary>The fixed-item entries that drop (random-item entries are skipped).</summary>
        public static List<ItemDefinition> RollItems(IRandomSource random, IEnumerable<LootDrop> table)
        {
            var result = new List<ItemDefinition>();
            if (table == null) return result;
            foreach (var drop in table)
            {
                if (drop == null || drop.item == null || drop.chancePercent <= 0f) continue;
                if (Passes(random, drop)) result.Add(drop.item);
            }
            return result;
        }

        /// <summary>A monster's drop. Random-item entries need the database (they are skipped without one).</summary>
        public static LootRoll Roll(IRandomSource random, MonsterDefinition monster, GameDatabase database = null, WorldState world = null)
        {
            var roll = new LootRoll();
            if (monster == null) return roll;
            roll.gold = RollGold(random, monster.goldMin, monster.goldMax);
            if (monster.loot == null) return roll;
            foreach (var drop in monster.loot)
            {
                if (drop == null || drop.chancePercent <= 0f || (drop.item == null && !drop.IsRandom)) continue;
                if (!Passes(random, drop)) continue;
                if (drop.item != null)
                {
                    if (drop.item.IsUnique)
                    {
                        if (world == null || world.Has(Flag(drop.item))) continue;
                        world.SetBool(Flag(drop.item), true);
                    }
                    roll.items.Add(new ItemInstance(drop.item));
                    continue;
                }
                int level = drop.randomTreasureLevel < 0 ? monster.treasureLevel : drop.randomTreasureLevel;
                var item = RollRandomItem(random, database, level, drop.randomCategory, world);
                if (item != null) roll.items.Add(item);
            }
            return roll;
        }

        /// <summary>One random chest slot: gold (from the treasure level's range) or a random item.</summary>
        public static ItemInstance RollChestSlot(IRandomSource random, GameDatabase database, int treasureLevel, out int gold, WorldState world = null)
        {
            gold = 0;
            var settings = database != null && database.treasure != null ? database.treasure : new TreasureSettings();
            if (random.Value() < ChestGoldChance)
            {
                var row = settings.Row(treasureLevel);
                gold = RollGold(random, row.goldMin, row.goldMax);
                return null;
            }
            return RollRandomItem(random, database, treasureLevel, LootCategory.Any, world);
        }

        /// <summary>
        /// A random item of a treasure level: category, then base tier by the level's weights, then a base item of
        /// that tier, then enchantments. Enchanted or high-tier items come unidentified. Null if nothing fits.
        /// </summary>
        public static ItemInstance RollRandomItem(IRandomSource random, GameDatabase database, int treasureLevel, LootCategory category, WorldState world = null)
        {
            if (database == null || database.items == null) return null;
            treasureLevel = Math.Max(1, Math.Min(6, treasureLevel));
            var settings = database.treasure ?? new TreasureSettings();
            var row = settings.Row(treasureLevel);

            // Reserve the item at generation, even when saving an unopened chest.
            if (world != null && treasureLevel >= 5)
            {
                float chance = treasureLevel == 5 ? settings.uniqueChanceTL5 : settings.uniqueChanceTL6;
                var pool = database.items.FindAll(i => i != null && i.IsUnique && i.randomUnique &&
                    (category == LootCategory.Any || i.Category == category) && !world.Has(Flag(i)));
                if (pool.Count > 0 && (chance >= 1f || random.Value() < chance))
                {
                    var unique = pool[random.Range(0, pool.Count)];
                    world.SetBool(Flag(unique), true);
                    return new ItemInstance(unique) { TreasureLevel = treasureLevel };
                }
            }

            if (category == LootCategory.Any) category = PickCategory(random, database, settings);
            var candidates = database.items.FindAll(i => i != null && !i.IsUnique && i.baseTier > 0 && i.Category == category);
            if (candidates.Count == 0) return null;

            var definition = PickBase(random, candidates, row);
            var item = new ItemInstance(definition) { TreasureLevel = treasureLevel };
            Enchant(random, database, item, row, treasureLevel);
            bool hasEnchantments = false;
            foreach (var _ in item.AllEnchantments) { hasEnchantments = true; break; }
            item.Identified = !hasEnchantments && definition.baseTier < settings.unidentifiedFromTier;
            return item;
        }

        private static string Flag(ItemDefinition item) => "artifact.found." + item.Id;

        private static LootCategory PickCategory(IRandomSource random, GameDatabase database, TreasureSettings settings)
        {
            var options = new List<LootCategory>();
            foreach (var c in new[] { LootCategory.Weapon, LootCategory.Armor, LootCategory.Jewelry, LootCategory.Consumable })
                if (settings.CategoryWeight(c) > 0 && database.items.Exists(i => i != null && !i.IsUnique && i.baseTier > 0 && i.Category == c))
                    options.Add(c);
            return options.Count == 0 ? LootCategory.Weapon : PickWeighted(random, options, settings.CategoryWeight);
        }

        private static ItemDefinition PickBase(IRandomSource random, List<ItemDefinition> candidates, TreasureLevelRow row)
        {
            // Weight each tier that has items; fall back to any candidate if the level allows none of them.
            var tiers = new List<int>();
            foreach (var c in candidates) if (!tiers.Contains(c.baseTier)) tiers.Add(c.baseTier);
            tiers.Sort();
            int Weight(int tier) => row.tierWeights != null && tier - 1 < row.tierWeights.Length ? Math.Max(0, row.tierWeights[tier - 1]) : 0;
            var allowed = tiers.FindAll(t => Weight(t) > 0);
            var pool = candidates;
            if (allowed.Count > 0)
            {
                int tier = PickWeighted(random, allowed, Weight);
                pool = candidates.FindAll(c => c.baseTier == tier);
            }
            return pool[random.Range(0, pool.Count)];
        }

        /// <summary>Rolls enchantments onto an item by the treasure level row (jewelry is always enchanted).</summary>
        public static void Enchant(IRandomSource random, GameDatabase database, ItemInstance item, TreasureLevelRow row, int treasureLevel)
        {
            var definition = item.Definition;
            if (!definition.enchantable || definition.EnchantTarget == EnchantTarget.None) return;
            if (!definition.IsJewelry && !(random.Value() < row.enchantChance)) return;

            bool special = treasureLevel >= 3 && random.Value() < row.specialChance;
            var first = PickEnchantment(random, database, definition.EnchantTarget, treasureLevel, special, null);
            if (first == null && special) first = PickEnchantment(random, database, definition.EnchantTarget, treasureLevel, false, null);
            if (first == null) return;
            item.Enchantments.Add(new EnchantmentRoll(first, Magnitude(random, first, row, treasureLevel)));

            if (random.Value() < row.secondEnchantChance)
            {
                var second = PickEnchantment(random, database, definition.EnchantTarget, treasureLevel, false, first);
                if (second != null) item.Enchantments.Add(new EnchantmentRoll(second, Magnitude(random, second, row, treasureLevel)));
            }
        }

        public static int Magnitude(IRandomSource random, EnchantmentDefinition enchantment, TreasureLevelRow row, int treasureLevel)
        {
            if (enchantment.IsSpecial) return enchantment.BandValue(treasureLevel);
            int min = Math.Max(1, row.magnitudeMin);
            int max = Math.Max(min, row.magnitudeMax);
            return enchantment.Scaled(random.Range(min, max + 1));
        }

        private static EnchantmentDefinition PickEnchantment(IRandomSource random, GameDatabase database, EnchantTarget target,
            int treasureLevel, bool special, EnchantmentDefinition exclude)
        {
            if (database.enchantments == null) return null;
            var options = database.enchantments.FindAll(e =>
                e != null && e != exclude && e.IsSpecial == special && e.weight > 0 && (e.allowedOn & target) != 0 &&
                e.minTreasureLevel <= treasureLevel);
            return options.Count == 0 ? null : PickWeighted(random, options, e => e.weight);
        }

        private static T PickWeighted<T>(IRandomSource random, List<T> options, Func<T, int> weight)
        {
            int total = 0;
            foreach (var o in options) total += Math.Max(0, weight(o));
            if (total <= 0) return options[0];
            float roll = random.Value() * total;
            foreach (var o in options)
            {
                roll -= Math.Max(0, weight(o));
                if (roll < 0f) return o;
            }
            return options[options.Count - 1];
        }
    }
}
