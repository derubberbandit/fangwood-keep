using System.Collections.Generic;
using UnityEngine;

namespace Fangwood.Data
{
    [CreateAssetMenu(menuName = "Fangwood/Monster", fileName = "NewMonster")]
    public class MonsterDefinition : GameDataAsset
    {
        protected override string IdPrefix => "monster";

        [Header("Combat")]
        [Min(1)] public int level = 2;
        [Min(1)] public int hitPoints = 10;
        [Min(0)] public int armorClass = 6;
        [Min(0)] public int damageDiceCount = 1;
        [Min(1)] public int damageDiceSides = 4;
        public int damageBonus;
        [Tooltip("What kind of damage its attacks do; party resistances reduce it.")]
        public DamageType attackDamageType = DamageType.Physical;
        [Tooltip("Resistance points per damage type. 50 halves that damage.")]
        public Resistances resistances = new Resistances();
        [Tooltip("Bane weapons do double damage to their family.")]
        public MonsterFamily family = MonsterFamily.None;
        [Tooltip("Chance on a hit to break one of the struck character's equipped items (rust, acid, crushing blows).")]
        [Range(0f, 100f)] public float breakChancePercent;

        [Header("Timing (lower is faster)")]
        [Min(0.05f)] public float reactionTime = 0.9f;
        [Min(0.05f)] public float recovery = 1.2f;

        [Header("Movement")]
        [Min(0f)] public float moveSpeed = 2f;
        [Min(0f)] public float aggroRange = 10f;
        [Min(0f)] public float attackRange = 1.6f;
        [Tooltip("Max distance walked in one turn-based move action.")]
        [Min(0f)] public float turnMoveDistance = 1.5f;

        [Header("Ranged magic")]
        [Tooltip("Zero is a contact attack. Positive values launch a bolt at this speed within attackRange.")]
        [Min(0f)] public float projectileSpeed;
        public Color projectileColor = new Color(0.25f, 0.8f, 1f);

        [Header("Rewards")]
        [Min(0)] public int experience = 40;
        [Tooltip("Gold dropped on death, rolled between min and max (max 0 = none).")]
        [Min(0)] public int goldMin;
        [Min(0)] public int goldMax;
        [Tooltip("Treasure level 1-6 for random loot entries (randomTreasureLevel -1).")]
        [Range(1, 6)] public int treasureLevel = 1;
        [Tooltip("Each entry is rolled on its own, so a monster can drop several items or none.")]
        public List<LootDrop> loot = new List<LootDrop>();

        [Header("Visuals")]
        [Tooltip("Optional sprite. When empty a generated placeholder silhouette in this colour is used.")]
        public Sprite sprite;
        [Tooltip("Optional movement and attack frames, aligned at the feet like the idle sprite.")]
        public Sprite stepLeft, stepRight, attackPose;
        public Color placeholderColor = new Color(0.85f, 0.82f, 0.7f);
        [Min(0.1f)] public float spriteHeight = 1.8f;
        [Tooltip("Optional prefab used to spawn this monster.")]
        public GameObject prefab;
    }
}
