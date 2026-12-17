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
    public enum EquipCheck { Ok, Dead, NotEquippable, MissingSkill, NoRoomForOldItem, HandsFull }

    /// <summary>How a committed attack is made: with the hands, or with the ranged slot.</summary>
    public enum AttackKind { Melee, Ranged }

    /// <summary>The result of one weapon hit (melee or ranged): total damage after resistances, and how it was made up (for the log).</summary>
    public struct MeleeHit
    {
        public int total;
        public int physical;
        public string extra;
        public bool bane;
    }

    /// <summary>Why a potion can or can't be drunk.</summary>
    public enum DrinkCheck { Ok, Dead, NotConsumable, NothingToRestore, HealingBlocked }

    /// <summary>
    /// Runtime state of one party character, built from a CharacterClassDefinition.
    /// Static data (class, equipment definitions) stays in ScriptableObjects; this class holds
    /// what changes during play (HP, XP, level, recovery, skills, spells) and is what a save file captures.
    /// </summary>
    public class PartyMember : ICombatant
    {
        public string Name { get; private set; }
        public CharacterClassDefinition Class { get; private set; }
        /// <summary>The character's own attributes (what is saved and what level-ups change).</summary>
        public CharacterAttributes Attributes { get; private set; }

        public int Level { get; private set; } = 1;
        public int Experience { get; private set; }

        public int CurrentHitPoints { get; private set; }
        public int CurrentSpellPoints { get; private set; }

        /// <summary>Slots in paperdoll order.</summary>
        public static readonly EquipSlot[] Slots =
        {
            EquipSlot.MainHand, EquipSlot.OffHand, EquipSlot.Ranged, EquipSlot.Armor, EquipSlot.Helm,
            EquipSlot.Cloak, EquipSlot.Gloves, EquipSlot.Boots, EquipSlot.Amulet, EquipSlot.Ring1, EquipSlot.Ring2,
        };

        private readonly Dictionary<EquipSlot, ItemInstance> equipment = new Dictionary<EquipSlot, ItemInstance>();
        private EquipmentBonuses equipmentBonuses;
        private float regenTimer;

        /// <summary>The working main-hand weapon (null if empty or broken: the character fights unarmed).</summary>
        public ItemDefinition Weapon => Working(EquipSlot.MainHand)?.Definition;
        /// <summary>The working body armor (null if none or broken).</summary>
        public ItemDefinition Armor => Working(EquipSlot.Armor)?.Definition;
        /// <summary>The working shield in the off hand, if that is what is there.</summary>
        public ItemDefinition Shield { get { var d = Working(EquipSlot.OffHand)?.Definition; return d != null && d.IsShield ? d : null; } }
        /// <summary>The working second weapon in the off hand, if that is what is there.</summary>
        public ItemDefinition OffHandWeapon { get { var d = Working(EquipSlot.OffHand)?.Definition; return d != null && d.IsWeapon ? d : null; } }
        /// <summary>The working bow, crossbow or firearm in the ranged slot (null if none or broken: no shooting).</summary>
        public ItemDefinition RangedWeapon { get { var d = Working(EquipSlot.Ranged)?.Definition; return d != null && d.IsWeapon ? d : null; } }
        public bool HasRangedAttack => RangedWeapon != null;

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
            SetSlot(EquipSlot.MainHand, Starting(classDefinition.startingWeapon));
            SetSlot(EquipSlot.Armor, Starting(classDefinition.startingArmor));
            if (classDefinition.startingRangedWeapon != null && classDefinition.startingRangedWeapon.isRanged)
                SetSlot(EquipSlot.Ranged, Starting(classDefinition.startingRangedWeapon));
            if (classDefinition.startingShield != null)
                SetSlot(classDefinition.startingWeapon != null && classDefinition.startingWeapon.twoHanded ? EquipSlot.None : EquipSlot.OffHand,
                    Starting(classDefinition.startingShield));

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

        private static ItemInstance Starting(ItemDefinition definition) => definition != null ? new ItemInstance(definition) : null;

        // ---------- derived stats ----------

        /// <summary>What the equipment adds right now (cached; rebuilt whenever equipment or its condition changes).</summary>
        public EquipmentBonuses EquipmentBonuses => equipmentBonuses ?? (equipmentBonuses = EquipmentBonuses.Compute(equipment));

        /// <summary>Call after changing an equipped item's condition from outside (identified, broken, repaired).</summary>
        public void EquipmentChanged()
        {
            equipmentBonuses = null;
            CurrentHitPoints = Mathf.Min(CurrentHitPoints, MaxHitPoints);
            CurrentSpellPoints = Mathf.Min(CurrentSpellPoints, MaxSpellPoints);
        }

        /// <summary>Attributes with equipment bonuses: what every formula uses.</summary>
        public CharacterAttributes EffectiveAttributes
        {
            get
            {
                var e = EquipmentBonuses;
                var a = Attributes.Clone();
                a.might += e.Attribute(AttributeKind.Might);
                a.intellect += e.Attribute(AttributeKind.Intellect);
                a.personality += e.Attribute(AttributeKind.Personality);
                a.endurance += e.Attribute(AttributeKind.Endurance);
                a.accuracy += e.Attribute(AttributeKind.Accuracy);
                a.speed += e.Attribute(AttributeKind.Speed);
                a.luck += e.Attribute(AttributeKind.Luck);
                return a;
            }
        }

        /// <summary>
        /// Passive bonuses from skills that apply with the current equipment (items can add ranks). Weapon skills
        /// count for the melee weapon in the main hand; see <see cref="RangedSkillBonuses"/> for shooting.
        /// </summary>
        public SkillBonuses SkillBonuses => SkillBonusesWith(Weapon);

        /// <summary>
        /// Skill bonuses while shooting: the ranged weapon's skill (Bow, Firearms) counts instead of the melee
        /// weapon's, and Unarmed does not. Only attack, damage and recovery are used from this.
        /// </summary>
        public SkillBonuses RangedSkillBonuses => SkillBonusesWith(RangedWeapon);

        private SkillBonuses SkillBonusesWith(ItemDefinition weapon)
        {
            var bonuses = new SkillBonuses();
            var equip = EquipmentBonuses;
            foreach (var entry in Skills.Entries)
            {
                if (!SkillRules.Applies(entry.Skill, weapon, Armor, Shield)) continue;
                bonuses.Add(entry.Skill.TierFor(MasteryIn(entry.Skill)), entry.Rank + equip.SkillRanks(entry.Skill));
            }
            return bonuses;
        }

        public int MaxHitPoints => Mathf.Max(1, CombatFormulas.MaxHitPoints(
            Class.baseHitPoints, EffectiveAttributes.endurance, Class.hitPointsPerLevel, Level) + SkillBonuses.hitPoints + EquipmentBonuses.hitPoints);

        /// <summary>0 for classes without magic; skill and item bonuses (Meditation, staves) only add to a real pool.</summary>
        public int MaxSpellPoints
        {
            get
            {
                int pool = CombatFormulas.MaxSpellPoints(Class.baseSpellPoints, CastingAttribute, Class.spellPointsPerLevel, Level);
                return pool > 0 ? pool + SkillBonuses.spellPoints + EquipmentBonuses.spellPoints : 0;
            }
        }

        private int CastingAttribute
        {
            get
            {
                switch (Class.spellPointAttribute)
                {
                    case SpellPointAttribute.Intellect: return EffectiveAttributes.intellect;
                    case SpellPointAttribute.Personality: return EffectiveAttributes.personality;
                    default: return 10;
                }
            }
        }

        /// <summary>1 + all equipment AC (armor, shield, helm, cloak, boots, enchantments) + skills + party effects.</summary>
        public int ArmorClass => CombatFormulas.ArmorClass(0, 0,
            TemporaryArmorClass + SkillBonuses.armorClass + EquipmentBonuses.armorClass);

        public int AttackRating => Mathf.Max(0, CombatFormulas.PartyAttackRating(EffectiveAttributes.accuracy) + SkillBonuses.attack + EquipmentBonuses.attack);
        public float SpeedFactor => CombatFormulas.SpeedFactor(EffectiveAttributes.speed);

        /// <summary>Attack rating when shooting: Accuracy, the ranged weapon's skill, general skills and items. 0 without a ranged weapon.</summary>
        public int RangedAttackRating => !HasRangedAttack ? 0 :
            Mathf.Max(0, CombatFormulas.PartyAttackRating(EffectiveAttributes.accuracy) + RangedSkillBonuses.attack + EquipmentBonuses.attack);

        public float ReactionTime => Class.reactionTime * (1f - EquipmentBonuses.reactionReduction) / SpeedFactor;

        /// <summary>Resistance points against a damage type (from equipment).</summary>
        public int Resistance(DamageType type) => EquipmentBonuses.resistances.Get(type);

        /// <summary>
        /// Recovery after a melee attack: the slower of the held weapons, shortened by weapon skills and by
        /// item enchantments (each capped on its own).
        /// </summary>
        public float AttackRecoveryTime
        {
            get
            {
                float weapon = Weapon != null ? Weapon.recoveryMultiplier : 1f;
                if (OffHandWeapon != null) weapon = Mathf.Max(weapon, OffHandWeapon.recoveryMultiplier);
                return Class.baseRecovery * weapon * (1f - SkillBonuses.recoveryReduction) * (1f - EquipmentBonuses.recoveryReduction) / SpeedFactor;
            }
        }

        /// <summary>
        /// Recovery after a shot: the ranged weapon's own multiplier (bows 1.2, crossbows 1.4, ...), shortened by its
        /// skill and by Wasp-quick on the ranged weapon. Falls back to melee recovery without a ranged weapon.
        /// </summary>
        public float RangedRecoveryTime
        {
            get
            {
                var ranged = RangedWeapon;
                if (ranged == null) return AttackRecoveryTime;
                return Class.baseRecovery * ranged.recoveryMultiplier * (1f - RangedSkillBonuses.recoveryReduction) *
                       (1f - EquipmentBonuses.Ranged.recoveryReduction) / SpeedFactor;
            }
        }

        /// <summary>Recovery after a committed attack of that kind.</summary>
        public float RecoveryTimeFor(AttackKind kind) => kind == AttackKind.Ranged ? RangedRecoveryTime : AttackRecoveryTime;

        /// <summary>
        /// How an attack is made, in the old style: a character with a working ranged weapon shoots unless the
        /// target is within melee reach; everyone else fights with what is in their hands (or swings at air).
        /// </summary>
        public AttackKind ChooseAttack(bool targetInMeleeReach) =>
            HasRangedAttack && !targetInMeleeReach ? AttackKind.Ranged : AttackKind.Melee;

        /// <summary>Recovery after a non-attack action such as Wait.</summary>
        public float BaseRecoveryTime => Class.baseRecovery / SpeedFactor;

        /// <summary>Recovery after casting a spell.</summary>
        public float SpellRecoveryTime(SpellDefinition spell) =>
            (spell != null ? spell.recovery : Class.baseRecovery) / SpeedFactor;

        public string WeaponName
        {
            get
            {
                var main = EquippedItem(EquipSlot.MainHand);
                if (main == null) return "Fists";
                return main.Broken ? main.Name + " (broken)" : main.Name;
            }
        }

        public string RangedWeaponName
        {
            get
            {
                var item = EquippedItem(EquipSlot.Ranged);
                if (item == null) return "-";
                return item.Broken ? item.Name + " (broken)" : item.Name;
            }
        }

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

        /// <summary>What is in a slot, broken or not.</summary>
        public ItemInstance EquippedItem(EquipSlot slot) =>
            equipment.TryGetValue(slot, out var item) ? item : null;

        /// <summary>The definition in a slot, broken or not.</summary>
        public ItemDefinition Equipped(EquipSlot slot) => EquippedItem(slot)?.Definition;

        /// <summary>Everything equipped, slot by slot.</summary>
        public IEnumerable<KeyValuePair<EquipSlot, ItemInstance>> Equipment => equipment;

        private ItemInstance Working(EquipSlot slot)
        {
            var item = EquippedItem(slot);
            return item != null && !item.Broken ? item : null;
        }

        /// <summary>Where an item goes when equipped without choosing a slot: rings take a free ring slot first.</summary>
        public EquipSlot SlotFor(ItemDefinition item)
        {
            if (item == null) return EquipSlot.None;
            if (item.type == ItemType.Ring && EquippedItem(EquipSlot.Ring1) != null && EquippedItem(EquipSlot.Ring2) == null)
                return EquipSlot.Ring2;
            return item.Slot;
        }

        /// <summary>
        /// Can this character put the item in that slot? Weapons, armor and shields that name a skill need that
        /// skill (rank 1 or more), like the old games: no Plate without the Plate skill. Nothing goes in the off hand
        /// while a two-handed weapon is held.
        /// </summary>
        public EquipCheck CheckEquip(ItemInstance item, EquipSlot slot)
        {
            if (IsDead) return EquipCheck.Dead;
            var definition = item?.Definition;
            if (definition == null || !definition.IsEquippable || !definition.Fits(slot)) return EquipCheck.NotEquippable;
            if (definition.skill != null && SkillRank(definition.skill) <= 0) return EquipCheck.MissingSkill;
            if (slot == EquipSlot.OffHand)
            {
                var main = Equipped(EquipSlot.MainHand);
                if (main != null && main.twoHanded) return EquipCheck.HandsFull;
            }
            return EquipCheck.Ok;
        }

        /// <summary>CheckEquip for an item's usual slot.</summary>
        public EquipCheck CheckEquip(ItemDefinition item) =>
            CheckEquip(item != null ? new ItemInstance(item) : null, SlotFor(item));

        /// <summary>
        /// Puts the item in the slot (after CheckEquip) and returns what it pushed out: first what was in that slot,
        /// then the off-hand item when a two-handed weapon goes into the main hand. Null if it can't be equipped.
        /// </summary>
        public List<ItemInstance> Equip(ItemInstance item, EquipSlot slot)
        {
            if (CheckEquip(item, slot) != EquipCheck.Ok) return null;
            var displaced = DisplacedBy(item, slot);
            ApplyEquip(item, slot);
            return displaced;
        }

        private List<ItemInstance> DisplacedBy(ItemInstance item, EquipSlot slot)
        {
            var displaced = new List<ItemInstance>();
            var old = EquippedItem(slot);
            if (old != null) displaced.Add(old);
            if (slot == EquipSlot.MainHand && item.Definition.twoHanded)
            {
                var off = EquippedItem(EquipSlot.OffHand);
                if (off != null) displaced.Add(off);
            }
            return displaced;
        }

        private void ApplyEquip(ItemInstance item, EquipSlot slot)
        {
            // Clamp HP and SP once against the finished loadout, never against an intermediate one.
            if (slot == EquipSlot.MainHand && item.Definition.twoHanded) equipment.Remove(EquipSlot.OffHand);
            SetSlot(slot, item);
        }

        /// <summary>Equips a new copy of a definition in its usual slot (tests, debugging). Returns what was displaced.</summary>
        public List<ItemInstance> Equip(ItemDefinition item) =>
            item == null ? null : Equip(new ItemInstance(item), SlotFor(item));

        /// <summary>Empties a slot and returns the item that was in it. Allowed for the dead (to strip their gear).</summary>
        public ItemInstance Unequip(EquipSlot slot)
        {
            var old = EquippedItem(slot);
            SetSlot(slot, null);
            return old;
        }

        private void SetSlot(EquipSlot slot, ItemInstance item)
        {
            if (slot == EquipSlot.None) return;
            if (item == null) equipment.Remove(slot);
            else equipment[slot] = item;
            // Equipment changes bonuses (and so max HP/SP); never leave current above max.
            equipmentBonuses = null;
            CurrentHitPoints = Mathf.Min(CurrentHitPoints, MaxHitPoints);
            CurrentSpellPoints = Mathf.Min(CurrentSpellPoints, MaxSpellPoints);
        }

        /// <summary>
        /// Equips an item from this character's backpack in its usual slot. What it replaces goes into the backpack,
        /// where the new item was if it fits there, otherwise anywhere it fits. If something fits nowhere nothing changes.
        /// </summary>
        public EquipCheck TryEquipFromInventory(ItemInstance item)
        {
            if (item == null || !Inventory.Contains(item)) return EquipCheck.NotEquippable;
            var slot = SlotFor(item.Definition);
            var check = CheckEquip(item, slot);
            if (check != EquipCheck.Ok) return check;

            // Make room for displaced gear before touching equipment or derived stats.
            var displaced = DisplacedBy(item, slot);
            int x = item.X, y = item.Y;
            Inventory.Remove(item);
            for (int i = 0; i < displaced.Count; i++)
            {
                var old = displaced[i];
                if ((i == 0 && Inventory.TryPlace(old, x, y)) || Inventory.TryAdd(old)) continue;

                for (int j = 0; j < i; j++) Inventory.Remove(displaced[j]);
                Inventory.TryPlace(item, x, y);
                return EquipCheck.NoRoomForOldItem;
            }
            ApplyEquip(item, slot);
            return EquipCheck.Ok;
        }

        /// <summary>Moves an equipped item into the backpack. False if the slot is empty or there is no room.</summary>
        public bool TryUnequipToInventory(EquipSlot slot)
        {
            var item = EquippedItem(slot);
            if (item == null || !Inventory.TryAdd(item)) return false;
            Unequip(slot);
            return true;
        }

        public bool IsEquipped(ItemInstance item) => item != null && equipment.ContainsValue(item);

        /// <summary>Breaks one random equipped item that can break. Returns it, or null if nothing could break.</summary>
        public ItemInstance BreakRandomEquipped(IRandomSource random)
        {
            var candidates = new List<ItemInstance>();
            foreach (var slot in Slots)
            {
                var item = EquippedItem(slot);
                if (ItemRules.CanBreak(item)) candidates.Add(item);
            }
            if (candidates.Count == 0) return null;
            var broken = candidates[random.Range(0, candidates.Count)];
            broken.Broken = true;
            EquipmentChanged();
            return broken;
        }

        /// <summary>
        /// Identify/repair power from a skill found by id (e.g. "skill.appraisal"): rank (plus item ranks) times the
        /// mastery multiplier. 0 if the character lacks the skill.
        /// </summary>
        public int SkillPowerById(string skillId, SkillMastery minimum = SkillMastery.None)
        {
            foreach (var entry in Skills.Entries)
            {
                if (entry.Skill == null || entry.Skill.Id != skillId) continue;
                if (MasteryIn(entry.Skill) < minimum) return 0;
                return ItemRules.SkillPower(entry.Rank + EquipmentBonuses.SkillRanks(entry.Skill), MasteryIn(entry.Skill));
            }
            return 0;
        }

        /// <summary>Every item this character carries: equipped first, then the backpack.</summary>
        public IEnumerable<ItemInstance> AllItems()
        {
            foreach (var slot in Slots)
            {
                var item = EquippedItem(slot);
                if (item != null) yield return item;
            }
            foreach (var item in Inventory.Items) yield return item;
        }

        /// <summary>Item regeneration (Mossmending, Welling): every 10 s of game time.</summary>
        public void TickRegeneration(float seconds)
        {
            if (IsDead) return;
            var e = EquipmentBonuses;
            if (e.regenHitPoints <= 0 && e.regenSpellPoints <= 0) { regenTimer = 0f; return; }
            regenTimer += seconds;
            while (regenTimer >= 10f)
            {
                regenTimer -= 10f;
                Heal(e.regenHitPoints);
                CurrentSpellPoints = Mathf.Min(MaxSpellPoints, CurrentSpellPoints + e.regenSpellPoints);
            }
        }

        public DrinkCheck CheckDrink(ItemDefinition item)
        {
            if (IsDead) return DrinkCheck.Dead;
            if (item == null || !item.IsConsumable) return DrinkCheck.NotConsumable;
            bool helpsHp = item.restoreHitPoints > 0 && CurrentHitPoints < MaxHitPoints;
            bool helpsSp = item.restoreSpellPoints > 0 && CurrentSpellPoints < MaxSpellPoints;
            if (helpsHp && !helpsSp && EquipmentBonuses.blocksHealingPotions) return DrinkCheck.HealingBlocked;
            return helpsHp || helpsSp ? DrinkCheck.Ok : DrinkCheck.NothingToRestore;
        }

        /// <summary>Applies a potion's effect (it does not touch any inventory). Returns HP restored, or -1 if it can't be drunk.</summary>
        public int Drink(ItemDefinition item)
        {
            if (CheckDrink(item) != DrinkCheck.Ok) return -1;
            int healed = EquipmentBonuses.blocksHealingPotions ? 0 : Heal(item.restoreHitPoints);
            CurrentSpellPoints = Mathf.Min(MaxSpellPoints, CurrentSpellPoints + item.restoreSpellPoints);
            return healed;
        }

        // ---------- actions ----------

        private int MeleeDiceCount => Weapon != null ? Weapon.damageDiceCount : 1;
        private int MeleeDiceSides => Weapon != null ? Weapon.damageDiceSides : 2;
        private int MeleeDamageBonus =>
            (Weapon != null ? Weapon.damageBonus : 0) + CombatFormulas.AttributeBonus(EffectiveAttributes.might) +
            SkillBonuses.damage + EquipmentBonuses.damage;
        private int OffHandMin => OffHandWeapon != null ? OffHandWeapon.damageDiceCount + OffHandWeapon.damageBonus : 0;
        private int OffHandMax => OffHandWeapon != null
            ? OffHandWeapon.damageDiceCount * Mathf.Max(1, OffHandWeapon.damageDiceSides) + OffHandWeapon.damageBonus : 0;

        /// <summary>
        /// Physical damage for a melee hit: weapon dice + weapon bonus + Might bonus + skill and item damage
        /// (unarmed 1d2), plus the off-hand weapon's dice and bonus. No resistances or riders.
        /// </summary>
        public int RollMeleeDamage(IRandomSource random)
        {
            int damage = CombatFormulas.RollDamage(random, MeleeDiceCount, MeleeDiceSides, MeleeDamageBonus);
            var off = OffHandWeapon;
            if (off != null) damage += CombatFormulas.RollDamage(random, off.damageDiceCount, off.damageDiceSides, off.damageBonus);
            return damage;
        }

        /// <summary>
        /// A full melee hit against a monster: physical damage (doubled by a matching bane), then each elemental
        /// rider, every part reduced by the target's resistance. At least 1.
        /// </summary>
        public MeleeHit RollMeleeHit(IRandomSource random, MonsterFamily family, Resistances resistances) =>
            ResolveHit(random, RollMeleeDamage(random), EquipmentBonuses.Melee, family, resistances);

        private int RangedDiceCount => RangedWeapon != null ? RangedWeapon.damageDiceCount : 0;
        private int RangedDiceSides => RangedWeapon != null ? RangedWeapon.damageDiceSides : 1;
        /// <summary>No Might bonus: a bow or firearm hits as hard as it is made to, as in the old games.</summary>
        private int RangedDamageBonus =>
            (RangedWeapon != null ? RangedWeapon.damageBonus : 0) + RangedSkillBonuses.damage + EquipmentBonuses.Ranged.damage;

        /// <summary>Physical damage for a shot: ranged weapon dice + its bonus + its skill and item damage. 0 without a ranged weapon.</summary>
        public int RollRangedDamage(IRandomSource random) =>
            HasRangedAttack ? CombatFormulas.RollDamage(random, RangedDiceCount, RangedDiceSides, RangedDamageBonus) : 0;

        /// <summary>A full shot against a monster: like a melee hit, but with the ranged weapon's damage and enchantments.</summary>
        public MeleeHit RollRangedHit(IRandomSource random, MonsterFamily family, Resistances resistances) =>
            ResolveHit(random, RollRangedDamage(random), EquipmentBonuses.Ranged, family, resistances);

        public int MinRangedDamage => HasRangedAttack ? Mathf.Max(1, RangedDiceCount + RangedDamageBonus) : 0;
        public int MaxRangedDamage => HasRangedAttack ? Mathf.Max(1, RangedDiceCount * Mathf.Max(1, RangedDiceSides) + RangedDamageBonus) : 0;

        /// <summary>Applies a bane, the target's resistances and each elemental rider to a rolled physical amount.</summary>
        private static MeleeHit ResolveHit(IRandomSource random, int physical, WeaponEffects weapon, MonsterFamily family, Resistances resistances)
        {
            var hit = new MeleeHit { bane = weapon.IsBaneTo(family) };
            if (hit.bane) physical *= 2;
            hit.physical = CombatFormulas.ResistedDamage(physical, resistances != null ? resistances.physical : 0);
            hit.total = hit.physical;
            var extra = new List<string>();
            foreach (var rider in weapon.riders)
            {
                int raw = CombatFormulas.RollDamage(random, rider.dice, rider.sides, 0);
                int dealt = CombatFormulas.ResistedDamage(raw, resistances != null ? resistances.Get(rider.type) : 0);
                hit.total += dealt;
                extra.Add($"{dealt} {rider.type.ToString().ToLowerInvariant()}");
            }
            hit.total = Mathf.Max(1, hit.total);
            hit.extra = extra.Count > 0 ? string.Join(", ", extra) : null;
            return hit;
        }

        /// <summary>Lowest and highest physical melee damage with the current weapons (for the character screen).</summary>
        public int MinMeleeDamage => Mathf.Max(1, MeleeDiceCount + MeleeDamageBonus + OffHandMin);
        public int MaxMeleeDamage => Mathf.Max(1, MeleeDiceCount * Mathf.Max(1, MeleeDiceSides) + MeleeDamageBonus + OffHandMax);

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

        /// <summary>Restores SP up to the maximum. Returns the amount restored. Not for the dead.</summary>
        public int RestoreSpellPoints(int amount)
        {
            if (IsDead || amount <= 0) return 0;
            int before = CurrentSpellPoints;
            CurrentSpellPoints = Mathf.Min(MaxSpellPoints, CurrentSpellPoints + amount);
            return CurrentSpellPoints - before;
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
            int percent = SkillBonuses.experiencePercent + EquipmentBonuses.experiencePercent;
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
                skillPoints = Skills.UnspentPoints,
                quickSpellId = QuickSpell != null ? QuickSpell.Id : null,
            };
            foreach (var slot in Slots)
            {
                var item = EquippedItem(slot);
                if (item == null) continue;
                var entry = item.ToSave<Save.EquippedItemSave>();
                entry.slot = slot.ToString();
                save.equipment.Add(entry);
            }
            foreach (var item in Inventory.Items)
            {
                var entry = item.ToSave<Save.InventoryItemSave>();
                entry.x = item.X;
                entry.y = item.Y;
                save.inventory.Add(entry);
            }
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
            };
            if (save.attributes != null) member.Attributes = save.attributes.Clone();

            // The saved equipment replaces the class's starting gear.
            member.equipment.Clear();
            if (save.equipment != null)
                foreach (var entry in save.equipment)
                {
                    if (entry == null) continue;
                    if (!System.Enum.TryParse(entry.slot, out EquipSlot slot) || slot == EquipSlot.None)
                    {
                        Debug.LogWarning($"Save has unknown equipment slot '{entry.slot}'; '{entry.id}' is skipped.");
                        continue;
                    }
                    var item = ItemInstance.FromSave(entry, database);
                    if (item != null) member.equipment[slot] = item;
                }
            member.equipmentBonuses = null;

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
                    var item = ItemInstance.FromSave(entry, database);
                    if (item == null) continue;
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
