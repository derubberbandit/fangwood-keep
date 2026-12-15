using System.Collections.Generic;
using UnityEngine;

namespace Fangwood.Data
{
    [CreateAssetMenu(menuName = "Fangwood/Monster", fileName = "NewMonster")]
    public class MonsterDefinition : GameDataAsset
    {
        protected override string IdPrefix => "monster";

        [Min(1)] public int hitPoints = 10;
        public int armorClass;
        [Min(0)] public int damageDiceCount = 1;
        [Min(1)] public int damageDiceSides = 4;

        [Header("Timing (lower is faster)")]
        [Min(0f)] public float reactionTime = 0.9f;
        [Min(0f)] public float recovery = 1.2f;

        [Header("Movement")]
        [Min(0f)] public float moveSpeed = 2f;
        [Min(0f)] public float aggroRange = 12f;
        [Min(0f)] public float attackRange = 2f;
        [Tooltip("Max distance walked in one turn-based move action.")]
        [Min(0f)] public float turnMoveDistance = 1.5f;

        [Header("Rewards")]
        [Min(0)] public int experience = 10;
        [Min(0)] public int goldMin;
        [Min(0)] public int goldMax;
        public List<ItemDefinition> possibleLoot = new List<ItemDefinition>();

        [Header("Visuals")]
        [Tooltip("Optional prefab used to spawn this monster.")]
        public GameObject prefab;
    }
}
