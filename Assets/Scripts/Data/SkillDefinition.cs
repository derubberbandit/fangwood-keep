using System;
using UnityEngine;

namespace Fangwood.Data
{
    public enum SkillCategory { Weapon, Armor, Magic, Misc }

    /// <summary>Mastery tiers. Order matters: higher value = better.</summary>
    public enum SkillMastery { None, Basic, Expert, Master, Grandmaster }

    /// <summary>When a skill's passive bonuses count.</summary>
    public enum SkillAppliesWhen
    {
        /// <summary>No passive bonus (magic schools, utility skills). Other systems read the rank directly.</summary>
        Never,
        Always,
        /// <summary>The equipped weapon uses this skill.</summary>
        WieldingThisWeapon,
        /// <summary>The equipped body armor uses this skill.</summary>
        WearingThisArmor,
        /// <summary>The equipped shield uses this skill.</summary>
        UsingThisShield,
        /// <summary>No weapon equipped.</summary>
        Unarmed,
        /// <summary>No body armor, or armor that has no armor skill (robes).</summary>
        Unarmored,
    }

    /// <summary>
    /// What one point of skill rank gives at one mastery tier. The bonus is rank x value, rounded down,
    /// using the values of the character's current tier only (tiers are not added together).
    /// </summary>
    [Serializable]
    public class SkillTier
    {
        public float attackPerRank;
        public float damagePerRank;
        public float armorClassPerRank;
        [Tooltip("Fraction of attack recovery removed per rank (0.02 = 2% faster per rank). Total is capped.")]
        [Range(0f, 0.1f)] public float recoveryReductionPerRank;
        public float hitPointsPerRank;
        public float spellPointsPerRank;
        [Tooltip("Percent extra experience per rank.")]
        public float experiencePercentPerRank;
        [TextArea(1, 3)] public string summary;

        public SkillTier() { }

        public SkillTier(string summary, float attack = 0, float damage = 0, float armorClass = 0, float recovery = 0,
            float hitPoints = 0, float spellPoints = 0, float experience = 0)
        {
            this.summary = summary;
            attackPerRank = attack;
            damagePerRank = damage;
            armorClassPerRank = armorClass;
            recoveryReductionPerRank = recovery;
            hitPointsPerRank = hitPoints;
            spellPointsPerRank = spellPoints;
            experiencePercentPerRank = experience;
        }
    }

    /// <summary>
    /// A skill such as Sword, Plate, Fire Magic or Meditation. Static data only; a character's rank lives in
    /// Party.CharacterSkills. Weapons and armor name the skill they use (ItemDefinition.skill), spells name their
    /// school (SpellDefinition.school).
    /// </summary>
    [CreateAssetMenu(menuName = "Fangwood/Skill", fileName = "NewSkill")]
    public class SkillDefinition : GameDataAsset
    {
        protected override string IdPrefix => "skill";

        public SkillCategory category = SkillCategory.Misc;
        public SkillAppliesWhen appliesWhen = SkillAppliesWhen.Never;

        [Header("Per-rank bonuses at each mastery")]
        public SkillTier basic = new SkillTier();
        public SkillTier expert = new SkillTier();
        public SkillTier master = new SkillTier();
        public SkillTier grandmaster = new SkillTier();

        public SkillTier TierFor(SkillMastery mastery)
        {
            switch (mastery)
            {
                case SkillMastery.Basic: return basic;
                case SkillMastery.Expert: return expert;
                case SkillMastery.Master: return master;
                case SkillMastery.Grandmaster: return grandmaster;
                default: return null;
            }
        }
    }
}
