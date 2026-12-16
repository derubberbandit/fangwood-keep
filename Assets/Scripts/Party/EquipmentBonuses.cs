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
    /// Everything a character's equipment adds right now. Broken items add nothing; unidentified items add their
    /// base stats (armor class, spell point bonus) but none of their enchantments. Weapon-only effects (damage
    /// riders, life steal, ...) count only from the hands, not the ranged slot, until ranged attacks exist.
    /// Plain C#, built by <see cref="Compute"/>.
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
        public int damage;
        public int experiencePercent;
        /// <summary>Fraction of attack recovery removed (0.2 = 20% faster). The best item counts, they don't stack.</summary>
        public float recoveryReduction;
        /// <summary>Fraction of turn-based reaction time removed. The best item counts.</summary>
        public float reactionReduction;
        public readonly Resistances resistances = new Resistances();
        public readonly Dictionary<SkillDefinition, int> skillRanks = new Dictionary<SkillDefinition, int>();
        public readonly List<DamageRider> riders = new List<DamageRider>();
        public readonly List<MonsterFamily> banes = new List<MonsterFamily>();
        public int lifeStealPercent;
        public int spellPointsOnHit;
        /// <summary>Seconds a hit pushes the target's next action back. The best item counts.</summary>
        public float targetDelay;
        public int regenHitPoints;
        public int regenSpellPoints;
        public int thornsDice;
        public int thornsSides = 4;

        public int Attribute(AttributeKind kind) => attributes[(int)kind];

        public int SkillRanks(SkillDefinition skill) =>
            skill != null && skillRanks.TryGetValue(skill, out int ranks) ? ranks : 0;

        public bool IsBaneTo(MonsterFamily family) => family != MonsterFamily.None && banes.Contains(family);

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
                if (!item.Identified) continue;
                bool inHand = pair.Key == EquipSlot.MainHand || pair.Key == EquipSlot.OffHand;
                foreach (var roll in item.AllEnchantments) b.Add(roll, inHand && item.Definition.IsWeapon);
            }
            return b;
        }

        private void Add(EnchantmentRoll roll, bool heldWeapon)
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
            if (!heldWeapon) return;
            switch (e.effect)
            {
                case EnchantEffect.ElementalDamage: riders.Add(new DamageRider { type = e.damageType, dice = m, sides = e.diceSides }); break;
                case EnchantEffect.FlatDamage: damage += m; break;
                case EnchantEffect.FasterRecovery: recoveryReduction = System.Math.Max(recoveryReduction, m / 100f); break;
                case EnchantEffect.TargetDelay: targetDelay = System.Math.Max(targetDelay, m / 10f); break;
                case EnchantEffect.LifeSteal: lifeStealPercent += m; break;
                case EnchantEffect.SpellPointsOnHit: spellPointsOnHit += m; break;
                case EnchantEffect.Bane: if (!banes.Contains(e.monsterFamily)) banes.Add(e.monsterFamily); break;
            }
        }
    }
}
