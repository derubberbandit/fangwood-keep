using System.Collections;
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

            // Party first for exact ties. The first advance recruits aware monsters.
            var party = PartyManager.Instance;
            if (party != null) timeline.Begin(party.Members);
            else timeline.Clear();
            Debug.Log("Turn-based initiative begins.");
            if (ProjectileFlight.AnyPending) StartCoroutine(PresentationBeat(0f));
            else AdvanceToNextActor();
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

            RefreshEncounter(party);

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

        private void RefreshEncounter(PartyManager party)
        {
            // Dead and disabled monsters may already be absent from Living.
            for (int i = timeline.Actors.Count - 1; i >= 0; i--)
                if (timeline.Actors[i] is MonsterAI ai && !ai.CanAct) timeline.Remove(ai);

            foreach (var monster in MonsterHealth.Living)
            {
                var ai = monster.GetComponent<MonsterAI>();
                if (ai == null) continue;
                // Add is idempotent. Only newcomers get an initial reaction delay.
                if (ai.IsAwareOfParty(party)) timeline.Add(ai);
                else timeline.Remove(ai);
            }
        }

        private IEnumerator PresentationBeat(float seconds)
        {
            waitingForPresentation = true;
            // Impacts resolve before the next turn, even when switching from real time mid-flight.
            while (ProjectileFlight.AnyPending) yield return null;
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
        /// recovery was set. Any outstanding flight resolves before the presentation beat.
        /// </summary>
        public void CompletePartyAction()
        {
            if (CurrentPartyMember == null) return;
            CurrentPartyMember = null;
            StartCoroutine(PresentationBeat(actionPresentationDelay));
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
