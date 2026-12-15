using UnityEngine;

namespace Fangwood.Combat
{
    internal static class CombatEventsReset
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => CombatEvents.ResetAll();
    }
}
