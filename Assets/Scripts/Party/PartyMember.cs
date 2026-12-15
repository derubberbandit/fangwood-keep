using Fangwood.Combat;
using Fangwood.Data;
using UnityEngine;

namespace Fangwood.Party
{
    /// <summary>
    /// Runtime state of one party character, built from a CharacterClassDefinition.
    /// Static data (class, equipment definitions) stays in ScriptableObjects; this class holds
    /// what changes during play (HP, XP, level, recovery) and is what a save file captures.
    /// </summary>
    public class PartyMember : ICombatant
    {
        public string Name { get; private set; }
        public CharacterClassDefinition Class { get; private set; }
        public CharacterAttributes Attributes { get; private set; }

        public int Level { get; private set; } = 1;
        public int Experience { get; private set; }

        public int CurrentHitPoints { get; private set; }
        public int CurrentSpellPoints { get; private set; }

        public ItemDefinition Weapon { get; private set; }
        public ItemDefinition Armor { get; private set; }
        public ItemDefinition Shield { get; private set; }

        /// <summary>Time until this member may act again. 0 = ready.</summary>
        public float RecoveryRemaining { get; set; }

        public PartyMember(string name, CharacterClassDefinition classDefinition)
        {
            Name = string.IsNullOrWhiteSpace(name) ? classDefinition.DisplayName : name;
            Class = classDefinition;
            Attributes = classDefinition.startingAttributes != null
                ? classDefinition.startingAttributes.Clone()
                : new CharacterAttributes();
            Weapon = classDefinition.startingWeapon;
            Armor = classDefinition.startingArmor;
            Shield = classDefinition.startingShield;
            CurrentHitPoints = MaxHitPoints;
            CurrentSpellPoints = MaxSpellPoints;
        }

        // ---------- derived stats ----------

        public int MaxHitPoints => CombatFormulas.MaxHitPoints(
            Class.baseHitPoints, Attributes.endurance, Class.hitPointsPerLevel, Level);

        public int MaxSpellPoints => CombatFormulas.MaxSpellPoints(
            Class.baseSpellPoints, CastingAttribute, Class.spellPointsPerLevel, Level);

        private int CastingAttribute
        {
            get
            {
                switch (Class.spellPointAttribute)
                {
                    case SpellPointAttribute.Intellect: return Attributes.intellect;
                    case SpellPointAttribute.Personality: return Attributes.personality;
                    default: return 10;
                }
            }
        }

        public int ArmorClass => CombatFormulas.ArmorClass(
            Armor != null ? Armor.armorClass : 0,
            Shield != null ? Shield.armorClass : 0);

        public int AttackRating => CombatFormulas.PartyAttackRating(Attributes.accuracy);
        public float SpeedFactor => CombatFormulas.SpeedFactor(Attributes.speed);

        public float ReactionTime => Class.reactionTime / SpeedFactor;

        /// <summary>Recovery after a melee attack with the current weapon.</summary>
        public float AttackRecoveryTime =>
            Class.baseRecovery * (Weapon != null ? Weapon.recoveryMultiplier : 1f) / SpeedFactor;

        /// <summary>Recovery after a non-attack action such as Wait.</summary>
        public float BaseRecoveryTime => Class.baseRecovery / SpeedFactor;

        public string WeaponName => Weapon != null ? Weapon.DisplayName : "Fists";

        public bool IsDead => CurrentHitPoints <= 0;
        public bool IsReady => !IsDead && RecoveryRemaining <= 0f;
        public int TargetWeight => Class.targetWeight;

        // ICombatant
        public string CombatName => Name;
        public bool CanAct => !IsDead;

        // ---------- actions ----------

        /// <summary>Damage for a melee hit: weapon dice + weapon bonus + Might bonus (unarmed 1d2).</summary>
        public int RollMeleeDamage(IRandomSource random)
        {
            int count = Weapon != null ? Weapon.damageDiceCount : 1;
            int sides = Weapon != null ? Weapon.damageDiceSides : 2;
            int bonus = (Weapon != null ? Weapon.damageBonus : 0) + CombatFormulas.AttributeBonus(Attributes.might);
            return CombatFormulas.RollDamage(random, count, sides, bonus);
        }

        public void BeginRecovery(float seconds) => RecoveryRemaining = Mathf.Max(0.01f, seconds);

        public void AdvanceRecovery(float seconds)
        {
            if (IsDead) return;
            RecoveryRemaining = Mathf.Max(0f, RecoveryRemaining - seconds);
        }

        public void TakeDamage(int amount)
        {
            if (IsDead || amount <= 0) return;
            CurrentHitPoints = Mathf.Max(0, CurrentHitPoints - amount);
        }

        /// <summary>Restores HP up to the maximum. Returns the amount actually healed. Does not revive.</summary>
        public int Heal(int amount)
        {
            if (IsDead || amount <= 0) return 0;
            int before = CurrentHitPoints;
            CurrentHitPoints = Mathf.Min(MaxHitPoints, CurrentHitPoints + amount);
            return CurrentHitPoints - before;
        }

        public bool TrySpendSpellPoints(int amount)
        {
            if (amount < 0 || CurrentSpellPoints < amount) return false;
            CurrentSpellPoints -= amount;
            return true;
        }

        /// <summary>
        /// Adds XP and applies any level-ups immediately (training halls can replace this later).
        /// Each level-up adds the HP gained to current HP. Returns the number of levels gained.
        /// </summary>
        public int AddExperience(int amount)
        {
            if (IsDead || amount <= 0) return 0;
            Experience += amount;

            int newLevel = ExperienceTable.LevelForExperience(Experience);
            int gained = newLevel - Level;
            if (gained <= 0) return 0;

            int oldMaxHp = MaxHitPoints;
            int oldMaxSp = MaxSpellPoints;
            Level = newLevel;
            CurrentHitPoints += MaxHitPoints - oldMaxHp;
            CurrentSpellPoints += MaxSpellPoints - oldMaxSp;
            return gained;
        }

        // ---------- save/load ----------

        public Save.CharacterSave ToSave()
        {
            var save = new Save.CharacterSave
            {
                name = Name,
                classId = Class.Id,
                level = Level,
                experience = Experience,
                hitPoints = CurrentHitPoints,
                spellPoints = CurrentSpellPoints,
                attributes = Attributes.Clone(),
                weaponId = Weapon != null ? Weapon.Id : null,
                armorId = Armor != null ? Armor.Id : null,
                shieldId = Shield != null ? Shield.Id : null,
            };
            return save;
        }

        public static PartyMember FromSave(Save.CharacterSave save, GameDatabase database)
        {
            var classDefinition = database.Get<CharacterClassDefinition>(save.classId);
            if (classDefinition == null)
            {
                Debug.LogError($"Save references unknown class id '{save.classId}'.");
                return null;
            }

            var member = new PartyMember(save.name, classDefinition)
            {
                Level = Mathf.Max(1, save.level),
                Experience = Mathf.Max(0, save.experience),
                Weapon = database.Get<ItemDefinition>(save.weaponId),
                Armor = database.Get<ItemDefinition>(save.armorId),
                Shield = database.Get<ItemDefinition>(save.shieldId),
            };
            if (save.attributes != null) member.Attributes = save.attributes.Clone();
            WarnIfMissing(save.weaponId, member.Weapon);
            WarnIfMissing(save.armorId, member.Armor);
            WarnIfMissing(save.shieldId, member.Shield);
            member.CurrentHitPoints = Mathf.Clamp(save.hitPoints, 0, member.MaxHitPoints);
            member.CurrentSpellPoints = Mathf.Clamp(save.spellPoints, 0, member.MaxSpellPoints);
            return member;
        }

        private static void WarnIfMissing(string id, ItemDefinition found)
        {
            if (!string.IsNullOrEmpty(id) && found == null)
                Debug.LogWarning($"Save references unknown item id '{id}'; the slot is left empty.");
        }
    }
}
