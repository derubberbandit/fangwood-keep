using System;
using UnityEngine;

namespace Fangwood.Combat
{
    /// <summary>Track unresolved attacks, independently of any cosmetic flash after impact.</summary>
    public abstract class ProjectileFlight : MonoBehaviour
    {
        private static int pending;
        public static bool AnyPending => pending > 0;
        private Vector3 origin, destination;
        private float duration, elapsed;
        private Action impact;
        private bool flying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetFlights() => pending = 0;

        protected void BeginFlight(Vector3 from, Vector3 to, float seconds, Action onArrive)
        {
            origin = from;
            destination = to;
            duration = Mathf.Max(0.01f, seconds);
            impact = onArrive;
            flying = true;
            pending++;
        }

        protected bool Arrived()
        {
            if (!flying) return true;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.position = Vector3.Lerp(origin, destination, t);
            if (t < 1f) return false;

            try { impact?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
            finally { EndFlight(); }
            return true;
        }

        protected void OnDisable() => EndFlight();

        private void EndFlight()
        {
            if (!flying) return;
            flying = false;
            impact = null;
            pending--;
        }
    }
}
