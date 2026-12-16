using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Monsters;
using Fangwood.Party;
using UnityEngine;

namespace Fangwood.Magic
{
    /// <summary>
    /// Casting spells. A cast is an action like an attack: it spends SP, starts the caster's recovery
    /// (SpellDefinition.recovery / Speed factor) and, in turn-based mode, completes the party member's turn.
    ///
    /// Commitment: a hostile spell with no target, an out-of-range target or no line of sight is still cast
    /// (the bolt flies off into the dark) and still costs SP and recovery. Casting is refused, at no cost, only
    /// when the caster can't cast it at all (no SP, mastery too low) or a healing spell has nobody to heal.
    ///
    /// Quick Cast (S) casts the member's quick spell. Real time: the selected member if ready. Turn based: the
    /// member whose turn it is. The spellbook UI calls TryCast directly.
    /// </summary>
    [RequireComponent(typeof(PartyManager), typeof(TargetingSystem))]
    public class SpellCaster : MonoBehaviour
    {
        public static SpellCaster Instance { get; private set; }

        [Header("Light effect (Wisp Light)")]
        [Min(0f)] public float lightRange = 16f;
        public Color lightColor = new Color(1f, 0.85f, 0.6f);

        private PartyManager party;
        private TargetingSystem targeting;
        private Camera eye;
        private Light partyLight;

        private void Awake()
        {
            Instance = this;
            party = GetComponent<PartyManager>();
            targeting = GetComponent<TargetingSystem>();
            eye = GetComponentInChildren<Camera>();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Update()
        {
            UpdateLight();

            var input = GameInput.Instance;
            if (input == null || party.IsDefeated) return;
            if (input.WasPressed(input.CastQuickSpell)) QuickCast();
        }

        // ---------------------------------------------------------------- who may cast

        /// <summary>Who would cast now: the member whose turn it is (turn based) or the selected member (real time).</summary>
        public PartyMember CurrentCaster
        {
            get
            {
                if (IsTurnBased)
                {
                    var turns = CombatTurnManager.Instance;
                    return turns != null ? turns.CurrentPartyMember : null;
                }
                return party.ActiveMember;
            }
        }

        private static bool IsTurnBased => GameModeManager.Instance != null && GameModeManager.Instance.IsTurnBased;

        /// <summary>Whether this member may take an action right now (turn order and recovery).</summary>
        public bool CanActNow(PartyMember member, out string reason)
        {
            reason = null;
            if (member == null) { reason = "Nobody is ready to cast."; return false; }
            if (member.IsDead) { reason = $"{member.Name} is dead."; return false; }
            if (party.IsDefeated) { reason = "The party has fallen."; return false; }

            if (IsTurnBased)
            {
                var turns = CombatTurnManager.Instance;
                if (turns == null || turns.CurrentPartyMember != member)
                {
                    reason = $"It is not {member.Name}'s turn.";
                    return false;
                }
                return true;
            }

            if (!member.IsReady)
            {
                reason = $"{member.Name} is still recovering.";
                return false;
            }
            return true;
        }

        public void QuickCast()
        {
            var caster = CurrentCaster;
            if (caster == null)
            {
                if (IsTurnBased) CombatEvents.RaiseLog("Wait for a party member's turn to cast.");
                return;
            }
            if (caster.QuickSpell == null)
            {
                CombatEvents.RaiseLog($"{caster.Name} has no quick spell (open the spellbook with C).");
                return;
            }
            TryCast(caster, caster.QuickSpell);
        }

        // ---------------------------------------------------------------- casting

        /// <summary>Casts if allowed; logs why not otherwise. True if the spell was cast (SP and recovery spent).</summary>
        public bool TryCast(PartyMember caster, SpellDefinition spell)
        {
            if (spell == null) return false;
            if (!CanActNow(caster, out string reason))
            {
                CombatEvents.RaiseLog(reason);
                return false;
            }

            var check = caster.CheckCast(spell);
            if (check != SpellCastCheck.Ok)
            {
                CombatEvents.RaiseLog(SpellRules.CheckMessage(check, caster, spell));
                return false;
            }

            PartyMember healTarget = null;
            if (spell.targeting == SpellTargeting.InjuredAlly)
            {
                healTarget = party.MostInjuredMember();
                if (healTarget == null)
                {
                    CombatEvents.RaiseLog("Nobody needs healing.");
                    return false;
                }
            }

            // Committed from here on.
            caster.TrySpendSpellPoints(spell.spellPointCost);
            int rank = caster.SpellPower(spell);
            float extraPresentation = 0f;
            CombatEvents.RaiseSpellCast();

            switch (spell.targeting)
            {
                case SpellTargeting.Projectile:
                case SpellTargeting.ProjectileBurst:
                    extraPresentation = LaunchBolt(caster, spell, rank);
                    break;
                case SpellTargeting.Enemy:
                    CastAtEnemy(caster, spell, rank);
                    break;
                case SpellTargeting.InjuredAlly:
                    CastOnAlly(caster, spell, rank, healTarget);
                    break;
                case SpellTargeting.Party:
                    CastOnParty(caster, spell, rank);
                    break;
            }

            caster.BeginRecovery(caster.SpellRecoveryTime(spell));

            if (IsTurnBased)
            {
                var turns = CombatTurnManager.Instance;
                if (turns != null) turns.CompletePartyAction(extraPresentation);
            }
            else
            {
                party.SelectNextReadyMember();
            }
            return true;
        }

        private bool IsValidTarget(MonsterHealth target, SpellDefinition spell, out string reason)
        {
            reason = null;
            if (target == null || target.IsDead) { reason = "no target"; return false; }
            if (targeting.HorizontalDistanceTo(target) > spell.range) { reason = $"{target.DisplayName} is out of range"; return false; }
            if (!targeting.HasLineOfSight(target)) { reason = $"can't see {target.DisplayName}"; return false; }
            return true;
        }

        private Vector3 EyePosition => eye != null ? eye.transform.position : transform.position + Vector3.up * 0.6f;
        private Vector3 EyeForward => eye != null ? eye.transform.forward : transform.forward;

        /// <summary>Launches a bolt; damage lands when it arrives. Returns the flight time.</summary>
        private float LaunchBolt(PartyMember caster, SpellDefinition spell, int rank)
        {
            var target = targeting.CurrentTarget;
            bool valid = IsValidTarget(target, spell, out string reason);
            Vector3 from = party.ProjectileOrigin(caster, eye != null ? eye.transform : null, 0.15f);
            Vector3 to;
            if (valid)
            {
                to = targeting.AimPoint(target);
            }
            else
            {
                // Into the dark: fly straight ahead until something solid or the end of the spell's range.
                to = Physics.Raycast(EyePosition, EyeForward, out RaycastHit hit, spell.range, targeting.blockingLayers, QueryTriggerInteraction.Ignore)
                    ? hit.point
                    : EyePosition + EyeForward * spell.range;
                CombatEvents.RaiseAttackMissed();
                CombatEvents.RaiseLog($"{caster.Name} casts {spell.DisplayName} into the dark ({reason}).");
            }

            float flight = Vector3.Distance(from, to) / Mathf.Max(0.1f, spell.projectileSpeed);
            int amount = SpellRules.RollAmount(GameRandom.Source, spell, rank);
            bool burst = spell.targeting == SpellTargeting.ProjectileBurst;
            string casterName = caster.Name;

            SpellProjectile.Launch(from, to, flight, spell.color, burst ? spell.radius : 0f, () =>
            {
                if (burst) Burst(casterName, spell, to, amount);
                else if (valid)
                {
                    if (target != null && !target.IsDead)
                    {
                        target.Provoked = true;
                        int dealt = target.Resisted(amount, spell.damageType);
                        CombatEvents.RaiseLog($"{casterName}'s {spell.DisplayName} hits {target.DisplayName} for {dealt}.");
                        target.TakeDamage(dealt);
                    }
                    else CombatEvents.RaiseLog($"{casterName}'s {spell.DisplayName} finds nothing left to hit.");
                }
            });
            return flight;
        }

        private static void Burst(string casterName, SpellDefinition spell, Vector3 center, int amount)
        {
            // Copy first: damage can kill and change the living list.
            var victims = new System.Collections.Generic.List<MonsterHealth>();
            foreach (var monster in MonsterHealth.Living)
            {
                if (monster == null || monster.IsDead) continue;
                var c = monster.GetComponent<Collider>();
                Vector3 point = c != null && c.enabled ? c.ClosestPoint(center) : monster.transform.position;
                if (Vector3.Distance(point, center) <= spell.radius) victims.Add(monster);
            }

            if (victims.Count == 0)
            {
                CombatEvents.RaiseLog($"{casterName}'s {spell.DisplayName} bursts harmlessly.");
                return;
            }
            CombatEvents.RaiseLog($"{casterName}'s {spell.DisplayName} engulfs {victims.Count} {(victims.Count == 1 ? "foe" : "foes")} for {amount}.");
            foreach (var monster in victims) monster.TakeTypedDamage(amount, spell.damageType);
        }

        private void CastAtEnemy(PartyMember caster, SpellDefinition spell, int rank)
        {
            var target = targeting.CurrentTarget;
            if (!IsValidTarget(target, spell, out string reason))
            {
                CombatEvents.RaiseAttackMissed();
                CombatEvents.RaiseLog($"{caster.Name}'s {spell.DisplayName} fizzles ({reason}).");
                return;
            }

            target.Provoked = true;
            switch (spell.effect)
            {
                case SpellEffect.Weaken:
                    float duration = SpellRules.Duration(spell, rank);
                    target.ApplyWeaken(spell.damageMultiplier, duration);
                    CombatEvents.RaiseLog($"{caster.Name} casts {spell.DisplayName}: {target.DisplayName} is weakened for {duration:0} s.");
                    break;
                case SpellEffect.Damage:
                    int amount = SpellRules.RollAmount(GameRandom.Source, spell, rank);
                    int dealt = target.Resisted(amount, spell.damageType);
                    CombatEvents.RaiseLog($"{caster.Name}'s {spell.DisplayName} strikes {target.DisplayName} for {dealt}.");
                    target.TakeDamage(dealt);
                    break;
                default:
                    CombatEvents.RaiseLog($"{spell.DisplayName} has no effect on {target.DisplayName}.");
                    break;
            }
        }

        private void CastOnAlly(PartyMember caster, SpellDefinition spell, int rank, PartyMember target)
        {
            int healed = target.Heal(SpellRules.RollAmount(GameRandom.Source, spell, rank));
            CombatEvents.RaiseLog(target == caster
                ? $"{caster.Name} casts {spell.DisplayName} and recovers {healed} HP."
                : $"{caster.Name} casts {spell.DisplayName}: {target.Name} recovers {healed} HP.");
        }

        private void CastOnParty(PartyMember caster, SpellDefinition spell, int rank)
        {
            float duration = SpellRules.Duration(spell, rank);
            float magnitude = SpellRules.Magnitude(spell, rank);
            party.ApplyEffect(spell, duration, magnitude);
            CombatEvents.RaiseLog($"{caster.Name} casts {spell.DisplayName} ({SpellRules.DescribeEffect(spell, rank)}).");
        }

        // ---------------------------------------------------------------- light

        private void UpdateLight()
        {
            float intensity = party.EffectMagnitude(SpellEffect.Light);
            if (intensity <= 0f)
            {
                if (partyLight != null) partyLight.enabled = false;
                return;
            }

            if (partyLight == null)
            {
                var go = new GameObject("Party Light");
                go.transform.SetParent(eye != null ? eye.transform : transform, false);
                go.transform.localPosition = new Vector3(0f, 0.3f, 0.2f);
                partyLight = go.AddComponent<Light>();
                partyLight.type = LightType.Point;
                partyLight.shadows = LightShadows.None;
            }
            partyLight.enabled = true;
            partyLight.range = lightRange;
            partyLight.color = lightColor;
            partyLight.intensity = intensity;
        }
    }
}
