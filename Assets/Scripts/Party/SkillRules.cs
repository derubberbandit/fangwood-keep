using System;
using Fangwood.Data;

namespace Fangwood.Party
{
    /// <summary>Sum of the passive bonuses a character's skills give right now.</summary>
    public struct SkillBonuses
    {
        public int attack;
        public int damage;
        public int armorClass;
        /// <summary>Fraction of attack recovery removed (0.1 = 10% faster), already capped.</summary>
        public float recoveryReduction;
        public int hitPoints;
        public int spellPoints;
        public int experiencePercent;

        public void Add(SkillTier tier, int rank)
        {
            if (tier == null || rank <= 0) return;
            attack += SkillRules.RankBonus(rank, tier.attackPerRank);
            damage += SkillRules.RankBonus(rank, tier.damagePerRank);
            armorClass += SkillRules.RankBonus(rank, tier.armorClassPerRank);
            recoveryReduction = Math.Min(SkillRules.MaxRecoveryReduction, recoveryReduction + rank * tier.recoveryReductionPerRank);
            hitPoints += SkillRules.RankBonus(rank, tier.hitPointsPerRank);
            spellPoints += SkillRules.RankBonus(rank, tier.spellPointsPerRank);
            experiencePercent += SkillRules.RankBonus(rank, tier.experiencePercentPerRank);
        }
    }

    /// <summary>
    /// Skill rules in one place: mastery thresholds, raise costs, when a skill's bonus applies.
    /// No UnityEngine calls, covered by EditMode tests. Values are prototype tuning.
    /// </summary>
    public static class SkillRules
    {
        public const int SkillPointsPerLevel = 5;
        public const int ExpertRank = 4;
        public const int MasterRank = 7;
        public const int GrandmasterRank = 10;
        public const int MaxRank = 60;
        /// <summary>Skills can never make attack recovery more than this much faster.</summary>
        public const float MaxRecoveryReduction = 0.5f;

        /// <summary>Points to go from currentRank to currentRank + 1.</summary>
        public static int RaiseCost(int currentRank) => Math.Max(1, currentRank + 1);

        /// <summary>The mastery a rank qualifies for, before the class cap.</summary>
        public static SkillMastery MasteryForRank(int rank)
        {
            if (rank <= 0) return SkillMastery.None;
            if (rank >= GrandmasterRank) return SkillMastery.Grandmaster;
            if (rank >= MasterRank) return SkillMastery.Master;
            if (rank >= ExpertRank) return SkillMastery.Expert;
            return SkillMastery.Basic;
        }

        /// <summary>Rank threshold, limited by what the class can reach.</summary>
        public static SkillMastery EffectiveMastery(int rank, SkillMastery classCap)
        {
            var byRank = MasteryForRank(rank);
            if (byRank == SkillMastery.None) return SkillMastery.None;
            var cap = classCap < SkillMastery.Basic ? SkillMastery.Basic : classCap;
            return byRank < cap ? byRank : cap;
        }

        /// <summary>The rank needed to reach a mastery (0 for None).</summary>
        public static int RankFor(SkillMastery mastery)
        {
            switch (mastery)
            {
                case SkillMastery.Basic: return 1;
                case SkillMastery.Expert: return ExpertRank;
                case SkillMastery.Master: return MasterRank;
                case SkillMastery.Grandmaster: return GrandmasterRank;
                default: return 0;
            }
        }

        /// <summary>rank x perRank, rounded down (with a little slack so 10 x 0.1 is 1).</summary>
        public static int RankBonus(int rank, float perRank) =>
            rank <= 0 || perRank == 0f ? 0 : (int)Math.Floor(rank * perRank + 1e-4);

        /// <summary>Whether a skill's passive bonus counts with this equipment.</summary>
        public static bool Applies(SkillDefinition skill, ItemDefinition weapon, ItemDefinition armor, ItemDefinition shield)
        {
            if (skill == null) return false;
            switch (skill.appliesWhen)
            {
                case SkillAppliesWhen.Always: return true;
                case SkillAppliesWhen.WieldingThisWeapon: return weapon != null && weapon.skill == skill;
                case SkillAppliesWhen.WearingThisArmor: return armor != null && armor.skill == skill;
                case SkillAppliesWhen.UsingThisShield: return shield != null && shield.skill == skill;
                case SkillAppliesWhen.Unarmed: return weapon == null;
                case SkillAppliesWhen.Unarmored: return armor == null || armor.skill == null;
                default: return false;
            }
        }

        public static string MasteryName(SkillMastery mastery) =>
            mastery == SkillMastery.None ? "-" : mastery.ToString();
    }
}
