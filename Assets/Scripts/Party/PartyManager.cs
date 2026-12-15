using System;
using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Monsters;
using UnityEngine;

namespace Fangwood.Party
{
    [Serializable]
    public class PartyMemberSetup
    {
        public string name = "Adventurer";
        public CharacterClassDefinition characterClass;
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

        [SerializeField, Min(0)] private int gold;

        private readonly List<PartyMember> members = new List<PartyMember>();

        public IReadOnlyList<PartyMember> Members => members;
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

        private void OnEnable() => MonsterHealth.AnyDied += OnMonsterDied;
        private void OnDisable() => MonsterHealth.AnyDied -= OnMonsterDied;

        private void OnMonsterDied(MonsterHealth monster)
        {
            var definition = monster.definition;
            if (definition == null) return;
            AwardExperience(definition.experience);
            if (definition.goldMax > 0)
                AddGold(GameRandom.Source.Range(definition.goldMin, definition.goldMax + 1));
        }

        private void BuildParty()
        {
            members.Clear();
            foreach (var setup in startingParty)
            {
                if (setup == null || setup.characterClass == null) continue;
                members.Add(new PartyMember(setup.name, setup.characterClass));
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

            member.TakeDamage(damage);
            Debug.Log($"{member.Name} takes {damage} damage. HP {member.CurrentHitPoints}/{member.MaxHitPoints}");
            MemberDamaged?.Invoke(index, damage);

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

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            gold = (int)Math.Min((long)gold + amount, int.MaxValue);
            GoldChanged?.Invoke(gold);
        }
    }
}
