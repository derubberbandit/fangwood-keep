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
        /// <summary>A party member shot a ranged weapon (hit, miss or air).</summary>
        public static event Action PartyShot;
        /// <summary>An attack (either side) missed or hit nothing.</summary>
        public static event Action AttackMissed;
        /// <summary>A monster committed an attack.</summary>
        public static event Action MonsterAttackSwung;
        /// <summary>A party member cast a spell (SP spent, recovery started).</summary>
        public static event Action SpellCast;
        /// <summary>A line for the on-screen combat log.</summary>
        public static event Action<string> Log;

        public static void RaisePartyAttackSwung() => PartyAttackSwung?.Invoke();
        public static void RaisePartyShot() => PartyShot?.Invoke();
        public static void RaiseAttackMissed() => AttackMissed?.Invoke();
        public static void RaiseMonsterAttackSwung() => MonsterAttackSwung?.Invoke();
        public static void RaiseSpellCast() => SpellCast?.Invoke();
        public static void RaiseLog(string message) => Log?.Invoke(message);

        /// <summary>Called on domain reload / play start so stale editor subscribers don't linger.</summary>
        public static void ResetAll()
        {
            PartyAttackSwung = null;
            PartyShot = null;
            AttackMissed = null;
            MonsterAttackSwung = null;
            SpellCast = null;
            Log = null;
        }
    }
}
