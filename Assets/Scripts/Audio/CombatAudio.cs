using Fangwood.Combat;
using Fangwood.Monsters;
using Fangwood.Party;
using UnityEngine;

namespace Fangwood.Audio
{
    /// <summary>
    /// Plays combat sounds in response to combat events. Any clip left empty is replaced by a short
    /// generated placeholder tone, so the game makes sound before real audio exists.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class CombatAudio : MonoBehaviour
    {
        public AudioClip partySwing;
        public AudioClip partyShot;
        public AudioClip miss;
        public AudioClip monsterHit;
        public AudioClip monsterDeath;
        public AudioClip monsterAttack;
        public AudioClip partyHit;
        public AudioClip levelUp;
        public AudioClip spellCast;
        [Range(0f, 1f)] public float volume = 0.6f;

        private AudioSource source;
        private PartyManager subscribedParty;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            partySwing = partySwing != null ? partySwing : Tone("Swing", 0.08f, 900f, 300f, 0.6f, true);
            partyShot = partyShot != null ? partyShot : Tone("Shot", 0.14f, 320f, 900f, 0.35f, true);
            miss = miss != null ? miss : Tone("Miss", 0.10f, 500f, 380f, 0.25f, true);
            monsterHit = monsterHit != null ? monsterHit : Tone("MonsterHit", 0.12f, 220f, 90f, 0.9f, false);
            monsterDeath = monsterDeath != null ? monsterDeath : Tone("MonsterDeath", 0.45f, 300f, 50f, 0.8f, false);
            monsterAttack = monsterAttack != null ? monsterAttack : Tone("MonsterAttack", 0.15f, 140f, 260f, 0.7f, true);
            partyHit = partyHit != null ? partyHit : Tone("PartyHit", 0.18f, 160f, 70f, 1f, true);
            levelUp = levelUp != null ? levelUp : Tone("LevelUp", 0.5f, 440f, 880f, 0.5f, false);
            spellCast = spellCast != null ? spellCast : Tone("SpellCast", 0.35f, 600f, 1400f, 0.15f, false);
        }

        private void OnEnable()
        {
            CombatEvents.PartyAttackSwung += PlaySwing;
            CombatEvents.PartyShot += PlayShot;
            CombatEvents.AttackMissed += PlayMiss;
            CombatEvents.MonsterAttackSwung += PlayMonsterAttack;
            CombatEvents.SpellCast += PlaySpellCast;
            MonsterHealth.AnyDamaged += OnMonsterDamaged;
            MonsterHealth.AnyDied += OnMonsterDied;
        }

        private void Start()
        {
            subscribedParty = PartyManager.Instance;
            if (subscribedParty != null)
            {
                subscribedParty.MemberDamaged += OnPartyDamaged;
                subscribedParty.MemberLeveledUp += OnLevelUp;
            }
        }

        private void OnDisable()
        {
            CombatEvents.PartyAttackSwung -= PlaySwing;
            CombatEvents.PartyShot -= PlayShot;
            CombatEvents.AttackMissed -= PlayMiss;
            CombatEvents.MonsterAttackSwung -= PlayMonsterAttack;
            CombatEvents.SpellCast -= PlaySpellCast;
            MonsterHealth.AnyDamaged -= OnMonsterDamaged;
            MonsterHealth.AnyDied -= OnMonsterDied;
            if (subscribedParty != null)
            {
                subscribedParty.MemberDamaged -= OnPartyDamaged;
                subscribedParty.MemberLeveledUp -= OnLevelUp;
                subscribedParty = null;
            }
        }

        private void Play(AudioClip clip) { if (clip != null) source.PlayOneShot(clip, volume); }
        private void PlaySwing() => Play(partySwing);
        private void PlayShot() => Play(partyShot);
        private void PlayMiss() => Play(miss);
        private void PlayMonsterAttack() => Play(monsterAttack);
        private void PlaySpellCast() => Play(spellCast);
        private void OnMonsterDamaged(MonsterHealth m, int amount) => Play(monsterHit);
        private void OnMonsterDied(MonsterHealth m) => Play(monsterDeath);
        private void OnPartyDamaged(int index, int amount) => Play(partyHit);
        private void OnLevelUp(int index, int level) => Play(levelUp);

        /// <summary>A pitch sweep from startHz to endHz with optional noise, fading out.</summary>
        private static AudioClip Tone(string name, float seconds, float startHz, float endHz, float noise, bool sharpAttack)
        {
            const int rate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(seconds * rate));
            var data = new float[samples];
            var rng = new System.Random(name.GetHashCode());
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float hz = Mathf.Lerp(startHz, endHz, t);
                phase += 2f * Mathf.PI * hz / rate;
                float envelope = sharpAttack ? (1f - t) * (1f - t) : Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 4f) * 0.5f) * (1f - t);
                float wave = Mathf.Sin(phase) * (1f - noise) + ((float)rng.NextDouble() * 2f - 1f) * noise;
                data[i] = wave * envelope * 0.5f;
            }
            var clip = AudioClip.Create("Placeholder" + name, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
