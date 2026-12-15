using System;
using Fangwood.Combat;
using Fangwood.Data;
using Fangwood.Party;

namespace Fangwood.Magic
{
    /// <summary>
    /// Spell numbers in one place: how power scales with school rank, and player-facing messages.
    /// No UnityEngine calls, covered by EditMode tests.
    /// </summary>
    public static class SpellRules
    {
        public static int DiceCount(SpellDefinition spell, int rank) =>
            Math.Max(0, spell.baseDice + spell.dicePerRank * Math.Max(0, rank));

        /// <summary>flatAmount + (baseDice + dicePerRank x rank) d diceSides, at least 1.</summary>
        public static int RollAmount(IRandomSource random, SpellDefinition spell, int rank)
        {
            int total = spell.flatAmount;
            int dice = DiceCount(spell, rank);
            int sides = Math.Max(1, spell.diceSides);
            for (int i = 0; i < dice; i++) total += random.Range(1, sides + 1);
            return Math.Max(1, total);
        }

        public static float Duration(SpellDefinition spell, int rank) =>
            Math.Max(0f, spell.durationBase + spell.durationPerRank * Math.Max(0, rank));

        public static float Magnitude(SpellDefinition spell, int rank) =>
            spell.magnitudeBase + spell.magnitudePerRank * Math.Max(0, rank);

        /// <summary>"3d4+2" style text for the spellbook.</summary>
        public static string DescribeAmount(SpellDefinition spell, int rank)
        {
            int dice = DiceCount(spell, rank);
            string text = dice > 0 ? $"{dice}d{spell.diceSides}" : "";
            if (spell.flatAmount != 0 || dice == 0)
                text += (dice > 0 && spell.flatAmount >= 0 ? "+" : "") + spell.flatAmount;
            return text;
        }

        /// <summary>One-line summary of what the spell does at this rank.</summary>
        public static string DescribeEffect(SpellDefinition spell, int rank)
        {
            switch (spell.effect)
            {
                case SpellEffect.Damage:
                    return spell.targeting == SpellTargeting.ProjectileBurst
                        ? $"{DescribeAmount(spell, rank)} damage within {spell.radius:0.#} m"
                        : $"{DescribeAmount(spell, rank)} damage";
                case SpellEffect.Heal: return $"heals {DescribeAmount(spell, rank)}";
                case SpellEffect.ArmorClass: return $"party AC +{Magnitude(spell, rank):0} for {Duration(spell, rank):0} s";
                case SpellEffect.Light: return $"light for {Duration(spell, rank):0} s";
                case SpellEffect.Weaken: return $"target deals {spell.damageMultiplier:P0} damage for {Duration(spell, rank):0} s";
                default: return "";
            }
        }

        public static string CheckMessage(SpellCastCheck check, PartyMember caster, SpellDefinition spell)
        {
            string name = caster != null ? caster.Name : "Nobody";
            string spellName = spell != null ? spell.DisplayName : "that spell";
            switch (check)
            {
                case SpellCastCheck.Dead: return $"{name} is dead.";
                case SpellCastCheck.UnknownSpell: return $"{name} doesn't know {spellName}.";
                case SpellCastCheck.NoSchoolSkill: return $"{name} has no skill in {spell.school.DisplayName}.";
                case SpellCastCheck.MasteryTooLow: return $"{spellName} needs {spell.requiredMastery} {spell.school.DisplayName}.";
                case SpellCastCheck.NotEnoughSpellPoints: return $"{name} lacks the spell points for {spellName} ({spell.spellPointCost} SP).";
                default: return "";
            }
        }
    }
}
