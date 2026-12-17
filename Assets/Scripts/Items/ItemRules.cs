using System.Collections.Generic;
using Fangwood.Data;

namespace Fangwood.Items
{
    /// <summary>
    /// Item rules in one place: names, item level, identify/repair difficulty, value, and enchantment text.
    /// No UnityEngine calls, covered by EditMode tests. See docs/EQUIPMENT_TIERS.md.
    /// </summary>
    public static class ItemRules
    {
        /// <summary>The skills (by id) that identify and repair items.</summary>
        public const string AppraisalSkillId = "skill.appraisal";
        public const string RepairSkillId = "skill.repair";

        /// <summary>Skill power for identify and repair: rank x 1 / 2 / 3 at Basic / Expert / Master. Grandmaster always succeeds.</summary>
        public static int SkillPower(int rank, SkillMastery mastery)
        {
            if (rank <= 0) return 0;
            switch (mastery)
            {
                case SkillMastery.Grandmaster: return int.MaxValue;
                case SkillMastery.Master: return rank * 3;
                case SkillMastery.Expert: return rank * 2;
                case SkillMastery.Basic: return rank;
                default: return 0;
            }
        }

        /// <summary>
        /// 1-7: the higher of base tier and the rolled treasure level (if enchanted), +1 with a special enchantment.
        /// </summary>
        public static int ItemLevel(ItemInstance item)
        {
            if (item == null || item.Definition == null) return 1;
            if (item.Definition.IsUnique) return 8;
            int level = System.Math.Max(1, item.Definition.baseTier);
            bool special = false, enchanted = false;
            foreach (var e in item.AllEnchantments)
            {
                enchanted = true;
                if (e.enchantment.IsSpecial) special = true;
            }
            if (enchanted) level = System.Math.Max(level, item.TreasureLevel);
            if (special) level++;
            return level;
        }

        public static int IdentifyDifficulty(ItemInstance item) => 2 * ItemLevel(item);
        public static int RepairDifficulty(ItemInstance item) => 2 * ItemLevel(item);

        public static bool CanIdentify(ItemInstance item, int power) => item != null && power >= IdentifyDifficulty(item);
        public static bool CanRepair(ItemInstance item, int power) => item != null && power >= RepairDifficulty(item);

        public static bool CanBreak(ItemInstance item) =>
            item != null && item.Definition != null && !item.Definition.IsUnique && !item.Broken && !item.HasEnchantment(EnchantEffect.Unbreakable);

        /// <summary>"[special prefix] Base name [standard suffix]"; unidentified items show only their kind.</summary>
        public static string Name(ItemInstance item)
        {
            if (item == null || item.Definition == null) return "nothing";
            var definition = item.Definition;
            if (!item.Identified) return $"{definition.GenericName} (unidentified)";

            string prefix = null, suffix = null;
            foreach (var e in item.Enchantments) // rolled ones only: named items keep their own name
            {
                if (e == null || e.enchantment == null || string.IsNullOrEmpty(e.enchantment.affix)) continue;
                if (e.enchantment.IsSpecial) prefix = prefix ?? e.enchantment.affix;
                else suffix = suffix ?? e.enchantment.affix;
            }
            string name = definition.DisplayName;
            if (prefix != null) name = prefix + " " + name;
            if (suffix != null) name = name + " " + suffix;
            return name;
        }

        /// <summary>
        /// Full identified value: (base + standard magnitude x price per point) x special multipliers.
        /// </summary>
        public static int Value(ItemInstance item)
        {
            if (item == null || item.Definition == null) return 0;
            if (item.Definition.IsUnique) return System.Math.Max(0, item.Definition.value);
            double value = System.Math.Max(0, item.Definition.value);
            double multiplier = 1.0;
            foreach (var e in item.AllEnchantments)
            {
                if (e.enchantment.IsSpecial) multiplier *= System.Math.Max(1f, e.enchantment.priceMultiplier);
                else value += System.Math.Max(0, e.magnitude) * e.enchantment.pricePerPoint;
            }
            return (int)System.Math.Min(int.MaxValue, System.Math.Round(value * multiplier));
        }

        /// <summary>What a merchant would see: a quarter of the base value unidentified, a tenth when broken.</summary>
        public static int KnownValue(ItemInstance item)
        {
            if (item == null || item.Definition == null) return 0;
            int value = item.Identified ? Value(item) : item.Definition.value / 4;
            return item.Broken ? value / 10 : value;
        }

        /// <summary>"+8 Might", "+2d6 fire damage", "can't break".</summary>
        public static string Describe(EnchantmentRoll roll)
        {
            if (roll == null || roll.enchantment == null) return "";
            var e = roll.enchantment;
            int m = roll.magnitude;
            switch (e.effect)
            {
                case EnchantEffect.Attribute: return $"+{m} {e.attribute}";
                case EnchantEffect.AllAttributes: return $"+{m} to all attributes";
                case EnchantEffect.MaxHitPoints: return $"+{m} hit points";
                case EnchantEffect.MaxSpellPoints: return $"+{m} spell points";
                case EnchantEffect.ArmorClass: return $"+{m} Armor Class";
                case EnchantEffect.Resistance: return $"+{m} {e.damageType.ToString().ToLowerInvariant()} resistance";
                case EnchantEffect.AllResistances: return $"+{m} to all resistances";
                case EnchantEffect.SkillRanks: return $"+{m} {(e.skill != null ? e.skill.DisplayName : "skill")}";
                case EnchantEffect.ElementalDamage: return $"+{m}d{e.diceSides} {e.damageType.ToString().ToLowerInvariant()} damage";
                case EnchantEffect.FlatDamage: return $"+{m} damage";
                case EnchantEffect.AttackRating: return $"+{m} attack";
                case EnchantEffect.FasterRecovery: return $"recovery {m}% faster";
                case EnchantEffect.TargetDelay: return $"hits delay the foe by {m / 10f:0.0} s";
                case EnchantEffect.LifeSteal: return $"heals {m}% of damage dealt";
                case EnchantEffect.SpellPointsOnHit: return $"+{m} SP per hit";
                case EnchantEffect.Bane: return $"double damage to {e.monsterFamily.ToString().ToLowerInvariant()}";
                case EnchantEffect.RegenHitPoints: return $"regains {m} HP every 10 s";
                case EnchantEffect.RegenSpellPoints: return $"regains {m} SP every 10 s";
                case EnchantEffect.FasterReaction: return $"reacts {m}% faster";
                case EnchantEffect.Thorns: return $"attackers take {m}d{e.diceSides} damage";
                case EnchantEffect.ExperiencePercent: return $"+{m}% experience";
                case EnchantEffect.Unbreakable: return "can't break";
                default: return e.DisplayName;
            }
        }

        /// <summary>Enchantment lines for the inspect panel ("" when there are none or the item is unidentified).</summary>
        public static List<string> EnchantmentLines(ItemInstance item)
        {
            var lines = new List<string>();
            if (item == null || !item.Identified) return lines;
            foreach (var e in item.AllEnchantments) lines.Add(Describe(e));
            var d = item.Definition;
            if (d.IsUnique) lines.Add($"{d.uniqueKind} • Unbreakable");
            if (d.luckPenalty > 0) lines.Add($"−{d.luckPenalty} Luck");
            if (d.blocksHealingPotions) lines.Add("Potions cannot restore HP");
            return lines;
        }
    }
}
