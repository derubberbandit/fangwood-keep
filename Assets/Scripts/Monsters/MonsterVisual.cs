using System.Collections;
using UnityEngine;

namespace Fangwood.Monsters
{
    /// <summary>
    /// Lightweight sprite feedback for a monster: walking bob/sway, attack lunge (grow),
    /// hit reaction (compress + red flash, never grow) and a death sink/fade.
    /// Sits on a child of the monster with a SpriteRenderer. Listens to MonsterHealth events.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class MonsterVisual : MonoBehaviour
    {
        [Header("Movement")]
        public float bobHeight = 0.05f;
        public float bobSpeed = 8f;
        public float swayDegrees = 2f;

        [Header("Attack (lunge: grows)")]
        public float attackDuration = 0.18f;
        public float attackScale = 1.15f;

        [Header("Hit (compress + red flash)")]
        public float hitDuration = 0.2f;
        public float hitScale = 0.88f;
        public Color hitTint = new Color(1f, 0.3f, 0.3f, 1f);

        [Header("Death")]
        public float deathDuration = 0.6f;
        public float deathSinkDistance = 0.4f;

        public float DeathDuration => deathDuration;

        private SpriteRenderer spriteRenderer;
        private MonsterHealth health;
        private Vector3 baseLocalPosition;
        private Vector3 baseScale;
        private Color baseColor;
        private bool moving;
        private bool dying;
        private float bobTime;
        private Coroutine reaction;
        private float reactionScale = 1f;
        private float reactionTint;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            health = GetComponentInParent<MonsterHealth>();

            var definition = health != null ? health.definition : null;
            if (spriteRenderer.sprite == null)
            {
                if (definition != null && definition.sprite != null)
                {
                    spriteRenderer.sprite = definition.sprite;
                }
                else
                {
                    spriteRenderer.sprite = PlaceholderSprites.Silhouette(definition != null ? definition.spriteHeight : 1.8f);
                    spriteRenderer.color = definition != null ? definition.placeholderColor : Color.white;
                }
            }

            baseLocalPosition = transform.localPosition;
            baseScale = transform.localScale;
            baseColor = spriteRenderer.color;
        }

        private void OnEnable()
        {
            if (health == null) return;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            if (health == null) return;
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        public void SetMoving(bool value) => moving = value;

        public void PlayAttack() => StartReaction(Pulse(attackDuration, attackScale, 0f));

        private void OnDamaged(int amount) => StartReaction(Pulse(hitDuration, hitScale, 1f));

        private void OnDied()
        {
            dying = true;
            if (reaction != null) StopCoroutine(reaction);
            StartCoroutine(Death());
        }

        private void StartReaction(IEnumerator routine)
        {
            if (dying) return;
            if (reaction != null) StopCoroutine(reaction);
            reaction = StartCoroutine(routine);
        }

        /// <summary>Scale to peakScale and back (and optionally tint) over duration.</summary>
        private IEnumerator Pulse(float duration, float peakScale, float tintAmount)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI); // 0 -> 1 -> 0
                reactionScale = Mathf.Lerp(1f, peakScale, k);
                reactionTint = tintAmount * k;
                yield return null;
            }
            reactionScale = 1f;
            reactionTint = 0f;
            reaction = null;
        }

        private IEnumerator Death()
        {
            float t = 0f;
            Color start = Color.Lerp(baseColor, hitTint, 0.6f);
            while (t < deathDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / deathDuration);
                transform.localPosition = baseLocalPosition + Vector3.down * deathSinkDistance * k;
                transform.localScale = new Vector3(baseScale.x * (1f + 0.15f * k), baseScale.y * (1f - 0.5f * k), baseScale.z);
                var c = start;
                c.a = 1f - k;
                spriteRenderer.color = c;
                yield return null;
            }
        }

        private void LateUpdate()
        {
            if (dying) return;

            Vector3 offset = Vector3.zero;
            float sway = 0f;
            if (moving)
            {
                bobTime += Time.deltaTime * bobSpeed;
                offset.y = Mathf.Abs(Mathf.Sin(bobTime)) * bobHeight;
                sway = Mathf.Sin(bobTime) * swayDegrees;
            }
            else
            {
                bobTime = 0f;
            }

            transform.localPosition = baseLocalPosition + offset;
            transform.localScale = baseScale * reactionScale;
            spriteRenderer.color = Color.Lerp(baseColor, hitTint * baseColor.a, reactionTint);

            // Sway around the sprite's own forward axis (the billboard parent handles facing).
            transform.localRotation = Quaternion.Euler(0f, 0f, sway);
        }
    }
}
