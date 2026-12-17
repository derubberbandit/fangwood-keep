using System;
using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Items;
using Fangwood.Monsters;
using UnityEngine;

namespace Fangwood.Party
{
    [Serializable]
    public class PartyMemberSetup
    {
        public string name = "Adventurer";
        public CharacterClassDefinition characterClass;
        [Tooltip("Extra unspent skill points at the start (testing convenience).")]
        [Min(0)] public int bonusSkillPoints;
    }

    /// <summary>A timed spell effect on the whole party, such as Stone Ward (AC) or Wisp Light.</summary>
    public class PartyEffect
    {
        public SpellDefinition Spell { get; }
        public float Remaining { get; internal set; }
        public float Magnitude { get; }
        public SpellEffect Kind => Spell.effect;

        public PartyEffect(SpellDefinition spell, float remaining, float magnitude)
        {
            Spell = spell;
            Remaining = remaining;
            Magnitude = magnitude;
        }
    }

    /// <summary>
    /// The four-character party: selection, real-time recovery, incoming damage, XP and gold.
    /// Lives on the party rig (the object that moves). Other systems listen to its events
    /// rather than being called from here.
    /// </summary>
    public class PartyManager : MonoBehaviour
    {
        public static PartyManager Instance { get; private set; }

        [Tooltip("Who is in the party at the start. Each entry needs a class asset.")]
        public PartyMemberSetup[] startingParty = new PartyMemberSetup[4];

        [Header("Breaking equipment")]
        [Tooltip("Chance (%) that one equipped item breaks when a member dies.")]
        [Range(0f, 100f)] public float breakOnDeathPercent = 50f;
        [Tooltip("A single hit at least this fraction of max HP counts as heavy.")]
        [Range(0.05f, 1f)] public float heavyHitFraction = 0.35f;
        [Tooltip("Chance (%) that one equipped item breaks on a heavy hit.")]
        [Range(0f, 100f)] public float breakOnHeavyHitPercent = 10f;

        [Header("Projectiles")]
        [Tooltip("Width in metres across which arrows and spell bolts leave the party, matching the portrait row: " +
                 "the first member shoots from the left end, the last from the right. 0 = everyone from the centre.")]
        [Min(0f)] public float projectileSpread = 0.8f;

        [SerializeField, Min(0)] private int gold;

        private readonly List<PartyMember> members = new List<PartyMember>();
        private readonly List<PartyEffect> effects = new List<PartyEffect>();

        /// <summary>Active timed party effects. Durations run on GameClock.</summary>
        public IReadOnlyList<PartyEffect> Effects => effects;
        /// <summary>Raised when a party effect starts, is replaced or runs out.</summary>
        public event Action EffectsChanged;

        public IReadOnlyList<PartyMember> Members => members;

        /// <summary>
        /// Sideways offset (metres, + = right) for a member's projectiles: evenly spread across projectileSpread in
        /// portrait-row order. 0 for a lone member or one not in the party.
        /// </summary>
        public static float LaunchOffset(int index, int count, float spread) =>
            count <= 1 || index < 0 || index >= count ? 0f : spread * (index / (float)(count - 1) - 0.5f);

        /// <summary>Where a member's arrow or spell bolt starts: just in front of and below the eye, shifted to their place in the row.</summary>
        public Vector3 ProjectileOrigin(PartyMember member, Transform eye, float drop)
        {
            Transform view = eye != null ? eye : transform;
            Vector3 origin = eye != null ? eye.position : transform.position + Vector3.up * 0.6f;
            float side = LaunchOffset(members.IndexOf(member), members.Count, projectileSpread);
            return origin + view.forward * 0.4f + view.right * side + Vector3.down * drop;
        }
        public int ActiveMemberIndex { get; private set; }
        public PartyMember ActiveMember => ActiveMemberIndex >= 0 && ActiveMemberIndex < members.Count ? members[ActiveMemberIndex] : null;
        public bool IsDefeated { get; private set; }
        public int Gold => gold;

        /// <summary>(member index, damage)</summary>
        public event Action<int, int> MemberDamaged;
        /// <summary>(member index, new level)</summary>
        public event Action<int, int> MemberLeveledUp;
        /// <summary>(total XP awarded, number of members who shared it)</summary>
        public event Action<int, int> ExperienceAwarded;
        public event Action PartyDefeated;
        public event Action<int> GoldChanged;

        private void Awake()
        {
            Instance = this;
            BuildParty();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnEnable()
        {
            MonsterHealth.AnyDied += OnMonsterDied;
            GameClock.Advanced += TickEffects;
        }

        private void OnDisable()
        {
            MonsterHealth.AnyDied -= OnMonsterDied;
            GameClock.Advanced -= TickEffects;
        }

        private void OnMonsterDied(MonsterHealth monster)
        {
            var definition = monster.definition;
            if (definition == null) return;
            AwardExperience(definition.experience);
            // Gold and items are dropped as a loot pile by Items.LootManager.
        }

        private void BuildParty()
        {
            members.Clear();
            foreach (var setup in startingParty)
            {
                if (setup == null || setup.characterClass == null) continue;
                var member = new PartyMember(setup.name, setup.characterClass);
                member.Skills.AddPoints(setup.bonusSkillPoints);
                members.Add(member);
            }

            if (members.Count == 0)
                Debug.LogError("PartyManager: no party members configured (each needs a class asset).", this);

            ActiveMemberIndex = 0;
            IsDefeated = false;
        }

        /// <summary>Replaces the party (used by save/load).</summary>
        public void SetMembers(IEnumerable<PartyMember> newMembers, int newGold)
        {
            members.Clear();
            foreach (var member in newMembers)
                if (member != null) members.Add(member);
            gold = Mathf.Max(0, newGold);
            ActiveMemberIndex = 0;
            IsDefeated = members.TrueForAll(m => m.IsDead);
            OnEffectsChanged(); // new members pick up the party's AC effects
            GoldChanged?.Invoke(gold);
        }

        private void Update()
        {
            // Real time: recovery counts down with the clock. Turn based: the initiative timeline moves it.
            var mode = GameModeManager.Instance;
            if (mode == null || !mode.IsTurnBased)
                AdvanceRecovery(Time.deltaTime);
        }

        public void AdvanceRecovery(float seconds)
        {
            foreach (var member in members) member.AdvanceRecovery(seconds);
        }

        // ---------- selection ----------

        public void SelectMember(int index)
        {
            if (index < 0 || index >= members.Count || members[index].IsDead) return;
            ActiveMemberIndex = index;
        }

        public void SelectMember(PartyMember member) => SelectMember(members.IndexOf(member));

        /// <summary>
        /// Portrait click: makes the member active only if they are ready to act (alive and recovered).
        /// False (selection unchanged) otherwise.
        /// </summary>
        public bool TrySelectReadyMember(int index)
        {
            if (index < 0 || index >= members.Count || !members[index].IsReady) return false;
            ActiveMemberIndex = index;
            return true;
        }

        /// <summary>Moves selection to the next ready member after the current one. False if none is ready.</summary>
        public bool SelectNextReadyMember()
        {
            for (int offset = 1; offset <= members.Count; offset++)
            {
                int index = (ActiveMemberIndex + offset) % members.Count;
                if (members[index].IsReady)
                {
                    ActiveMemberIndex = index;
                    return true;
                }
            }
            return false;
        }

        private void SelectNextLivingMember()
        {
            for (int offset = 1; offset <= members.Count; offset++)
            {
                int index = (ActiveMemberIndex + offset) % members.Count;
                if (!members[index].IsDead)
                {
                    ActiveMemberIndex = index;
                    return;
                }
            }
        }

        // ---------- combat ----------

        /// <summary>Weighted random living member for a monster to attack (class targetWeight). -1 if none.</summary>
        public int ChooseMonsterTarget(IRandomSource random)
        {
            int total = 0;
            foreach (var member in members)
                if (!member.IsDead) total += Mathf.Max(1, member.TargetWeight);
            if (total <= 0) return -1;

            int roll = random.Range(0, total);
            for (int i = 0; i < members.Count; i++)
            {
                if (members[i].IsDead) continue;
                roll -= Mathf.Max(1, members[i].TargetWeight);
                if (roll < 0) return i;
            }
            return -1;
        }

        public void DamageMember(int index, int damage)
        {
            if (IsDefeated || index < 0 || index >= members.Count) return;
            var member = members[index];
            if (member.IsDead) return;

            bool heavy = damage >= Mathf.CeilToInt(member.MaxHitPoints * heavyHitFraction);
            member.TakeDamage(damage);
            Debug.Log($"{member.Name} takes {damage} damage. HP {member.CurrentHitPoints}/{member.MaxHitPoints}");
            MemberDamaged?.Invoke(index, damage);

            // Gear can break on death and on very heavy blows.
            float breakChance = member.IsDead ? breakOnDeathPercent : heavy ? breakOnHeavyHitPercent : 0f;
            if (breakChance > 0f && GameRandom.Source.Value() * 100f < breakChance) BreakEquipment(index);

            if (member.IsDead && index == ActiveMemberIndex)
                SelectNextLivingMember();

            if (members.TrueForAll(m => m.IsDead))
            {
                IsDefeated = true;
                Debug.Log("THE PARTY HAS FALLEN.");
                PartyDefeated?.Invoke();
            }
        }

        /// <summary>Splits XP evenly between living members (remainder to the first ones).</summary>
        public void AwardExperience(int total)
        {
            if (total <= 0) return;
            var living = members.FindAll(m => !m.IsDead);
            if (living.Count == 0) return;

            int share = total / living.Count;
            int remainder = total % living.Count;
            foreach (var member in living)
            {
                int amount = share + (remainder-- > 0 ? 1 : 0);
                int levels = member.AddExperience(amount);
                if (levels > 0)
                {
                    Debug.Log($"{member.Name} reaches level {member.Level}!");
                    MemberLeveledUp?.Invoke(members.IndexOf(member), member.Level);
                }
            }
            ExperienceAwarded?.Invoke(total, living.Count);
        }

        /// <summary>The living member missing the largest share of HP, or null if nobody is hurt.</summary>
        public PartyMember MostInjuredMember()
        {
            PartyMember best = null;
            float bestFraction = 1f;
            foreach (var member in members)
            {
                if (member.IsDead || member.CurrentHitPoints >= member.MaxHitPoints) continue;
                float fraction = (float)member.CurrentHitPoints / Mathf.Max(1, member.MaxHitPoints);
                if (best == null || fraction < bestFraction)
                {
                    best = member;
                    bestFraction = fraction;
                }
            }
            return best;
        }

        // ---------- timed party effects ----------

        /// <summary>Starts a party effect. Casting the same spell again replaces (refreshes) it.</summary>
        public void ApplyEffect(SpellDefinition spell, float duration, float magnitude)
        {
            if (spell == null || duration <= 0f) return;
            effects.RemoveAll(e => e.Spell == spell);
            effects.Add(new PartyEffect(spell, duration, magnitude));
            OnEffectsChanged();
        }

        /// <summary>Replaces all effects (save/load).</summary>
        public void SetEffects(IEnumerable<PartyEffect> restored)
        {
            effects.Clear();
            if (restored != null)
                foreach (var effect in restored)
                    if (effect != null && effect.Spell != null && effect.Remaining > 0f) effects.Add(effect);
            OnEffectsChanged();
        }

        /// <summary>Strongest active magnitude of a kind (effects of one kind don't stack), 0 if none.</summary>
        public float EffectMagnitude(SpellEffect kind)
        {
            float best = 0f;
            foreach (var effect in effects)
                if (effect.Kind == kind && effect.Magnitude > best) best = effect.Magnitude;
            return best;
        }

        private void TickEffects(float seconds)
        {
            foreach (var member in members) member.TickRegeneration(seconds);
            if (effects.Count == 0) return;
            bool expired = false;
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                effects[i].Remaining -= seconds;
                if (effects[i].Remaining > 0f) continue;
                CombatEvents.RaiseLog($"{effects[i].Spell.DisplayName} fades.");
                effects.RemoveAt(i);
                expired = true;
            }
            if (expired) OnEffectsChanged();
        }

        private void OnEffectsChanged()
        {
            int armor = Mathf.RoundToInt(EffectMagnitude(SpellEffect.ArmorClass));
            foreach (var member in members) member.TemporaryArmorClass = armor;
            EffectsChanged?.Invoke();
        }

        /// <summary>
        /// Puts an item in a backpack: the active member's first, then the others in party order.
        /// Returns who took it, or null if nobody has room.
        /// </summary>
        public PartyMember GiveItem(ItemInstance item)
        {
            if (item == null || members.Count == 0) return null;
            for (int offset = 0; offset < members.Count; offset++)
            {
                var member = members[(Mathf.Max(0, ActiveMemberIndex) + offset) % members.Count];
                if (member.Inventory.TryAdd(item))
                {
                    TryIdentify(item, true);
                    return member;
                }
            }
            return null;
        }

        /// <summary>Gives a fresh, plain copy of an item.</summary>
        public PartyMember GiveItem(ItemDefinition item) => item != null ? GiveItem(new ItemInstance(item)) : null;

        // ---------- identify, break, repair ----------

        /// <summary>The best Appraisal (identify) or Repair power among living members, and who has it.</summary>
        public int BestSkillPower(string skillId, out PartyMember who, SkillMastery minimum = SkillMastery.None)
        {
            who = null;
            int best = 0;
            foreach (var member in members)
            {
                if (member.IsDead) continue;
                int power = member.SkillPowerById(skillId, minimum);
                if (power > best) { best = power; who = member; }
            }
            return best;
        }

        /// <summary>Identifies the item if the party's best Appraisal is enough. Deterministic: try again after training.</summary>
        public bool TryIdentify(ItemInstance item, bool log)
        {
            if (item == null || item.Identified) return false;
            int power = BestSkillPower(ItemRules.AppraisalSkillId, out var who,
                item.Definition.IsUnique ? SkillMastery.Master : SkillMastery.None);
            if (!ItemRules.CanIdentify(item, power)) return false;
            item.Identified = true;
            foreach (var member in members) if (member.IsEquipped(item)) member.EquipmentChanged();
            if (log) CombatEvents.RaiseLog($"{who.Name} identifies the {item.Name}.");
            return true;
        }

        /// <summary>Repairs the item if the party's best Repair is enough.</summary>
        public bool TryRepair(ItemInstance item, bool log)
        {
            if (item == null || !item.Broken) return false;
            int power = BestSkillPower(ItemRules.RepairSkillId, out var who);
            if (!ItemRules.CanRepair(item, power)) return false;
            item.Broken = false;
            foreach (var member in members) if (member.IsEquipped(item)) member.EquipmentChanged();
            if (log) CombatEvents.RaiseLog($"{who.Name} repairs the {item.Name}.");
            return true;
        }

        /// <summary>Identifies and repairs everything the party's skills allow (opening the inventory does this).</summary>
        public void IdentifyAndRepairAll()
        {
            foreach (var member in members)
                foreach (var item in new List<ItemInstance>(member.AllItems()))
                {
                    TryIdentify(item, true);
                    TryRepair(item, true);
                }
        }

        /// <summary>Breaks a random equipped item of one member and logs it. Used by monster attacks and heavy hits.</summary>
        public ItemInstance BreakEquipment(int index)
        {
            if (index < 0 || index >= members.Count) return null;
            var member = members[index];
            var broken = member.BreakRandomEquipped(GameRandom.Source);
            if (broken != null) CombatEvents.RaiseLog($"{member.Name}'s {broken.Name} breaks!");
            return broken;
        }

        public bool OwnsMember(PartyMember member) => member != null && members.Contains(member);

        public bool TrySpendGold(int amount)
        {
            if (amount <= 0 || amount > gold) return false;
            gold -= amount;
            GoldChanged?.Invoke(gold);
            return true;
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            gold = (int)Math.Min((long)gold + amount, int.MaxValue);
            GoldChanged?.Invoke(gold);
        }
    }
}
