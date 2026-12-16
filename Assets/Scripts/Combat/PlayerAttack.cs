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
    /// Real time: holding Attack swings with whoever is ready, then selection moves to the next ready member.
    /// Turn based: holding Attack auto-submits an attack each time initiative reaches a party member;
    /// CombatTurnManager supplies the visible pacing between actions.
    /// </summary>
    [RequireComponent(typeof(PartyManager), typeof(TargetingSystem))]
    public class PlayerAttack : MonoBehaviour
    {
        [Tooltip("Melee reach in metres (horizontal distance to the monster).")]
        [Min(0.5f)] public float meleeRange = 2.5f;

        private PartyManager party;
        private TargetingSystem targeting;

        private void Awake()
        {
            party = GetComponent<PartyManager>();
            targeting = GetComponent<TargetingSystem>();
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
                Attack(turns.CurrentPartyMember);
                turns.CompletePartyAction();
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

        /// <summary>Resolves one committed melee attack and starts the attacker's recovery.</summary>
        private void Attack(PartyMember attacker)
        {
            CombatEvents.RaisePartyAttackSwung();
            MonsterHealth target = targeting.CurrentTarget;

            if (!CanReach(target, out string reason))
            {
                CombatEvents.RaiseAttackMissed();
                CombatEvents.RaiseLog($"{attacker.Name} swings at {reason}.");
            }
            else
            {
                float chance = CombatFormulas.PartyHitChance(attacker.AttackRating, target.ArmorClass);
                if (CombatFormulas.RollHit(GameRandom.Source, chance))
                {
                    var d = target.definition;
                    var hit = attacker.RollMeleeHit(GameRandom.Source, d != null ? d.family : MonsterFamily.None, d != null ? d.resistances : null);
                    string detail = hit.extra != null ? $" ({hit.physical} + {hit.extra})" : "";
                    CombatEvents.RaiseLog($"{attacker.Name} hits {target.DisplayName} for {hit.total}{detail}{(hit.bane ? ", a bane strike" : "")}.");
                    target.TakeDamage(hit.total);
                    ApplyOnHitEffects(attacker, target, hit.total);
                }
                else
                {
                    CombatEvents.RaiseAttackMissed();
                    CombatEvents.RaiseLog($"{attacker.Name} misses {target.DisplayName} ({chance:P0}).");
                }
            }

            // Hit, miss or air: the action is spent.
            attacker.BeginRecovery(attacker.AttackRecoveryTime);
        }

        /// <summary>Weapon enchantments that act on a hit: life steal, spell points, delaying the target's next action.</summary>
        private static void ApplyOnHitEffects(PartyMember attacker, MonsterHealth target, int damage)
        {
            var e = attacker.EquipmentBonuses;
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

        private bool CanReach(MonsterHealth target, out string reason)
        {
            if (target == null || target.IsDead) { reason = "the air"; return false; }
            if (targeting.HorizontalDistanceTo(target) > meleeRange) { reason = $"the air ({target.DisplayName} is out of reach)"; return false; }
            if (!targeting.HasLineOfSight(target)) { reason = $"the air (can't see {target.DisplayName})"; return false; }
            reason = null;
            return true;
        }
    }
}
