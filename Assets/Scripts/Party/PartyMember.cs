using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Data;
using Fangwood.Items;
using UnityEngine;

namespace Fangwood.Party
{
    /// <summary>Why a spell can or can't be cast right now (ignoring turn order and targets).</summary>
    public enum SpellCastCheck { Ok, Dead, UnknownSpell, NoSchoolSkill, MasteryTooLow, NotEnoughSpellPoints }

    /// <summary>Why an item can or can't be equipped.</summary>
    public enum EquipCheck { Ok, Dead, NotEquippable, MissingSkill, NoRoomForOldItem }

    /// <summary>Why a potion can or can't be drunk.</summary>
    public enum DrinkCheck { Ok, Dead, NotConsumable, NothingToRestore }

    /// <summary>
    /// Runtime state of one party character, built from a CharacterClassDefinition.
    /// Static data (class, equipment definitions) stays in ScriptableObjects; this class holds
    /// what changes during play (HP, XP, level, recovery, skills, spells) and is what a save file captures.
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

        public CharacterSkills Skills { get; } = new CharacterSkills();

        /// <summary>The character's backpack. Equipped items are not in it.</summary>
        public InventoryGrid Inventory { get; } = new InventoryGrid();

        private readonly List<SpellDefinition> knownSpells = new List<SpellDefinition>();
        public IReadOnlyList<SpellDefinition> KnownSpells => knownSpells;
        /// <summary>The spell the Quick Cast key casts. Always one of KnownSpells, or null.</summary>
        public SpellDefinition QuickSpell { get; private set; }

        /// <summary>Armor Class from timed party effects (set by PartyManager).</summary>
        public int TemporaryArmorClass { get; set; }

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

            if (classDefinition.skills != null)
                foreach (var access in classDefinition.skills)
                    if (access != null && access.skill != null && access.startingRank > 0)
                        Skills.Learn(access.skill, access.startingRank);

            if (classDefinition.startingSpells != null)
                foreach (var spell in classDefinition.startingSpells)
                    LearnSpell(spell);

            if (classDefinition.startingItems != null)
                foreach (var item in classDefinition.startingItems)
                    if (item != null) Inventory.TryAdd(item);

            CurrentHitPoints = MaxHitPoints;
            CurrentSpellPoints = MaxSpellPoints;
        }

        // ---------- derived stats ----------

        /// <summary>Passive bonuses from skills that apply with the current equipment.</summary>
        public SkillBonuses SkillBonuses
        {
            get
            {
                var bonuses = new SkillBonuses();
                foreach (var entry in Skills.Entries)
                {
                    if (!SkillRules.Applies(entry.Skill, Weapon, Armor, Shield)) continue;
                    bonuses.Add(entry.Skill.TierFor(MasteryIn(entry.Skill)), entry.Rank);
                }
                return bonuses;
            }
        }

        public int MaxHitPoints => CombatFormulas.MaxHitPoints(
            Class.baseHitPoints, Attributes.endurance, Class.hitPointsPerLevel, Level) + SkillBonuses.hitPoints;

        /// <summary>0 for classes without magic; skill bonuses (Meditation) only add to a real pool.</summary>
        public int MaxSpellPoints
        {
            get
            {
                int pool = CombatFormulas.MaxSpellPoints(Class.baseSpellPoints, CastingAttribute, Class.spellPointsPerLevel, Level);
                return pool > 0 ? pool + SkillBonuses.spellPoints : 0;
            }
        }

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
            Shield != null ? Shield.armorClass : 0,
            TemporaryArmorClass + SkillBonuses.armorClass);

        public int AttackRating => Mathf.Max(0, CombatFormulas.PartyAttackRating(Attributes.accuracy) + SkillBonuses.attack);
        public float SpeedFactor => CombatFormulas.SpeedFactor(Attributes.speed);

        public float ReactionTime => Class.reactionTime / SpeedFactor;

        /// <summary>Recovery after a melee attack with the current weapon (weapon skills can shorten it).</summary>
        public float AttackRecoveryTime =>
            Class.baseRecovery * (Weapon != null ? Weapon.recoveryMultiplier : 1f) * (1f - SkillBonuses.recoveryReduction) / SpeedFactor;

        /// <summary>Recovery after a non-attack action such as Wait.</summary>
        public float BaseRecoveryTime => Class.baseRecovery / SpeedFactor;

        /// <summary>Recovery after casting a spell.</summary>
        public float SpellRecoveryTime(SpellDefinition spell) =>
            (spell != null ? spell.recovery : Class.baseRecovery) / SpeedFactor;

        public string WeaponName => Weapon != null ? Weapon.DisplayName : "Fists";

        public bool IsDead => CurrentHitPoints <= 0;
        public bool IsReady => !IsDead && RecoveryRemaining <= 0f;
        public int TargetWeight => Class.targetWeight;

        // ICombatant
        public string CombatName => Name;
        public bool CanAct => !IsDead;

        // ---------- skills ----------

        public int SkillRank(SkillDefinition skill) => Skills.RankOf(skill);

        /// <summary>Mastery the character actually has: rank thresholds capped by the class.</summary>
        public SkillMastery MasteryIn(SkillDefinition skill) =>
            SkillRules.EffectiveMastery(Skills.RankOf(skill), Class.MaxMasteryFor(skill));

        /// <summary>Learns a new skill at rank 1 if the class allows it (trainers, books).</summary>
        public bool LearnSkill(SkillDefinition skill) =>
            Class.CanLearn(skill) && ChangeSkills(() => Skills.Learn(skill, 1));

        /// <summary>Spends skill points to raise a known skill. HP/SP the skill adds are granted at once.</summary>
        public bool TryRaiseSkill(SkillDefinition skill) => !IsDead && ChangeSkills(() => Skills.TryRaise(skill));

        /// <summary>Runs a skill change and adds any max HP/SP it gained to current HP/SP.</summary>
        private bool ChangeSkills(System.Func<bool> change)
        {
            int oldMaxHp = MaxHitPoints;
            int oldMaxSp = MaxSpellPoints;
            if (!change()) return false;
            CurrentHitPoints = Mathf.Clamp(CurrentHitPoints + Mathf.Max(0, MaxHitPoints - oldMaxHp), 0, MaxHitPoints);
            CurrentSpellPoints = Mathf.Clamp(CurrentSpellPoints + Mathf.Max(0, MaxSpellPoints - oldMaxSp), 0, MaxSpellPoints);
            return true;
        }

        // ---------- spells ----------

        public bool KnowsSpell(SpellDefinition spell) => spell != null && knownSpells.Contains(spell);

        public bool LearnSpell(SpellDefinition spell)
        {
            if (spell == null || knownSpells.Contains(spell)) return false;
            knownSpells.Add(spell);
            if (QuickSpell == null) QuickSpell = spell;
            return true;
        }

        public bool SetQuickSpell(SpellDefinition spell)
        {
            if (!KnowsSpell(spell)) return false;
            QuickSpell = spell;
            return true;
        }

        /// <summary>Can this member cast the spell now, SP and skills wise? Turn order and targets are checked by the caster.</summary>
        public SpellCastCheck CheckCast(SpellDefinition spell)
        {
            if (IsDead) return SpellCastCheck.Dead;
            if (!KnowsSpell(spell)) return SpellCastCheck.UnknownSpell;
            if (spell.school != null)
            {
                if (SkillRank(spell.school) <= 0) return SpellCastCheck.NoSchoolSkill;
                if (MasteryIn(spell.school) < spell.requiredMastery) return SpellCastCheck.MasteryTooLow;
            }
            if (CurrentSpellPoints < spell.spellPointCost) return SpellCastCheck.NotEnoughSpellPoints;
            return SpellCastCheck.Ok;
        }

        /// <summary>The caster's rank in the spell's school (1 if the spell has no school).</summary>
        public int SpellPower(SpellDefinition spell) =>
            spell == null ? 0 : spell.school == null ? 1 : Mathf.Max(1, SkillRank(spell.school));

        // ---------- equipment and items ----------

        public ItemDefinition Equipped(EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Weapon: return Weapon;
                case EquipSlot.Armor: return Armor;
                case EquipSlot.Shield: return Shield;
                default: return null;
            }
        }

        /// <summary>
        /// Can this character equip the item? Weapons, armor and shields that name a skill need that skill
        /// (rank 1 or more), like the old games: no Plate without the Plate skill.
        /// </summary>
        public EquipCheck CheckEquip(ItemDefinition item)
        {
            if (IsDead) return EquipCheck.Dead;
            if (item == null || !item.IsEquippable) return EquipCheck.NotEquippable;
            if (item.skill != null && SkillRank(item.skill) <= 0) return EquipCheck.MissingSkill;
            return EquipCheck.Ok;
        }

        /// <summary>Puts the item in its slot (after CheckEquip) and returns what was there, or null.</summary>
        public ItemDefinition Equip(ItemDefinition item)
        {
            if (CheckEquip(item) != EquipCheck.Ok) return null;
            var old = Equipped(item.Slot);
            SetSlot(item.Slot, item);
            return old;
        }

        /// <summary>Empties a slot and returns the item that was in it. Allowed for the dead (to strip their gear).</summary>
        public ItemDefinition Unequip(EquipSlot slot)
        {
            var old = Equipped(slot);
            SetSlot(slot, null);
            return old;
        }

        private void SetSlot(EquipSlot slot, ItemDefinition item)
        {
            switch (slot)
            {
                case EquipSlot.Weapon: Weapon = item; break;
                case EquipSlot.Armor: Armor = item; break;
                case EquipSlot.Shield: Shield = item; break;
                default: return;
            }
            // Equipment changes skill bonuses (and so max HP/SP); never leave current above max.
            CurrentHitPoints = Mathf.Min(CurrentHitPoints, MaxHitPoints);
            CurrentSpellPoints = Mathf.Min(CurrentSpellPoints, MaxSpellPoints);
        }

        /// <summary>
        /// Equips an item from this character's backpack. The item it replaces goes into the backpack, where the
        /// new item was if it fits there, otherwise anywhere it fits. If it fits nowhere nothing changes.
        /// </summary>
        public EquipCheck TryEquipFromInventory(ItemInstance item)
        {
            if (item == null || !Inventory.Contains(item)) return EquipCheck.NotEquippable;
            var check = CheckEquip(item.Definition);
            if (check != EquipCheck.Ok) return check;

            var old = Equipped(item.Definition.Slot);
            int x = item.X, y = item.Y;
            Inventory.Remove(item);
            if (old != null)
            {
                var oldInstance = new ItemInstance(old);
                if (!Inventory.TryPlace(oldInstance, x, y) && !Inventory.TryAdd(oldInstance))
                {
                    Inventory.TryPlace(item, x, y); // put it back where it was
                    return EquipCheck.NoRoomForOldItem;
                }
            }
            Equip(item.Definition);
            return EquipCheck.Ok;
        }

        /// <summary>Moves an equipped item into the backpack. False if the slot is empty or there is no room.</summary>
        public bool TryUnequipToInventory(EquipSlot slot)
        {
            var item = Equipped(slot);
            if (item == null || Inventory.TryAdd(item) == null) return false;
            Unequip(slot);
            return true;
        }

        public DrinkCheck CheckDrink(ItemDefinition item)
        {
            if (IsDead) return DrinkCheck.Dead;
            if (item == null || !item.IsConsumable) return DrinkCheck.NotConsumable;
            bool helpsHp = item.restoreHitPoints > 0 && CurrentHitPoints < MaxHitPoints;
            bool helpsSp = item.restoreSpellPoints > 0 && CurrentSpellPoints < MaxSpellPoints;
            return helpsHp || helpsSp ? DrinkCheck.Ok : DrinkCheck.NothingToRestore;
        }

        /// <summary>Applies a potion's effect (it does not touch any inventory). Returns HP restored, or -1 if it can't be drunk.</summary>
        public int Drink(ItemDefinition item)
        {
            if (CheckDrink(item) != DrinkCheck.Ok) return -1;
            int healed = Heal(item.restoreHitPoints);
            CurrentSpellPoints = Mathf.Min(MaxSpellPoints, CurrentSpellPoints + item.restoreSpellPoints);
            return healed;
        }

        // ---------- actions ----------

        private int MeleeDiceCount => Weapon != null ? Weapon.damageDiceCount : 1;
        private int MeleeDiceSides => Weapon != null ? Weapon.damageDiceSides : 2;
        private int MeleeDamageBonus =>
            (Weapon != null ? Weapon.damageBonus : 0) + CombatFormulas.AttributeBonus(Attributes.might) + SkillBonuses.damage;

        /// <summary>Damage for a melee hit: weapon dice + weapon bonus + Might bonus + skill damage (unarmed 1d2).</summary>
        public int RollMeleeDamage(IRandomSource random) =>
            CombatFormulas.RollDamage(random, MeleeDiceCount, MeleeDiceSides, MeleeDamageBonus);

        /// <summary>Lowest and highest melee damage with the current weapon (for the character screen).</summary>
        public int MinMeleeDamage => Mathf.Max(1, MeleeDiceCount + MeleeDamageBonus);
        public int MaxMeleeDamage => Mathf.Max(1, MeleeDiceCount * Mathf.Max(1, MeleeDiceSides) + MeleeDamageBonus);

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
        /// Adds XP (plus any skill experience bonus) and applies level-ups immediately (training halls can
        /// replace this later). Each level-up adds the HP/SP gained to current HP/SP and grants skill points.
        /// Returns the number of levels gained.
        /// </summary>
        public int AddExperience(int amount)
        {
            if (IsDead || amount <= 0) return 0;
            int percent = SkillBonuses.experiencePercent;
            if (percent > 0) amount += amount * percent / 100;
            Experience += amount;

            int newLevel = ExperienceTable.LevelForExperience(Experience);
            int gained = newLevel - Level;
            if (gained <= 0) return 0;

            int oldMaxHp = MaxHitPoints;
            int oldMaxSp = MaxSpellPoints;
            Level = newLevel;
            CurrentHitPoints += MaxHitPoints - oldMaxHp;
            CurrentSpellPoints += MaxSpellPoints - oldMaxSp;
            Skills.AddPoints(gained * SkillRules.SkillPointsPerLevel);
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
                skillPoints = Skills.UnspentPoints,
                quickSpellId = QuickSpell != null ? QuickSpell.Id : null,
            };
            foreach (var item in Inventory.Items)
                save.inventory.Add(new Save.InventoryItemSave { id = item.Definition.Id, x = item.X, y = item.Y });
            foreach (var entry in Skills.Entries)
                save.skills.Add(new Save.SkillSave { id = entry.Skill.Id, rank = entry.Rank });
            foreach (var spell in knownSpells)
                save.knownSpellIds.Add(spell.Id);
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
            WarnIfMissing(save.weaponId, member.Weapon, "item");
            WarnIfMissing(save.armorId, member.Armor, "item");
            WarnIfMissing(save.shieldId, member.Shield, "item");

            // Saves from before skills existed have none: keep the class's starting skills and spells then.
            if (save.skills != null && save.skills.Count > 0)
            {
                member.Skills.Clear();
                foreach (var entry in save.skills)
                {
                    if (entry == null) continue;
                    var skill = database.Get<SkillDefinition>(entry.id);
                    WarnIfMissing(entry.id, skill, "skill");
                    member.Skills.SetRank(skill, entry.rank);
                }
            }
            member.Skills.UnspentPoints = save.skillPoints;

            if (save.knownSpellIds != null && save.knownSpellIds.Count > 0)
            {
                member.knownSpells.Clear();
                member.QuickSpell = null;
                foreach (var id in save.knownSpellIds)
                {
                    var spell = database.Get<SpellDefinition>(id);
                    WarnIfMissing(id, spell, "spell");
                    member.LearnSpell(spell);
                }
            }
            member.SetQuickSpell(database.Get<SpellDefinition>(save.quickSpellId));

            // The saved backpack replaces the class's starting items. Items whose cell is taken or unknown (-1)
            // go to the first free spot; ones that fit nowhere are reported and dropped.
            member.Inventory.Clear();
            if (save.inventory != null)
            {
                foreach (var entry in save.inventory)
                {
                    if (entry == null) continue;
                    var definition = database.Get<ItemDefinition>(entry.id);
                    WarnIfMissing(entry.id, definition, "item");
                    if (definition == null) continue;
                    var item = new ItemInstance(definition);
                    if (!member.Inventory.TryPlace(item, entry.x, entry.y) && !member.Inventory.TryAdd(item))
                        Debug.LogWarning($"{member.Name}'s backpack has no room for '{entry.id}' from the save; it is lost.");
                }
            }

            member.CurrentHitPoints = Mathf.Clamp(save.hitPoints, 0, member.MaxHitPoints);
            member.CurrentSpellPoints = Mathf.Clamp(save.spellPoints, 0, member.MaxSpellPoints);
            return member;
        }

        private static void WarnIfMissing(string id, Object found, string kind)
        {
            if (!string.IsNullOrEmpty(id) && found == null)
                Debug.LogWarning($"Save references unknown {kind} id '{id}'; it is skipped.");
        }
    }
}
