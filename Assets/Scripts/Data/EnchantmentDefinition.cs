using System;
using UnityEngine;

namespace Fangwood.Data
{
    public enum EnchantmentKind
    {
        /// <summary>A stat bonus rolled from the treasure level, shown as a suffix ("of the Oakheart").</summary>
        Standard,
        /// <summary>A named effect, fixed per treasure level band, shown as a prefix ("Emberbrand").</summary>
        Special,
    }

    public enum AttributeKind { Might, Intellect, Personality, Endurance, Accuracy, Speed, Luck }

    /// <summary>What an enchantment does. The meaning of the rolled magnitude is given per value.</summary>
    public enum EnchantEffect
    {
        Attribute,          // +magnitude to one attribute
        AllAttributes,      // +magnitude to all seven attributes
        MaxHitPoints,       // +magnitude max HP
        MaxSpellPoints,     // +magnitude max SP (only adds to a real SP pool)
        ArmorClass,         // +magnitude AC
        Resistance,         // +magnitude resistance to damageType
        AllResistances,     // +magnitude to every non-physical resistance
        SkillRanks,         // +magnitude ranks in skill (never raises mastery)
        ElementalDamage,    // weapon: +magnitude d diceSides damage of damageType per hit
        FlatDamage,         // weapon: +magnitude damage per hit
        AttackRating,       // +magnitude attack rating
        FasterRecovery,     // weapon: attack recovery magnitude % faster
        TargetDelay,        // weapon: on hit the target's next action comes magnitude tenths of a second later
        LifeSteal,          // weapon: heals magnitude % of damage dealt
        SpellPointsOnHit,   // weapon: +magnitude SP per hit
        Bane,               // weapon: double weapon damage against monsterFamily
        RegenHitPoints,     // +magnitude HP every 10 s of game time
        RegenSpellPoints,   // +magnitude SP every 10 s of game time
        FasterReaction,     // turn-based reaction time magnitude % faster
        Thorns,             // melee attackers who hit take magnitude d diceSides damage
        ExperiencePercent,  // +magnitude % experience
        Unbreakable,        // the item can't break
    }

    /// <summary>Which kinds of item an enchantment may appear on.</summary>
    [Flags]
    public enum EnchantTarget
    {
        None = 0,
        MeleeWeapon = 1 << 0,
        RangedWeapon = 1 << 1,
        BodyArmor = 1 << 2,
        Shield = 1 << 3,
        Helm = 1 << 4,
        Cloak = 1 << 5,
        Boots = 1 << 6,
        Ring = 1 << 7,
        Amulet = 1 << 8,
        Gloves = 1 << 9,

        Weapons = MeleeWeapon | RangedWeapon,
        Wearables = BodyArmor | Shield | Helm | Cloak | Gloves | Boots,
        Jewelry = Ring | Amulet,
        Accessories = Helm | Cloak | Gloves | Boots | Ring | Amulet,
        Any = Weapons | Wearables | Jewelry,
    }

    /// <summary>One enchantment on one item, with its rolled (or authored) magnitude.</summary>
    [Serializable]
    public class EnchantmentRoll
    {
        public EnchantmentDefinition enchantment;
        public int magnitude;

        public EnchantmentRoll() { }
        public EnchantmentRoll(EnchantmentDefinition enchantment, int magnitude)
        {
            this.enchantment = enchantment;
            this.magnitude = magnitude;
        }
    }

    /// <summary>
    /// A random enchantment. Standard ones take the treasure level's magnitude roll times <see cref="scale"/>
    /// (rounded up); special ones use <see cref="bandValues"/> for treasure levels 1-4, 5 and 6.
    /// See docs/EQUIPMENT_TIERS.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Fangwood/Enchantment", fileName = "NewEnchantment")]
    public class EnchantmentDefinition : GameDataAsset
    {
        protected override string IdPrefix => "ench";

        public EnchantmentKind kind = EnchantmentKind.Standard;
        [Tooltip("Suffix for standard enchantments (\"of the Oakheart\"), prefix for special ones (\"Emberbrand\").")]
        public string affix;
        public EnchantEffect effect = EnchantEffect.Attribute;

        [Header("Effect parameters (only the ones the effect uses)")]
        public AttributeKind attribute;
        public DamageType damageType = DamageType.Fire;
        public SkillDefinition skill;
        public MonsterFamily monsterFamily;
        [Min(1)] public int diceSides = 6;

        [Header("Magnitude")]
        [Tooltip("Standard: the treasure level roll is multiplied by this and rounded up.")]
        [Min(0.01f)] public float scale = 1f;
        [Tooltip("Special: magnitude at treasure level 1-4, 5 and 6.")]
        public int[] bandValues = { 1, 2, 3 };

        [Header("Rolling")]
        public EnchantTarget allowedOn = EnchantTarget.Any;
        [Range(1, 6)] public int minTreasureLevel = 2;
        [Min(0)] public int weight = 10;

        [Header("Price")]
        [Tooltip("Standard: gold added per point of magnitude.")]
        [Min(0)] public int pricePerPoint = 25;
        [Tooltip("Special: the item's value is multiplied by this.")]
        [Min(1f)] public float priceMultiplier = 1.5f;

        public bool IsSpecial => kind == EnchantmentKind.Special;

        /// <summary>Magnitude of a special enchantment at a treasure level.</summary>
        public int BandValue(int treasureLevel)
        {
            if (bandValues == null || bandValues.Length == 0) return 1;
            int band = treasureLevel >= 6 ? 2 : treasureLevel == 5 ? 1 : 0;
            return bandValues[Mathf.Min(band, bandValues.Length - 1)];
        }

        /// <summary>Standard magnitude for a raw treasure level roll.</summary>
        public int Scaled(int raw) => Mathf.Max(1, Mathf.CeilToInt(raw * scale - 1e-4f));
    }
}
