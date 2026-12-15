using UnityEngine;

namespace Fangwood.Data
{
    public enum SpellTargeting { Self, SingleAlly, Party, SingleEnemy, Projectile, Area }

    [CreateAssetMenu(menuName = "Fangwood/Spell", fileName = "NewSpell")]
    public class SpellDefinition : GameDataAsset
    {
        protected override string IdPrefix => "spell";

        [Tooltip("Free-text school name for now (e.g. Fire, Body). Turn into its own asset type if schools grow rules.")]
        public string school = "Fire";
        [Min(1)] public int level = 1;
        [Min(0)] public int manaCost = 2;
        [Min(0f)] public float recovery = 1.5f;
        public SpellTargeting targeting = SpellTargeting.Projectile;

        [Header("Effect")]
        [Min(0)] public int damageDiceCount = 1;
        [Min(1)] public int damageDiceSides = 6;
        public int flatAmount;
    }
}
