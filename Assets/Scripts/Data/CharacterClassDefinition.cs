using System.Collections.Generic;
using UnityEngine;

namespace Fangwood.Data
{
    public enum SpellPointAttribute { None, Intellect, Personality }

    [CreateAssetMenu(menuName = "Fangwood/Character Class", fileName = "NewClass")]
    public class CharacterClassDefinition : GameDataAsset
    {
        protected override string IdPrefix => "class";

        [Header("Starting attributes")]
        public CharacterAttributes startingAttributes = new CharacterAttributes();

        [Header("Hit points: base + 2 x Endurance bonus + per-level x (level - 1)")]
        [Min(1)] public int baseHitPoints = 18;
        [Min(0)] public int hitPointsPerLevel = 4;

        [Header("Spell points (None = no magic)")]
        public SpellPointAttribute spellPointAttribute = SpellPointAttribute.None;
        [Min(0)] public int baseSpellPoints;
        [Min(0)] public int spellPointsPerLevel;

        [Header("Timing (lower is faster; divided by the Speed factor)")]
        [Min(0.05f)] public float reactionTime = 1.0f;
        [Min(0.05f)] public float baseRecovery = 1.5f;

        [Header("Monster targeting")]
        [Tooltip("Relative chance of being picked by an attacking monster. 100 = normal, higher draws more attacks (a protector).")]
        [Min(1)] public int targetWeight = 100;

        [Header("Starting equipment")]
        public ItemDefinition startingWeapon;
        public ItemDefinition startingArmor;
        public ItemDefinition startingShield;
        [Tooltip("Bow, crossbow or firearm in the ranged slot. The class needs the item's skill to shoot it.")]
        public ItemDefinition startingRangedWeapon;

        [Header("Starting kit")]
        public List<ItemDefinition> startingItems = new List<ItemDefinition>();
        public List<SpellDefinition> startingSpells = new List<SpellDefinition>();

        [Header("Skills this class can learn")]
        [Tooltip("Skills not listed here can't be learned by the class. Starting Rank > 0 means a new character knows it.")]
        public List<ClassSkillAccess> skills = new List<ClassSkillAccess>();

        public ClassSkillAccess AccessFor(SkillDefinition skill)
        {
            if (skill == null || skills == null) return null;
            foreach (var access in skills)
                if (access != null && access.skill == skill) return access;
            return null;
        }

        public bool CanLearn(SkillDefinition skill)
        {
            var access = AccessFor(skill);
            return access != null && access.maxMastery >= SkillMastery.Basic;
        }

        /// <summary>
        /// The best mastery this class can reach in a skill. A skill the class has no entry for (learned some
        /// other way) stays at Basic.
        /// </summary>
        public SkillMastery MaxMasteryFor(SkillDefinition skill)
        {
            var access = AccessFor(skill);
            return access != null ? access.maxMastery : SkillMastery.Basic;
        }
    }

    [System.Serializable]
    public class ClassSkillAccess
    {
        public SkillDefinition skill;
        public SkillMastery maxMastery = SkillMastery.Expert;
        [Min(0)] public int startingRank;
    }
}
