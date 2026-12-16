using System;
using System.Collections;
using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Core;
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
        // A hostile action can draw this monster from beyond its normal detection range.
        public bool Provoked { get; internal set; }

        public event Action<int> Damaged;
        public event Action Died;

        /// <summary>Seconds of Weaken left (game time). While above 0 this monster's damage is multiplied.</summary>
        public float WeakenRemaining { get; private set; }
        private float weakenMultiplier = 1f;
        public bool IsWeakened => WeakenRemaining > 0f;
        /// <summary>Multiplier for damage this monster deals (1 = normal).</summary>
        public float DamageMultiplier => IsWeakened ? weakenMultiplier : 1f;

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

        private void OnEnable()
        {
            if (!IsDead && !living.Contains(this)) living.Add(this);
            GameClock.Advanced += OnGameClock;
        }

        private void OnDisable()
        {
            living.Remove(this);
            GameClock.Advanced -= OnGameClock;
        }

        private void OnGameClock(float seconds)
        {
            if (WeakenRemaining <= 0f) return;
            WeakenRemaining = Mathf.Max(0f, WeakenRemaining - seconds);
            if (WeakenRemaining <= 0f && !IsDead) Debug.Log($"{DisplayName} is no longer weakened.");
        }

        /// <summary>Weakens the monster: its damage is multiplied for the duration. A new Weaken replaces the old one.</summary>
        public void ApplyWeaken(float multiplier, float duration)
        {
            if (IsDead || duration <= 0f) return;
            weakenMultiplier = Mathf.Clamp01(multiplier);
            WeakenRemaining = duration;
        }

        /// <summary>Weaken from a save file.</summary>
        public void RestoreWeaken(float remaining, float multiplier)
        {
            WeakenRemaining = 0f;
            weakenMultiplier = 1f;
            if (remaining > 0f) ApplyWeaken(multiplier, remaining);
        }

        public float WeakenMultiplierForSave => weakenMultiplier;

        /// <summary>Damage of a type after this monster's resistance.</summary>
        public int Resisted(int amount, DamageType type) =>
            definition != null && definition.resistances != null
                ? CombatFormulas.ResistedDamage(amount, definition.resistances.Get(type))
                : amount;

        /// <summary>Applies damage of a type after this monster's resistance. Returns the damage dealt.</summary>
        public int TakeTypedDamage(int amount, DamageType type)
        {
            int dealt = Resisted(amount, type);
            TakeDamage(dealt);
            return dealt;
        }

        public void TakeDamage(int amount)
        {
            if (IsDead || amount <= 0) return;

            Provoked = true;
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
