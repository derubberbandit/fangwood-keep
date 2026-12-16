using System.Collections;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Magic;
using Fangwood.Party;
using UnityEngine;

namespace Fangwood.Monsters
{
    public enum PartyThreat { Clear, Pursued, InRange }

    /// <summary>
    /// Real time: pursue the party while aware and attack whenever recovered.
    /// Turn based: CombatTurnManager calls TakeTurnBasedAction(); out of reach the monster walks
    /// up to turnMoveDistance over several frames (never a teleport) and reports back when done.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(MonsterHealth))]
    public class MonsterAI : MonoBehaviour, ICombatant
    {
        private MonsterHealth health;
        private CharacterController controller;
        private MonsterVisual visual;
        private bool isTurnMoving;
        private float verticalVelocity;

        public MonsterDefinition Definition => health != null ? health.definition : null;
        public float RecoveryRemaining { get; set; }
        public float ReactionTime => Definition != null ? Definition.reactionTime : 1f;
        public float RecoveryTime => Definition != null ? Definition.recovery : 1.2f;
        public string CombatName => health != null ? health.DisplayName : name;
        // "this != null" is Unity's destroyed-object check: a destroyed monster can still sit in the timeline list.
        public bool CanAct => this != null && isActiveAndEnabled && health != null && health.isActiveAndEnabled && !health.IsDead;
        public bool IsReady => RecoveryRemaining <= 0f;

        private float AttackRange => Definition != null ? Definition.attackRange : 1.6f;
        private float AggroRange => Definition != null ? Definition.aggroRange : 10f;
        private float MoveSpeed => Definition != null ? Definition.moveSpeed : 2f;
        private float TurnMoveDistance => Definition != null ? Definition.turnMoveDistance : 1.5f;

        private static bool InTurnBased => GameModeManager.Instance != null && GameModeManager.Instance.IsTurnBased;

        private void Awake()
        {
            health = GetComponent<MonsterHealth>();
            controller = GetComponent<CharacterController>();
            visual = GetComponentInChildren<MonsterVisual>();
        }

        // Shared by real-time pursuit and the initiative manager. Other monsters and triggers
        // don't provide cover. Fall back to the full query only for unusually crowded sight lines.
        private static readonly RaycastHit[] sightHits = new RaycastHit[8];

        // Inspecting the HUD must never change who is pursuing the party.
        public static PartyThreat AssessThreat(PartyManager party)
        {
            var result = PartyThreat.Clear;
            foreach (var monster in MonsterHealth.Living)
            {
                if (!monster.TryGetComponent<MonsterAI>(out var ai) || !ai.Detect(party, false)) continue;
                if (ai.FlatOffsetToParty(party).sqrMagnitude <= ai.AttackRange * ai.AttackRange)
                    return PartyThreat.InRange;
                result = PartyThreat.Pursued;
            }
            return result;
        }

        public bool IsAwareOfParty(PartyManager party) => Detect(party, true);

        private bool Detect(PartyManager party, bool updatePursuit)
        {
            if (!CanAct || party == null || party.IsDefeated) return false;
            bool nearby = FlatOffsetToParty(party).sqrMagnitude <= AggroRange * AggroRange;
            if (!nearby && !health.Provoked) return false;

            bool visible = ClearPath(controller.bounds.center, party.transform.position, party);
            if (updatePursuit && (nearby || !visible)) health.Provoked = false;
            return visible;
        }

        private static bool ClearPath(Vector3 origin, Vector3 destination, PartyManager party)
        {
            Vector3 ray = destination - origin;
            float distance = ray.magnitude;
            int count = Physics.RaycastNonAlloc(origin, ray.normalized, sightHits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var hits = count < sightHits.Length ? sightHits : Physics.RaycastAll(origin, ray.normalized,
                distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (hits != sightHits) count = hits.Length;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i].collider;
                if (hit.transform.IsChildOf(party.transform) || hit.GetComponentInParent<MonsterHealth>() != null)
                    continue;
                return false;
            }
            return true;
        }

        private void Update()
        {
            var party = PartyManager.Instance;
            if (party == null || party.IsDefeated || GameInput.GameplayBlocked) return;

            ApplyGravity();

            if (InTurnBased)
            {
                // CombatTurnManager drives everything. Keep walking animation only while a step is underway.
                if (!isTurnMoving && visual != null) visual.SetMoving(false);
                return;
            }

            RecoveryRemaining = Mathf.Max(0f, RecoveryRemaining - Time.deltaTime);

            if (!IsAwareOfParty(party))
            {
                if (visual != null) visual.SetMoving(false);
                return;
            }

            Vector3 toParty = FlatOffsetToParty(party);
            if (toParty.magnitude > AttackRange)
            {
                controller.Move(toParty.normalized * MoveSpeed * Time.deltaTime);
                if (visual != null) visual.SetMoving(true);
            }
            else
            {
                if (visual != null) visual.SetMoving(false);
                if (IsReady) PerformAttack(party);
            }
        }

        private void ApplyGravity()
        {
            if (!controller.enabled) return;
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -1f;
            else verticalVelocity += Physics.gravity.y * Time.deltaTime;
            controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
        }

        private Vector3 FlatOffsetToParty(PartyManager party)
        {
            Vector3 offset = party.transform.position - transform.position;
            offset.y = 0f;
            return offset;
        }

        public float DistanceToParty
        {
            get
            {
                var party = PartyManager.Instance;
                return party != null ? FlatOffsetToParty(party).magnitude : float.PositiveInfinity;
            }
        }

        private void PerformAttack(PartyManager party)
        {
            int targetIndex = party.ChooseMonsterTarget(GameRandom.Source);
            if (targetIndex < 0) return;
            var target = party.Members[targetIndex];

            float chance = CombatFormulas.MonsterHitChance(health.Level, target.ArmorClass);
            bool hit = CombatFormulas.RollHit(GameRandom.Source, chance);

            if (visual != null) visual.PlayAttack();
            CombatEvents.RaiseMonsterAttackSwung();

            RecoveryRemaining = RecoveryTime;
            var d = Definition;
            int damage = 0;
            if (hit)
            {
                damage = d != null
                    ? CombatFormulas.RollDamage(GameRandom.Source, d.damageDiceCount, d.damageDiceSides, d.damageBonus)
                    : 2;
                if (health.IsWeakened)
                    damage = Mathf.Max(1, Mathf.RoundToInt(damage * health.DamageMultiplier));
                damage = Mathf.Max(1, CombatFormulas.ResistedDamage(damage, target.Resistance(
                    d != null ? d.attackDamageType : DamageType.Physical)));
            }

            if (d != null && d.projectileSpeed > 0f)
            {
                // Commit to one target and one destination. Moving away or taking cover can evade the bolt.
                Vector3 from = controller.bounds.center;
                Vector3 to = party.transform.position;
                string caster = CombatName;
                CombatEvents.RaiseLog($"{caster} casts at {target.Name}.");
                SpellProjectile.Launch(from, to, Vector3.Distance(from, to) / d.projectileSpeed, d.projectileColor, 0f, () =>
                {
                    if (party == null || party.IsDefeated || target.IsDead) return;
                    bool reached = (party.transform.position - to).sqrMagnitude <= 1f && ClearPath(from, to, party);
                    ResolveAttack(party, targetIndex, caster, d, reached ? damage : 0, null);
                });
                return;
            }

            ResolveAttack(party, targetIndex, CombatName, d, damage, health);
        }

        private static void ResolveAttack(PartyManager party, int targetIndex, string attacker,
            MonsterDefinition d, int damage, MonsterHealth contact)
        {
            var target = party.Members[targetIndex];
            if (damage > 0)
            {
                var type = d != null ? d.attackDamageType : DamageType.Physical;
                string kind = type == DamageType.Physical ? "" : $" {type.ToString().ToLowerInvariant()}";
                CombatEvents.RaiseLog($"{attacker} hits {target.Name} for {damage}{kind}.");
                party.DamageMember(targetIndex, damage);

                // Monsters that rust, dissolve or crush can break gear.
                if (d != null && d.breakChancePercent > 0f && !target.IsDead && GameRandom.Source.Value() * 100f < d.breakChancePercent)
                    party.BreakEquipment(targetIndex);

                // Thorny armor bites back.
                var thorns = target.EquipmentBonuses;
                if (contact != null && thorns.thornsDice > 0 && !contact.IsDead)
                {
                    int back = CombatFormulas.RollDamage(GameRandom.Source, thorns.thornsDice, thorns.thornsSides, 0);
                    CombatEvents.RaiseLog($"{attacker} is torn by {target.Name}'s armor for {back}.");
                    contact.TakeDamage(back);
                }
            }
            else
            {
                CombatEvents.RaiseAttackMissed();
                CombatEvents.RaiseLog($"{attacker} misses {target.Name}.");
            }
        }

        /// <summary>
        /// Performs one turn-based action. Returns true if it finished at once (an attack).
        /// Returns false if an animated move started; CombatTurnManager.CompleteMonsterAction is called when it ends.
        /// </summary>
        public bool TakeTurnBasedAction()
        {
            var party = PartyManager.Instance;
            if (party == null || party.IsDefeated)
            {
                RecoveryRemaining = RecoveryTime;
                return true;
            }

            Vector3 toParty = FlatOffsetToParty(party);
            if (toParty.magnitude <= AttackRange)
            {
                PerformAttack(party);
                return true;
            }

            if (!isTurnMoving) StartCoroutine(TurnMove(toParty.normalized, toParty.magnitude - AttackRange * 0.9f));
            return false;
        }

        private IEnumerator TurnMove(Vector3 direction, float distanceToReach)
        {
            isTurnMoving = true;
            float remaining = Mathf.Clamp(distanceToReach, 0.05f, TurnMoveDistance);
            float speed = Mathf.Max(0.1f, MoveSpeed);

            while (remaining > 0f && InTurnBased && CanAct)
            {
                float step = Mathf.Min(speed * Time.deltaTime, remaining);
                controller.Move(direction * step);
                remaining -= step;
                if (visual != null) visual.SetMoving(true);
                yield return null;
            }

            if (visual != null) visual.SetMoving(false);
            if (!isTurnMoving) yield break; // already completed from OnDisable
            isTurnMoving = false;
            RecoveryRemaining = RecoveryTime;

            if (InTurnBased && CombatTurnManager.Instance != null)
                CombatTurnManager.Instance.CompleteMonsterAction(this);
        }

        private void OnDisable()
        {
            // If we die or get disabled mid-step, never leave the turn manager waiting forever.
            if (isTurnMoving)
            {
                isTurnMoving = false;
                if (CombatTurnManager.Instance != null)
                    CombatTurnManager.Instance.CompleteMonsterAction(this);
            }
        }
    }
}
