using System.Collections.Generic;
using UnityEngine;

namespace Fangwood.Data
{
    [CreateAssetMenu(menuName = "Fangwood/Character Class", fileName = "NewClass")]
    public class CharacterClassDefinition : GameDataAsset
    {
        protected override string IdPrefix => "class";

        [Header("Starting values")]
        [Min(1)] public int baseHitPoints = 20;
        [Min(0)] public int hitPointsPerLevel = 4;
        [Min(0)] public int baseSpellPoints;
        [Min(0)] public int spellPointsPerLevel;

        [Header("Timing (lower is faster)")]
        [Min(0f)] public float reactionTime = 1.0f;
        [Min(0f)] public float baseRecovery = 1.5f;

        [Header("Starting kit")]
        public List<ItemDefinition> startingItems = new List<ItemDefinition>();
        public List<SpellDefinition> startingSpells = new List<SpellDefinition>();
    }
}
