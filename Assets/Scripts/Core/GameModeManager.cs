using System;
using UnityEngine;

namespace Fangwood.Core
{
    public enum GameMode { RealTime, TurnBased }

    /// <summary>Owns Real Time / Turn Based state. The ToggleTurnBased action (Enter) flips it.</summary>
    public class GameModeManager : MonoBehaviour
    {
        public static GameModeManager Instance { get; private set; }

        public GameMode CurrentMode { get; private set; } = GameMode.RealTime;
        public bool IsTurnBased => CurrentMode == GameMode.TurnBased;

        /// <summary>Raised after the mode changes.</summary>
        public event Action<GameMode> ModeChanged;

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Update()
        {
            var input = GameInput.Instance;
            if (input != null && input.WasPressed(input.ToggleTurnBased))
                SetMode(IsTurnBased ? GameMode.RealTime : GameMode.TurnBased);

            // Real Time: timed effects run on the frame clock. Turn Based: CombatTurnManager advances GameClock.
            if (!IsTurnBased) GameClock.Advance(Time.deltaTime);
        }

        public void SetMode(GameMode mode)
        {
            if (mode == CurrentMode) return;
            CurrentMode = mode;
            Debug.Log(mode == GameMode.TurnBased ? "TURN BASED MODE: ON" : "TURN BASED MODE: OFF");
            ModeChanged?.Invoke(mode);
        }
    }
}
