using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Monsters;
using Fangwood.Party;
using UnityEngine;

namespace Fangwood.Combat
{
    /// <summary>
    /// Party attack input. Pressing/holding Attack is a commitment: with no target, an out-of-range
    /// target or no line of sight the member still swings (at air) and still goes into recovery.
    ///
    /// Ranged: a member with a working bow, crossbow or firearm in the ranged slot shoots whenever the target is
    /// not within melee reach (also with no target at all: the shot flies off and the action is still spent).
    /// The arrow is visible; damage lands when it arrives, and turn-based mode waits for its flight.
    ///
    /// Real time: holding Attack swings with whoever is ready, then selection moves to the next ready member.
    /// Turn based: holding Attack auto-submits an attack each time initiative reaches a party member;
    /// CombatTurnManager supplies the visible pacing between actions.
    /// </summary>
    [RequireComponent(typeof(PartyManager), typeof(TargetingSystem))]
    public class PlayerAttack : MonoBehaviour
    {
        [Tooltip("Melee reach in metres (horizontal distance to the monster).")]
        [Min(0.5f)] public float meleeRange = 2.5f;

        [Header("Ranged attacks")]
        [Tooltip("Longest shot in metres (horizontal distance). Farther targets still get shot at, and missed: the action is spent.")]
        [Min(1f)] public float rangedRange = 24f;
        [Tooltip("Arrow flight speed in metres per second (presentation; turn-based waits for the flight).")]
        [Min(1f)] public float projectileSpeed = 28f;
        public Color projectileColor = new Color(0.55f, 0.42f, 0.28f);
        [Min(0.05f)] public float projectileLength = 0.6f;

        private PartyManager party;
        private TargetingSystem targeting;
        private Camera eye;

        private void Awake()
        {
            party = GetComponent<PartyManager>();
            targeting = GetComponent<TargetingSystem>();
            eye = GetComponentInChildren<Camera>();
        }

        private void Update()
        {
            var input = GameInput.Instance;
            if (input == null || party.IsDefeated) return;

            bool turnBased = GameModeManager.Instance != null && GameModeManager.Instance.IsTurnBased;
            var turns = CombatTurnManager.Instance;

            if (!turnBased)
            {
                int pick = input.SelectedMemberThisFrame();
                if (pick >= 0) party.SelectMember(pick);
            }

            if (input.WasPressed(input.Wait) && turnBased && turns != null)
                turns.WaitCurrentPartyMember();

            if (!input.IsHeld(input.Attack)) return;

            if (turnBased)
            {
                if (turns == null || !turns.IsWaitingForPartyInput) return;
                float extraPresentation = Attack(turns.CurrentPartyMember);
                turns.CompletePartyAction(extraPresentation);
            }
            else
            {
                var attacker = party.ActiveMember;
                if (attacker == null || !attacker.IsReady)
                {
                    if (!party.SelectNextReadyMember()) return;
                    attacker = party.ActiveMember;
                }
                Attack(attacker);
                party.SelectNextReadyMember();
            }
        }

        /// <summary>
        /// Resolves one committed attack (melee, or a shot for a member with a ranged weapon whose target is not in
        /// melee reach) and starts the attacker's recovery. Returns extra presentation seconds (an arrow's flight).
        /// </summary>
        private float Attack(PartyMember attacker)
        {
            MonsterHealth target = targeting.CurrentTarget;
            bool inReach = CanReach(target, meleeRange, out _);
            var kind = attacker.ChooseAttack(inReach);
            float extraPresentation = kind == AttackKind.Ranged ? Shoot(attacker, target) : Melee(attacker, target);

            // Hit, miss or air: the action is spent.
            attacker.BeginRecovery(attacker.RecoveryTimeFor(kind));
            return extraPresentation;
        }

        private float Melee(PartyMember attacker, MonsterHealth target)
        {
            CombatEvents.RaisePartyAttackSwung();
            if (!CanReach(target, meleeRange, out string reason))
            {
                CombatEvents.RaiseAttackMissed();
                CombatEvents.RaiseLog($"{attacker.Name} swings at the air{Because(reason)}.");
                return 0f;
            }

            target.Provoked = true;
            float chance = CombatFormulas.PartyHitChance(attacker.AttackRating, target.ArmorClass);
            if (CombatFormulas.RollHit(GameRandom.Source, chance))
            {
                var d = target.definition;
                var hit = attacker.RollMeleeHit(GameRandom.Source, d != null ? d.family : MonsterFamily.None, d != null ? d.resistances : null);
                CombatEvents.RaiseLog($"{attacker.Name} hits {target.DisplayName} for {Describe(hit)}.");
                target.TakeDamage(hit.total);
                ApplyOnHitEffects(attacker, target, hit.total, attacker.EquipmentBonuses.Melee);
            }
            else
            {
                CombatEvents.RaiseAttackMissed();
                CombatEvents.RaiseLog($"{attacker.Name} misses {target.DisplayName} ({chance:P0}).");
            }
            return 0f;
        }

        /// <summary>
        /// Fires the ranged weapon. The hit is rolled now and lands when the arrow arrives (if the target still
        /// lives). With no valid target the arrow flies straight ahead into the air. Returns the flight time.
        /// </summary>
        private float Shoot(PartyMember attacker, MonsterHealth target)
        {
            CombatEvents.RaisePartyShot();
            bool valid = CanReach(target, rangedRange, out string reason);
            Vector3 from = party.ProjectileOrigin(attacker, eye != null ? eye.transform : null, 0.2f);
            Vector3 to;
            bool hits = false;
            float chance = 0f;
            MeleeHit hit = default;

            if (valid)
            {
                to = targeting.AimPoint(target);
                chance = CombatFormulas.PartyHitChance(attacker.RangedAttackRating, target.ArmorClass);
                hits = CombatFormulas.RollHit(GameRandom.Source, chance);
                if (hits)
                {
                    var d = target.definition;
                    hit = attacker.RollRangedHit(GameRandom.Source, d != null ? d.family : MonsterFamily.None, d != null ? d.resistances : null);
                }
            }
            else
            {
                to = Physics.Raycast(EyePosition, EyeForward, out RaycastHit wall, rangedRange, targeting.blockingLayers, QueryTriggerInteraction.Ignore)
                    ? wall.point
                    : EyePosition + EyeForward * rangedRange;
                CombatEvents.RaiseAttackMissed();
                CombatEvents.RaiseLog($"{attacker.Name} shoots into the air{Because(reason)}.");
            }

            float flight = Vector3.Distance(from, to) / Mathf.Max(1f, projectileSpeed);
            string name = attacker.Name;
            WeaponProjectile.Launch(from, to, flight, projectileColor, projectileLength, () =>
            {
                if (!valid) return;
                if (target == null || target.IsDead)
                {
                    CombatEvents.RaiseLog($"{name}'s shot finds nothing left to hit.");
                    return;
                }
                target.Provoked = true; // Even a missed shot alerts its intended target on arrival.
                if (hits)
                {
                    CombatEvents.RaiseLog($"{name} shoots {target.DisplayName} for {Describe(hit)}.");
                    target.TakeDamage(hit.total);
                    ApplyOnHitEffects(attacker, target, hit.total, attacker.EquipmentBonuses.Ranged);
                }
                else
                {
                    CombatEvents.RaiseAttackMissed();
                    CombatEvents.RaiseLog($"{name}'s shot misses {target.DisplayName} ({chance:P0}).");
                }
            });
            return flight;
        }

        private static string Describe(MeleeHit hit) =>
            $"{hit.total}{(hit.extra != null ? $" ({hit.physical} + {hit.extra})" : "")}{(hit.bane ? ", a bane strike" : "")}";

        private static string Because(string reason) => reason != null ? $" ({reason})" : "";

        private Vector3 EyePosition => eye != null ? eye.transform.position : transform.position + Vector3.up * 0.6f;
        private Vector3 EyeForward => eye != null ? eye.transform.forward : transform.forward;

        /// <summary>Weapon enchantments that act on a hit: life steal, spell points, delaying the target's next action.</summary>
        private static void ApplyOnHitEffects(PartyMember attacker, MonsterHealth target, int damage, WeaponEffects e)
        {
            if (e.lifeStealPercent > 0)
            {
                int healed = attacker.Heal(Mathf.Max(1, damage * e.lifeStealPercent / 100));
                if (healed > 0) CombatEvents.RaiseLog($"{attacker.Name} drinks {healed} HP from the wound.");
            }
            if (e.spellPointsOnHit > 0 && attacker.MaxSpellPoints > 0)
                attacker.RestoreSpellPoints(e.spellPointsOnHit);
            if (e.targetDelay > 0f && target != null && !target.IsDead)
            {
                var ai = target.GetComponent<Monsters.MonsterAI>();
                if (ai != null) ai.RecoveryRemaining += e.targetDelay;
            }
        }

        /// <summary>Is the target alive, within range and visible? reason says why not (null when there is no target).</summary>
        private bool CanReach(MonsterHealth target, float range, out string reason)
        {
            if (target == null || target.IsDead) { reason = null; return false; }
            if (targeting.HorizontalDistanceTo(target) > range) { reason = $"{target.DisplayName} is out of {(range > meleeRange ? "range" : "reach")}"; return false; }
            if (!targeting.HasLineOfSight(target)) { reason = $"can't see {target.DisplayName}"; return false; }
            reason = null;
            return true;
        }
    }
}
