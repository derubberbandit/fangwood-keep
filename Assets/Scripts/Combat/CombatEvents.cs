using System;

namespace Fangwood.Combat
{
    /// <summary>
    /// Presentation-only combat notifications (sounds, flashes, log lines). Gameplay never depends on
    /// anyone listening. Monster/party damage and death have their own events on those components.
    /// </summary>
    public static class CombatEvents
    {
        /// <summary>A party member committed an attack (hit, miss or air).</summary>
        public static event Action PartyAttackSwung;
        /// <summary>An attack (either side) missed or hit nothing.</summary>
        public static event Action AttackMissed;
        /// <summary>A monster committed an attack.</summary>
        public static event Action MonsterAttackSwung;
        /// <summary>A line for the on-screen combat log.</summary>
        public static event Action<string> Log;

        public static void RaisePartyAttackSwung() => PartyAttackSwung?.Invoke();
        public static void RaiseAttackMissed() => AttackMissed?.Invoke();
        public static void RaiseMonsterAttackSwung() => MonsterAttackSwung?.Invoke();
        public static void RaiseLog(string message) => Log?.Invoke(message);

        /// <summary>Called on domain reload / play start so stale editor subscribers don't linger.</summary>
        public static void ResetAll()
        {
            PartyAttackSwung = null;
            AttackMissed = null;
            MonsterAttackSwung = null;
            Log = null;
        }
    }
}
