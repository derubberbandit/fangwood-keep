using System;

namespace Fangwood.Combat
{
    /// <summary>
    /// The numeric rules of combat in one place. Pure functions, no UnityEngine, covered by EditMode tests.
    /// Values are prototype tuning, not final balance.
    /// </summary>
    public static class CombatFormulas
    {
        /// <summary>Every 2 points above 10 is +1, every 2 below is -1 (rounded down).</summary>
        public static int AttributeBonus(int attribute) =>
            (int)Math.Floor((attribute - 10) / 2.0);

        /// <summary>
        /// Divides reaction and recovery times. Speed 10 = 1.0, each bonus point = 15%,
        /// clamped to [0.5, 2.0] so nobody becomes instant or glacial.
        /// </summary>
        public static float SpeedFactor(int speed) =>
            Clamp(1f + AttributeBonus(speed) * 0.15f, 0.5f, 2.0f);

        /// <summary>Party attack rating: 10 + 2 x Accuracy bonus, never below 0.</summary>
        public static int PartyAttackRating(int accuracy) =>
            Math.Max(0, 10 + AttributeBonus(accuracy) * 2);

        /// <summary>Base 1 + armor + shield + temporary bonuses.</summary>
        public static int ArmorClass(int armor, int shield, int temporary = 0) =>
            1 + Math.Max(0, armor) + Math.Max(0, shield) + Math.Max(0, temporary);

        /// <summary>Hit points: base + 2 x Endurance bonus + perLevel x (level - 1), at least 1.</summary>
        public static int MaxHitPoints(int baseHitPoints, int endurance, int perLevel, int level) =>
            Math.Max(1, baseHitPoints + AttributeBonus(endurance) * 2 + perLevel * Math.Max(0, level - 1));

        /// <summary>Spell points: base + 5 x casting attribute bonus + perLevel x (level - 1). 0 if base is 0.</summary>
        public static int MaxSpellPoints(int baseSpellPoints, int castingAttribute, int perLevel, int level)
        {
            if (baseSpellPoints <= 0) return 0;
            return Math.Max(1, baseSpellPoints + AttributeBonus(castingAttribute) * 5 + perLevel * Math.Max(0, level - 1));
        }

        /// <summary>(15 + 2 AR) / (30 + 2 AR + AC). Always strictly between 0 and 1.</summary>
        public static float PartyHitChance(int attackRating, int targetArmorClass)
        {
            float attack = Math.Max(0, attackRating) * 2f;
            return (15f + attack) / (30f + attack + Math.Max(0, targetArmorClass));
        }

        /// <summary>(5 + 2 level) / (10 + 2 level + AC).</summary>
        public static float MonsterHitChance(int monsterLevel, int targetArmorClass)
        {
            float level = Math.Max(0, monsterLevel) * 2f;
            return (5f + level) / (10f + level + Math.Max(0, targetArmorClass));
        }

        public static bool RollHit(IRandomSource random, float hitChance) => random.Value() < hitChance;

        /// <summary>Rolls countDsides + bonus. Result is at least 1 for a real attack.</summary>
        public static int RollDamage(IRandomSource random, int diceCount, int diceSides, int bonus)
        {
            int total = bonus;
            for (int i = 0; i < diceCount; i++)
                total += random.Range(1, Math.Max(1, diceSides) + 1);
            return Math.Max(1, total);
        }

        /// <summary>Damage after resistance: amount x 50 / (50 + resistance). Rounded to nearest; 0 stays 0.</summary>
        public static int ResistedDamage(int amount, int resistance)
        {
            if (amount <= 0) return 0;
            if (resistance <= 0) return amount;
            return (int)Math.Round(amount * 50.0 / (50.0 + resistance), MidpointRounding.AwayFromZero);
        }

        public static float Clamp(float value, float min, float max) =>
            value < min ? min : (value > max ? max : value);
    }
}
