using System;

namespace Fangwood.Data
{
    /// <summary>Kinds of damage. Physical is ordinary weapon and claw damage; the rest are elemental riders, spells and breath.</summary>
    public enum DamageType { Physical, Fire, Cold, Storm, Poison, Mind, Shadow }

    /// <summary>Monster families, used by "bane" weapon enchantments.</summary>
    public enum MonsterFamily { None, Undead, Beast, Dragon, Demon, Giant, Humanoid }

    /// <summary>
    /// Resistance points per damage type. 0 = none. Damage taken is multiplied by 50 / (50 + points),
    /// so 50 points halves it (see CombatFormulas.ResistedDamage).
    /// </summary>
    [Serializable]
    public class Resistances
    {
        public int physical;
        public int fire;
        public int cold;
        public int storm;
        public int poison;
        public int mind;
        public int shadow;

        public static readonly DamageType[] All =
            { DamageType.Physical, DamageType.Fire, DamageType.Cold, DamageType.Storm, DamageType.Poison, DamageType.Mind, DamageType.Shadow };

        public int Get(DamageType type)
        {
            switch (type)
            {
                case DamageType.Physical: return physical;
                case DamageType.Fire: return fire;
                case DamageType.Cold: return cold;
                case DamageType.Storm: return storm;
                case DamageType.Poison: return poison;
                case DamageType.Mind: return mind;
                case DamageType.Shadow: return shadow;
                default: return 0;
            }
        }

        public void Add(DamageType type, int points)
        {
            switch (type)
            {
                case DamageType.Physical: physical += points; break;
                case DamageType.Fire: fire += points; break;
                case DamageType.Cold: cold += points; break;
                case DamageType.Storm: storm += points; break;
                case DamageType.Poison: poison += points; break;
                case DamageType.Mind: mind += points; break;
                case DamageType.Shadow: shadow += points; break;
            }
        }

        public Resistances Clone() => (Resistances)MemberwiseClone();
    }
}
