using System.Collections.Generic;
using Fangwood.Data;
using Fangwood.Items;

namespace Fangwood.Party
{
    /// <summary>An extra damage roll a weapon adds to each hit (Emberbrand and friends).</summary>
    public struct DamageRider
    {
        public DamageType type;
        public int dice;
        public int sides;
    }

    /// <summary>
    /// Weapon-only enchantment effects (riders, banes, flat damage, ...) for one way of attacking. Melee hits use
    /// what the hands hold, shots use what the ranged slot holds; the two never mix.
    /// </summary>
    public class WeaponEffects
    {
        public readonly List<DamageRider> riders = new List<DamageRider>();
        public readonly List<MonsterFamily> banes = new List<MonsterFamily>();
        public int damage;
        /// <summary>Fraction of attack recovery removed (0.2 = 20% faster). The best item counts, they don't stack.</summary>
        public float recoveryReduction;
        /// <summary>Seconds a hit pushes the target's next action back. The best item counts.</summary>
        public float targetDelay;
        public int lifeStealPercent;
        public int spellPointsOnHit;

        public bool IsBaneTo(MonsterFamily family) => family != MonsterFamily.None && banes.Contains(family);
    }

    /// <summary>
    /// Everything a character's equipment adds right now. Broken items add nothing; unidentified items add their
    /// base stats (armor class, spell point bonus) but none of their enchantments. Weapon-only effects (damage
    /// riders, life steal, ...) go to <see cref="Melee"/> from the hands and to <see cref="Ranged"/> from the
    /// ranged slot. Plain C#, built by <see cref="Compute"/>.
    /// </summary>
    public class EquipmentBonuses
    {
        public static readonly EquipmentBonuses None = new EquipmentBonuses();

        /// <summary>Indexed by AttributeKind.</summary>
        public readonly int[] attributes = new int[7];
        public int hitPoints;
        public int spellPoints;
        public int armorClass;
        public int attack;
        public int experiencePercent;
        /// <summary>Fraction of turn-based reaction time removed. The best item counts.</summary>
        public float reactionReduction;
        public readonly Resistances resistances = new Resistances();
        public readonly Dictionary<SkillDefinition, int> skillRanks = new Dictionary<SkillDefinition, int>();
        /// <summary>Weapon effects of the melee weapons in the hands.</summary>
        public readonly WeaponEffects Melee = new WeaponEffects();
        /// <summary>Weapon effects of the bow or firearm in the ranged slot.</summary>
        public readonly WeaponEffects Ranged = new WeaponEffects();
        public int regenHitPoints;
        public int regenSpellPoints;
        public int thornsDice;
        public int thornsSides = 4;

        public bool blocksHealingPotions;
        public int Attribute(AttributeKind kind) => attributes[(int)kind];

        public int SkillRanks(SkillDefinition skill) =>
            skill != null && skillRanks.TryGetValue(skill, out int ranks) ? ranks : 0;

        // Melee shorthands (what the hands give), kept from before ranged attacks existed.
        public List<DamageRider> riders => Melee.riders;
        public List<MonsterFamily> banes => Melee.banes;
        public int damage => Melee.damage;
        public float recoveryReduction => Melee.recoveryReduction;
        public float targetDelay => Melee.targetDelay;
        public int lifeStealPercent => Melee.lifeStealPercent;
        public int spellPointsOnHit => Melee.spellPointsOnHit;
        public bool IsBaneTo(MonsterFamily family) => Melee.IsBaneTo(family);

        /// <summary>Totals the given equipped items (slot + item).</summary>
        public static EquipmentBonuses Compute(IEnumerable<KeyValuePair<EquipSlot, ItemInstance>> equipped)
        {
            var b = new EquipmentBonuses();
            if (equipped == null) return b;
            foreach (var pair in equipped)
            {
                var item = pair.Value;
                if (item == null || item.Definition == null || item.Broken) continue;
                b.armorClass += item.Definition.armorClass;
                b.spellPoints += item.Definition.spellPointBonus;
                // A relic's cost applies even when its powers are dormant.
                b.attributes[(int)AttributeKind.Luck] -= item.Definition.luckPenalty;
                b.blocksHealingPotions |= item.Definition.blocksHealingPotions;
                if (!item.Identified) continue;
                WeaponEffects weapon = null;
                if (item.Definition.IsWeapon)
                {
                    if (pair.Key == EquipSlot.MainHand || pair.Key == EquipSlot.OffHand) weapon = b.Melee;
                    else if (pair.Key == EquipSlot.Ranged) weapon = b.Ranged;
                }
                foreach (var roll in item.AllEnchantments) b.Add(roll, weapon);
            }
            return b;
        }

        private void Add(EnchantmentRoll roll, WeaponEffects weapon)
        {
            var e = roll.enchantment;
            int m = roll.magnitude;
            switch (e.effect)
            {
                case EnchantEffect.Attribute: attributes[(int)e.attribute] += m; break;
                case EnchantEffect.AllAttributes: for (int i = 0; i < attributes.Length; i++) attributes[i] += m; break;
                case EnchantEffect.MaxHitPoints: hitPoints += m; break;
                case EnchantEffect.MaxSpellPoints: spellPoints += m; break;
                case EnchantEffect.ArmorClass: armorClass += m; break;
                case EnchantEffect.Resistance: resistances.Add(e.damageType, m); break;
                case EnchantEffect.AllResistances:
                    foreach (var type in Resistances.All)
                        if (type != DamageType.Physical) resistances.Add(type, m);
                    break;
                case EnchantEffect.SkillRanks:
                    if (e.skill != null) skillRanks[e.skill] = SkillRanks(e.skill) + m;
                    break;
                case EnchantEffect.AttackRating: attack += m; break;
                case EnchantEffect.ExperiencePercent: experiencePercent += m; break;
                case EnchantEffect.RegenHitPoints: regenHitPoints += m; break;
                case EnchantEffect.RegenSpellPoints: regenSpellPoints += m; break;
                case EnchantEffect.FasterReaction: reactionReduction = System.Math.Max(reactionReduction, m / 100f); break;
                case EnchantEffect.Thorns:
                    if (m > thornsDice) { thornsDice = m; thornsSides = e.diceSides; }
                    break;
            }
            if (weapon == null) return;
            switch (e.effect)
            {
                case EnchantEffect.ElementalDamage: weapon.riders.Add(new DamageRider { type = e.damageType, dice = m, sides = e.diceSides }); break;
                case EnchantEffect.FlatDamage: weapon.damage += m; break;
                case EnchantEffect.FasterRecovery: weapon.recoveryReduction = System.Math.Max(weapon.recoveryReduction, m / 100f); break;
                case EnchantEffect.TargetDelay: weapon.targetDelay = System.Math.Max(weapon.targetDelay, m / 10f); break;
                case EnchantEffect.LifeSteal: weapon.lifeStealPercent += m; break;
                case EnchantEffect.SpellPointsOnHit: weapon.spellPointsOnHit += m; break;
                case EnchantEffect.Bane: if (!weapon.banes.Contains(e.monsterFamily)) weapon.banes.Add(e.monsterFamily); break;
            }
        }
    }
}
