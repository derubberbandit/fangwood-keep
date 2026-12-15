using System;
using UnityEngine;

namespace Fangwood.Core
{
    /// <summary>
    /// Game time for timed effects (spell durations). In Real Time it follows the frame clock (GameModeManager
    /// advances it); in Turn Based it moves only when the initiative timeline moves (CombatTurnManager advances it),
    /// so a buff lasts the same amount of combat time in either mode.
    /// </summary>
    public static class GameClock
    {
        /// <summary>Seconds of game time that just passed.</summary>
        public static event Action<float> Advanced;

        public static void Advance(float seconds)
        {
            if (seconds > 0f) Advanced?.Invoke(seconds);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Advanced = null;
    }

    /// <summary>
    /// Counted pause for menus (spellbook, skills): Real Time stops while any menu is open.
    /// Pair every Push with a Pop.
    /// </summary>
    public static class GamePause
    {
        private static int count;
        public static bool IsPaused => count > 0;

        public static void Push()
        {
            count++;
            Time.timeScale = 0f;
        }

        public static void Pop()
        {
            count = Mathf.Max(0, count - 1);
            if (count == 0) Time.timeScale = 1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            count = 0;
            Time.timeScale = 1f;
        }
    }
}
