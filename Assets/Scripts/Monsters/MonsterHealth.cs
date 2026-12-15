using System;
using System.Collections;
using System.Collections.Generic;
using Fangwood.Data;
using UnityEngine;

namespace Fangwood.Monsters
{
    /// <summary>
    /// Monster hit points and the two-stage death:
    /// 1. mechanically dead at once (out of targeting, initiative and collisions),
    /// 2. the visual finishes its death reaction, then the object is destroyed.
    /// </summary>
    public class MonsterHealth : MonoBehaviour
    {
        private static readonly List<MonsterHealth> living = new List<MonsterHealth>();

        /// <summary>All monsters that are alive and enabled. Use this instead of FindObjectsByType.</summary>
        public static IReadOnlyList<MonsterHealth> Living => living;

        /// <summary>Raised when any monster dies (XP, quest hooks, audio).</summary>
        public static event Action<MonsterHealth> AnyDied;
        /// <summary>Raised when any monster takes damage and survives.</summary>
        public static event Action<MonsterHealth, int> AnyDamaged;

        [Tooltip("Stats come from here. Required.")]
        public MonsterDefinition definition;

        [Tooltip("Seconds to wait after death before destroying, if no MonsterVisual supplies a duration.")]
        [Min(0f)] public float fallbackDeathDuration = 0.5f;

        public int CurrentHitPoints { get; private set; }
        public int MaxHitPoints => definition != null ? definition.hitPoints : 10;
        public int ArmorClass => definition != null ? definition.armorClass : 0;
        public int Level => definition != null ? definition.level : 1;
        public string DisplayName => definition != null ? definition.DisplayName : name;
        public bool IsDead { get; private set; }

        public event Action<int> Damaged;
        public event Action Died;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            living.Clear();
            AnyDied = null;
            AnyDamaged = null;
        }

        private void Awake()
        {
            if (definition == null)
                Debug.LogError($"{name}: MonsterHealth has no MonsterDefinition.", this);
            CurrentHitPoints = MaxHitPoints;
        }

        private void OnEnable() { if (!IsDead && !living.Contains(this)) living.Add(this); }
        private void OnDisable() => living.Remove(this);

        public void TakeDamage(int amount)
        {
            if (IsDead || amount <= 0) return;

            CurrentHitPoints = Mathf.Max(0, CurrentHitPoints - amount);
            Debug.Log($"{DisplayName} takes {amount} damage. HP {CurrentHitPoints}/{MaxHitPoints}");

            if (CurrentHitPoints <= 0)
            {
                Die();
                return;
            }

            Damaged?.Invoke(amount);
            AnyDamaged?.Invoke(this, amount);
        }

        /// <summary>Sets HP from a save file (clamped to 1..max). No events: this is not damage.</summary>
        public void RestoreHitPoints(int hitPoints)
        {
            if (IsDead) return;
            CurrentHitPoints = Mathf.Clamp(hitPoints, 1, MaxHitPoints);
        }

        /// <summary>
        /// Removes a monster a save file says was already killed: no death events, XP or gold.
        /// </summary>
        public void RemoveAsAlreadyDead()
        {
            IsDead = true;
            CurrentHitPoints = 0;
            living.Remove(this);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void Die()
        {
            IsDead = true;
            living.Remove(this);
            Debug.Log($"{DisplayName} dies!");

            // Out of the fight immediately.
            var ai = GetComponent<MonsterAI>();
            if (ai != null) ai.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;

            Died?.Invoke();
            AnyDied?.Invoke(this);

            var visual = GetComponentInChildren<MonsterVisual>();
            float delay = visual != null ? visual.DeathDuration : fallbackDeathDuration;
            StartCoroutine(DestroyAfter(delay));
        }

        private IEnumerator DestroyAfter(float delay)
        {
            yield return new WaitForSeconds(Mathf.Max(0.01f, delay));
            Destroy(gameObject);
        }
    }
}
