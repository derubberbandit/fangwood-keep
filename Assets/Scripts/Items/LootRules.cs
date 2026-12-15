using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Data;

namespace Fangwood.Items
{
    /// <summary>Gold and items a monster leaves behind.</summary>
    public class LootRoll
    {
        public int gold;
        public readonly List<ItemDefinition> items = new List<ItemDefinition>();
        public bool IsEmpty => gold <= 0 && items.Count == 0;
    }

    /// <summary>Pure loot rules: gold in [min, max], and each loot table entry rolled on its own.</summary>
    public static class LootRules
    {
        public static int RollGold(IRandomSource random, int min, int max)
        {
            if (max <= 0) return 0;
            if (min < 0) min = 0;
            if (min > max) min = max;
            return random.Range(min, max + 1);
        }

        public static List<ItemDefinition> RollItems(IRandomSource random, IEnumerable<LootDrop> table)
        {
            var result = new List<ItemDefinition>();
            if (table == null) return result;
            foreach (var drop in table)
            {
                if (drop == null || drop.item == null || drop.chancePercent <= 0f) continue;
                if (drop.chancePercent >= 100f || random.Value() * 100f < drop.chancePercent)
                    result.Add(drop.item);
            }
            return result;
        }

        public static LootRoll Roll(IRandomSource random, MonsterDefinition monster)
        {
            var roll = new LootRoll();
            if (monster == null) return roll;
            roll.gold = RollGold(random, monster.goldMin, monster.goldMax);
            roll.items.AddRange(RollItems(random, monster.loot));
            return roll;
        }
    }
}
