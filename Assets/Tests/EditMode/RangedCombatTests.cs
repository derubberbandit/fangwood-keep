using System.Collections.Generic;
using Fangwood.Data;
using Fangwood.Items;
using Fangwood.Party;
using Fangwood.Save;
using NUnit.Framework;
using UnityEngine;

namespace Fangwood.Tests
{
    /// <summary>Ranged attacks: when a member shoots, the Bow skill, ranged damage/recovery and ranged-slot enchantments.</summary>
    public class RangedCombatTests
    {
        private readonly List<Object> created = new List<Object>();
        private SkillDefinition swordSkill, bowSkill;
        private ItemDefinition sword, bow, crossbow;
        private EnchantmentDefinition emberbrand, gravebane;
        private CharacterClassDefinition fighter;
        private GameDatabase database;

        private T Make<T>(string id = null) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            created.Add(asset);
            if (id != null && asset is GameDataAsset data)
                typeof(GameDataAsset).GetField("id", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .SetValue(data, id);
            return asset;
        }

        private SkillDefinition WeaponSkill(string id, SkillTier basic, SkillTier expert)
        {
            var skill = Make<SkillDefinition>(id);
            skill.category = SkillCategory.Weapon;
            skill.appliesWhen = SkillAppliesWhen.WieldingThisWeapon;
            skill.basic = basic;
            skill.expert = expert;
            return skill;
        }

        private ItemDefinition Weapon(string id, SkillDefinition skill, int dice, int sides, int bonus, float recovery, bool ranged)
        {
            var item = Make<ItemDefinition>(id);
            item.name = id;
            item.type = ItemType.Weapon;
            item.skill = skill;
            item.damageDiceCount = dice;
            item.damageDiceSides = sides;
            item.damageBonus = bonus;
            item.recoveryMultiplier = recovery;
            item.isRanged = ranged;
            return item;
        }

        [SetUp]
        public void SetUp()
        {
            swordSkill = WeaponSkill("skill.sword", new SkillTier("", attack: 1), new SkillTier("", attack: 1));
            bowSkill = WeaponSkill("skill.bow", new SkillTier("", attack: 1),
                new SkillTier("", attack: 1, damage: 0.5f, recovery: 0.02f));

            sword = Weapon("item.sword", swordSkill, 1, 6, 2, 1.0f, false);
            bow = Weapon("item.shortbow", bowSkill, 1, 5, 0, 1.2f, true);
            crossbow = Weapon("item.light_crossbow", bowSkill, 1, 6, 1, 1.4f, true);

            emberbrand = Make<EnchantmentDefinition>("ench.emberbrand");
            emberbrand.kind = EnchantmentKind.Special;
            emberbrand.effect = EnchantEffect.ElementalDamage;
            emberbrand.allowedOn = EnchantTarget.Weapons;
            emberbrand.damageType = DamageType.Fire;
            emberbrand.diceSides = 6;
            gravebane = Make<EnchantmentDefinition>("ench.gravebane");
            gravebane.kind = EnchantmentKind.Special;
            gravebane.effect = EnchantEffect.Bane;
            gravebane.allowedOn = EnchantTarget.Weapons;
            gravebane.monsterFamily = MonsterFamily.Undead;

            fighter = Make<CharacterClassDefinition>("class.fighter");
            fighter.baseHitPoints = 20;
            fighter.baseRecovery = 1f;
            fighter.startingAttributes = new CharacterAttributes { might = 20 }; // +5 might bonus: melee only
            fighter.startingWeapon = sword;
            fighter.startingRangedWeapon = bow;
            fighter.skills = new List<ClassSkillAccess>
            {
                new ClassSkillAccess { skill = swordSkill, maxMastery = SkillMastery.Master, startingRank = 1 },
                new ClassSkillAccess { skill = bowSkill, maxMastery = SkillMastery.Master, startingRank = 3 },
            };

            database = Make<GameDatabase>();
            database.classes.Add(fighter);
            database.items.AddRange(new[] { sword, bow, crossbow });
            database.skills.AddRange(new[] { swordSkill, bowSkill });
            database.enchantments.AddRange(new[] { emberbrand, gravebane });
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private static ItemInstance With(ItemDefinition definition, params (EnchantmentDefinition e, int m)[] rolls)
        {
            var item = new ItemInstance(definition) { TreasureLevel = 3 };
            foreach (var r in rolls) item.Enchantments.Add(new EnchantmentRoll(r.e, r.m));
            return item;
        }

        [Test]
        public void LaunchOffset_SpreadsShotsAcrossThePortraitRow()
        {
            Assert.AreEqual(-0.4f, PartyManager.LaunchOffset(0, 4, 0.8f), 1e-5f, "first portrait: left end");
            Assert.AreEqual(-0.4f / 3f, PartyManager.LaunchOffset(1, 4, 0.8f), 1e-5f);
            Assert.AreEqual(0.4f, PartyManager.LaunchOffset(3, 4, 0.8f), 1e-5f, "last portrait: right end");
            Assert.AreEqual(0f, PartyManager.LaunchOffset(0, 1, 0.8f), "alone: centre");
            Assert.AreEqual(0f, PartyManager.LaunchOffset(-1, 4, 0.8f), "not in the party: centre");
            Assert.AreEqual(0f, PartyManager.LaunchOffset(2, 4, 0f), "spread 0: centre");
        }

        [Test]
        public void StartingRangedWeapon_GoesInTheRangedSlot()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.AreSame(bow, m.RangedWeapon);
            Assert.AreSame(sword, m.Weapon, "the bow never takes the hands");
            Assert.IsTrue(m.HasRangedAttack);
        }

        [Test]
        public void ChooseAttack_ShootsUnlessTheTargetIsInMeleeReach()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.AreEqual(AttackKind.Ranged, m.ChooseAttack(targetInMeleeReach: false), "out of reach, or no target at all");
            Assert.AreEqual(AttackKind.Melee, m.ChooseAttack(targetInMeleeReach: true));

            m.EquippedItem(EquipSlot.Ranged).Broken = true;
            m.EquipmentChanged();
            Assert.IsFalse(m.HasRangedAttack, "a broken bow can't shoot");
            Assert.AreEqual(AttackKind.Melee, m.ChooseAttack(false));

            m.Unequip(EquipSlot.Ranged);
            Assert.AreEqual(AttackKind.Melee, m.ChooseAttack(false), "no ranged weapon: swing at air");
            Assert.AreEqual(0, m.RangedAttackRating);
        }

        [Test]
        public void RangedAttackRating_UsesTheBowSkill_MeleeUsesTheSwordSkill()
        {
            var m = new PartyMember("Aldric", fighter);
            // Accuracy 10: base 10. Sword rank 1 = +1, Bow rank 3 = +3.
            Assert.AreEqual(11, m.AttackRating);
            Assert.AreEqual(13, m.RangedAttackRating);
        }

        [Test]
        public void RangedDamage_HasNoMightBonus_AndUsesBowSkillDamage()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.AreEqual(1, m.MinRangedDamage);
            Assert.AreEqual(5, m.MaxRangedDamage, "1d5, might 20 adds nothing to a shot");
            Assert.AreEqual(5, m.RollRangedDamage(new MaxRandom()));
            Assert.AreEqual(6 + 2 + 5, m.MaxMeleeDamage, "melee still adds the might bonus");

            // Bow rank 4 reaches Expert: +0.5 damage per rank = +2.
            m.Skills.SetRank(bowSkill, 4);
            Assert.AreEqual(7, m.MaxRangedDamage);
        }

        [Test]
        public void RangedRecovery_UsesTheRangedWeapon_AndItsSkill()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.AreEqual(1.0f, m.AttackRecoveryTime, 1e-4f, "sword 1.0");
            Assert.AreEqual(1.2f, m.RangedRecoveryTime, 1e-4f, "bow 1.2, no reduction at Basic");
            Assert.AreEqual(1.2f, m.RecoveryTimeFor(AttackKind.Ranged), 1e-4f);
            Assert.AreEqual(1.0f, m.RecoveryTimeFor(AttackKind.Melee), 1e-4f);

            m.Equip(new ItemInstance(crossbow), EquipSlot.Ranged);
            Assert.AreEqual(1.4f, m.RangedRecoveryTime, 1e-4f, "crossbows are slower");
            m.Skills.SetRank(bowSkill, 5); // Expert: 2% per rank = 10%
            Assert.AreEqual(1.4f * 0.9f, m.RangedRecoveryTime, 1e-4f);
            Assert.AreEqual(1.0f, m.AttackRecoveryTime, 1e-4f, "the Bow skill doesn't speed up the sword");
        }

        [Test]
        public void WeaponEnchantments_CountOnlyForTheirOwnKindOfAttack()
        {
            var m = new PartyMember("Aldric", fighter);
            m.Equip(With(bow, (emberbrand, 2), (gravebane, 1)), EquipSlot.Ranged);

            Assert.AreEqual(1, m.EquipmentBonuses.Ranged.riders.Count);
            Assert.AreEqual(0, m.EquipmentBonuses.Melee.riders.Count, "a flaming bow doesn't set the sword alight");
            Assert.IsFalse(m.EquipmentBonuses.IsBaneTo(MonsterFamily.Undead), "melee bane check");

            var plain = m.RollRangedHit(new MaxRandom(), MonsterFamily.Beast, null);
            Assert.AreEqual(5, plain.physical);
            Assert.AreEqual(5 + 12, plain.total, "2d6 fire at max");
            var undead = m.RollRangedHit(new MaxRandom(), MonsterFamily.Undead, new Resistances { fire = 50 });
            Assert.IsTrue(undead.bane);
            Assert.AreEqual(10, undead.physical);
            Assert.AreEqual(10 + 6, undead.total);

            var melee = m.RollMeleeHit(new MaxRandom(), MonsterFamily.Undead, null);
            Assert.IsFalse(melee.bane);
            Assert.IsNull(melee.extra);
        }

        [Test]
        public void UnidentifiedBow_ShootsWithBaseStatsOnly()
        {
            var m = new PartyMember("Aldric", fighter);
            var item = With(bow, (emberbrand, 2));
            item.Identified = false;
            m.Equip(item, EquipSlot.Ranged);
            Assert.IsTrue(m.HasRangedAttack);
            Assert.AreEqual(0, m.EquipmentBonuses.Ranged.riders.Count);
        }

        [Test]
        public void BowNeedsTheBowSkill_AndNeverFitsTheHands()
        {
            var noBow = Make<CharacterClassDefinition>("class.mage");
            noBow.startingAttributes = new CharacterAttributes();
            var m = new PartyMember("Mira", noBow);
            Assert.AreEqual(EquipCheck.MissingSkill, m.CheckEquip(new ItemInstance(bow), EquipSlot.Ranged));
            Assert.IsFalse(m.HasRangedAttack);

            var f = new PartyMember("Aldric", fighter);
            Assert.AreEqual(EquipSlot.Ranged, crossbow.Slot);
            Assert.AreEqual(EquipCheck.NotEquippable, f.CheckEquip(new ItemInstance(crossbow), EquipSlot.MainHand));
        }

        [Test]
        public void RangedWeapon_RoundTripsThroughSave()
        {
            var m = new PartyMember("Aldric", fighter);
            m.Equip(With(crossbow, (emberbrand, 1)), EquipSlot.Ranged);
            var data = new SaveData();
            data.party.Add(m.ToSave());
            var restored = PartyMember.FromSave(SaveSystem.FromJson(SaveSystem.ToJson(data)).party[0], database);
            Assert.AreSame(crossbow, restored.RangedWeapon);
            Assert.AreEqual(1, restored.EquipmentBonuses.Ranged.riders.Count);
            Assert.AreEqual(m.RangedRecoveryTime, restored.RangedRecoveryTime, 1e-5f);
        }
    }
}
