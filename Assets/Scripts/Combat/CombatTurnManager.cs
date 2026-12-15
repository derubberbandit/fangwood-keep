using System.Collections;
using System.Collections.Generic;
using Fangwood.Core;
using Fangwood.Monsters;
using Fangwood.Party;
using UnityEngine;

namespace Fangwood.Combat
{
    /// <summary>
    /// Runs turn-based mode on a continuous initiative timeline (see InitiativeTimeline).
    ///
    /// Order and pacing are separate on purpose:
    /// - InitiativeTimeline decides WHO acts next from Reaction/Recovery times.
    /// - This component decides WHEN the player sees it: after each action it waits a real-time
    ///   presentation beat, and it waits for animated actions (monster walks) to finish.
    /// Holding A therefore auto-submits party attacks at a readable pace instead of instantly.
    /// </summary>
    public class CombatTurnManager : MonoBehaviour
    {
        public static CombatTurnManager Instance { get; private set; }

        [Header("Presentation pacing (real seconds; never affects initiative order)")]
        [Tooltip("Pause after an attack or wait before the next actor goes.")]
        [Min(0f)] public float actionPresentationDelay = 0.45f;
        [Tooltip("Short settling pause after an animated monster move finishes.")]
        [Min(0f)] public float movementEndDelay = 0.12f;

        private readonly InitiativeTimeline timeline = new InitiativeTimeline();
        private MonsterAI waitingForMonster;
        private bool waitingForPresentation;

        public bool IsWaitingForPartyInput => CurrentPartyMember != null;
        public PartyMember CurrentPartyMember { get; private set; }
        public string CurrentActorName { get; private set; } = "";
        public float TimelineClock => timeline.Clock;

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnEnable()
        {
            if (GameModeManager.Instance != null) GameModeManager.Instance.ModeChanged += OnModeChanged;
        }

        private void Start()
        {
            // GameModeManager may wake after us; subscribe here as well (guarded against doubles).
            if (GameModeManager.Instance != null)
            {
                GameModeManager.Instance.ModeChanged -= OnModeChanged;
                GameModeManager.Instance.ModeChanged += OnModeChanged;
                if (GameModeManager.Instance.IsTurnBased) BeginTurnBased();
            }
        }

        private void OnDisable()
        {
            if (GameModeManager.Instance != null) GameModeManager.Instance.ModeChanged -= OnModeChanged;
        }

        private void OnModeChanged(GameMode mode)
        {
            if (mode == GameMode.TurnBased) BeginTurnBased();
            else EndTurnBased();
        }

        private void BeginTurnBased()
        {
            StopAllCoroutines();
            waitingForMonster = null;
            waitingForPresentation = false;
            CurrentPartyMember = null;

            var combatants = new List<ICombatant>();
            var party = PartyManager.Instance;
            if (party != null) combatants.AddRange(party.Members);   // party first: wins exact ties
            foreach (var monster in MonsterHealth.Living)
            {
                var ai = monster.GetComponent<MonsterAI>();
                if (ai != null && ai.CanAct) combatants.Add(ai);
            }

            // Nobody starts ready: everyone is placed at their Reaction Time.
            timeline.Begin(combatants);
            Debug.Log("Turn-based initiative begins.");
            AdvanceToNextActor();
        }

        private void EndTurnBased()
        {
            StopAllCoroutines();
            timeline.Clear();
            waitingForMonster = null;
            waitingForPresentation = false;
            CurrentPartyMember = null;
            CurrentActorName = "";
        }

        private bool InTurnBased => GameModeManager.Instance != null && GameModeManager.Instance.IsTurnBased;

        private void AdvanceToNextActor()
        {
            if (!InTurnBased || waitingForMonster != null || waitingForPresentation || CurrentPartyMember != null) return;

            var party = PartyManager.Instance;
            if (party == null || party.IsDefeated)
            {
                CurrentActorName = "PARTY DEFEATED";
                return;
            }

            AddMonstersThatJoined();
            PruneDestroyedMonsters();

            float clockBefore = timeline.Clock;
            var next = timeline.NextReady();
            // Timed effects (spell durations) follow initiative time in turn-based mode.
            GameClock.Advance(timeline.Clock - clockBefore);
            if (next == null)
            {
                CurrentActorName = "";
                return;
            }

            CurrentActorName = next.CombatName;

            if (next is PartyMember member)
            {
                CurrentPartyMember = member;
                party.SelectMember(member);
                return; // wait for PlayerAttack to submit an action
            }

            if (next is MonsterAI monster)
            {
                bool finished = monster.TakeTurnBasedAction();
                if (finished) StartCoroutine(PresentationBeat(actionPresentationDelay));
                else waitingForMonster = monster; // CompleteMonsterAction resumes us
            }
        }

        private void AddMonstersThatJoined()
        {
            foreach (var monster in MonsterHealth.Living)
            {
                var ai = monster.GetComponent<MonsterAI>();
                if (ai == null || !ai.CanAct) continue;
                bool known = false;
                foreach (var actor in timeline.Actors)
                    if (ReferenceEquals(actor, ai)) { known = true; break; }
                if (!known) timeline.Add(ai);
            }
        }

        private void PruneDestroyedMonsters()
        {
            for (int i = timeline.Actors.Count - 1; i >= 0; i--)
                if (timeline.Actors[i] is MonsterAI ai && ai == null) timeline.Remove(ai);
        }

        private IEnumerator PresentationBeat(float seconds)
        {
            waitingForPresentation = true;
            // Even a zero delay waits one frame, so two visible actions never resolve in the same frame.
            if (seconds > 0f) yield return new WaitForSeconds(seconds);
            else yield return null;
            waitingForPresentation = false;
            AdvanceToNextActor();
        }

        /// <summary>Called by MonsterAI when its animated turn move has finished.</summary>
        public void CompleteMonsterAction(MonsterAI monster)
        {
            if (waitingForMonster == null || monster != waitingForMonster) return;
            waitingForMonster = null;
            if (InTurnBased) StartCoroutine(PresentationBeat(movementEndDelay));
        }

        /// <summary>
        /// Called by PlayerAttack / SpellCaster after the current party member committed an action and its
        /// recovery was set. Starts the presentation beat before the next actor. extraPresentation adds real
        /// seconds for actions that take visible time to resolve (a spell bolt in flight); it never changes order.
        /// </summary>
        public void CompletePartyAction(float extraPresentation = 0f)
        {
            if (CurrentPartyMember == null) return;
            CurrentPartyMember = null;
            StartCoroutine(PresentationBeat(actionPresentationDelay + Mathf.Max(0f, extraPresentation)));
        }

        /// <summary>The current party member passes: they still spend their base recovery.</summary>
        public void WaitCurrentPartyMember()
        {
            var member = CurrentPartyMember;
            if (member == null) return;
            member.BeginRecovery(member.BaseRecoveryTime);
            CombatEvents.RaiseLog($"{member.Name} waits.");
            CompletePartyAction();
        }
    }
}
