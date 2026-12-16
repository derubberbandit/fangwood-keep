using UnityEngine;
using UnityEngine.Serialization;

namespace Fangwood.Data
{
    /// <summary>Who or what a spell is aimed at.</summary>
    public enum SpellTargeting
    {
        /// <summary>A bolt that flies to the current target and damages it on arrival.</summary>
        Projectile,
        /// <summary>A bolt that bursts on arrival, damaging every monster within the radius.</summary>
        ProjectileBurst,
        /// <summary>Takes effect on the current target at once (needs range and line of sight).</summary>
        Enemy,
        /// <summary>The living party member missing the largest share of their hit points.</summary>
        InjuredAlly,
        /// <summary>The whole party (timed party effects).</summary>
        Party,
    }

    public enum SpellEffect { Damage, Heal, ArmorClass, Light, Weaken }

    /// <summary>
    /// A spell. Power scales with the caster's rank in the school skill:
    /// amount = flatAmount + (baseDice + dicePerRank x rank) d diceSides,
    /// duration = durationBase + durationPerRank x rank, magnitude = magnitudeBase + magnitudePerRank x rank.
    /// Casting needs the school skill at requiredMastery or better and spellPointCost SP, and costs recovery
    /// like an attack.
    /// </summary>
    [CreateAssetMenu(menuName = "Fangwood/Spell", fileName = "NewSpell")]
    public class SpellDefinition : GameDataAsset
    {
        protected override string IdPrefix => "spell";

        [Header("Requirements and cost")]
        [Tooltip("The magic skill this spell belongs to.")]
        public SkillDefinition school;
        public SkillMastery requiredMastery = SkillMastery.Basic;
        [FormerlySerializedAs("manaCost")]
        [Min(0)] public int spellPointCost = 2;
        [Tooltip("Recovery after casting, before the Speed factor (lower is faster).")]
        [Min(0.05f)] public float recovery = 1.5f;

        [Header("Targeting")]
        public SpellTargeting targeting = SpellTargeting.Projectile;
        public SpellEffect effect = SpellEffect.Damage;
        [Min(0f)] public float range = 20f;
        [Tooltip("Projectile speed in metres per second.")]
        [Min(0.1f)] public float projectileSpeed = 14f;
        [Tooltip("Burst radius for ProjectileBurst.")]
        [Min(0f)] public float radius = 4f;

        [Header("Amount (damage or healing)")]
        [FormerlySerializedAs("damageDiceCount")]
        [Min(0)] public int baseDice;
        [Min(0)] public int dicePerRank = 1;
        [FormerlySerializedAs("damageDiceSides")]
        [Min(1)] public int diceSides = 4;
        public int flatAmount;
        [Tooltip("Damage spells: the kind of damage, which monster resistances reduce.")]
        public DamageType damageType = DamageType.Physical;

        [Header("Timed effects")]
        [Min(0f)] public float durationBase;
        [Min(0f)] public float durationPerRank;
        [Tooltip("Armor Class bonus, light intensity, ...")]
        public float magnitudeBase;
        public float magnitudePerRank;
        [Tooltip("Weaken: the target's damage is multiplied by this.")]
        [Range(0f, 1f)] public float damageMultiplier = 0.5f;

        [Header("Presentation")]
        public Color color = new Color(1f, 0.5f, 0.15f);
    }
}
