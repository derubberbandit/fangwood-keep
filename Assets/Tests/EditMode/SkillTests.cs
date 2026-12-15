using System.Collections.Generic;
using Fangwood.Data;
using Fangwood.Party;
using NUnit.Framework;
using UnityEngine;

namespace Fangwood.Tests
{
    public class SkillTests
    {
        private readonly List<Object> created = new List<Object>();
        private SkillDefinition sword, plate, toughness, meditation, fire, scholarship;
        private ItemDefinition longsword, plateArmor;
        private CharacterClassDefinition fighter;

        private T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            created.Add(asset);
            return asset;
        }

        private SkillDefinition Skill(SkillAppliesWhen when, SkillTier basic, SkillTier expert = null)
        {
            var s = Make<SkillDefinition>();
            s.appliesWhen = when;
            s.basic = basic;
            s.expert = expert ?? basic;
            s.master = s.expert;
            s.grandmaster = s.expert;
            return s;
        }

        [SetUp]
        public void SetUp()
        {
            sword = Skill(SkillAppliesWhen.WieldingThisWeapon,
                new SkillTier("", attack: 1),
                new SkillTier("", attack: 1, damage: 0.5f, recovery: 0.1f));
            plate = Skill(SkillAppliesWhen.WearingThisArmor, new SkillTier("", armorClass: 1));
            toughness = Skill(SkillAppliesWhen.Always, new SkillTier("", hitPoints: 2));
            meditation = Skill(SkillAppliesWhen.Always, new SkillTier("", spellPoints: 3));
            scholarship = Skill(SkillAppliesWhen.Always, new SkillTier("", experience: 10));
            fire = Skill(SkillAppliesWhen.Never, new SkillTier("", attack: 99)); // Never: no passive bonus

            longsword = Make<ItemDefinition>();
            longsword.type = ItemType.Weapon;
            longsword.skill = sword;
            plateArmor = Make<ItemDefinition>();
            plateArmor.type = ItemType.Armor;
            plateArmor.armorClass = 10;
            plateArmor.skill = plate;

            fighter = Make<CharacterClassDefinition>();
            fighter.baseHitPoints = 20;
            fighter.hitPointsPerLevel = 4;
            fighter.baseRecovery = 1.5f;
            fighter.startingAttributes = new CharacterAttributes();
            fighter.startingWeapon = longsword;
            fighter.startingArmor = plateArmor;
            fighter.skills = new List<ClassSkillAccess>
            {
                new ClassSkillAccess { skill = sword, maxMastery = SkillMastery.Grandmaster, startingRank = 1 },
                new ClassSkillAccess { skill = plate, maxMastery = SkillMastery.Basic, startingRank = 2 },
                new ClassSkillAccess { skill = toughness, maxMastery = SkillMastery.Master, startingRank = 0 },
                new ClassSkillAccess { skill = fire, maxMastery = SkillMastery.Expert, startingRank = 1 },
                new ClassSkillAccess { skill = scholarship, maxMastery = SkillMastery.Basic, startingRank = 0 },
            };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        [TestCase(0, SkillMastery.None)]
        [TestCase(1, SkillMastery.Basic)]
        [TestCase(3, SkillMastery.Basic)]
        [TestCase(4, SkillMastery.Expert)]
        [TestCase(6, SkillMastery.Expert)]
        [TestCase(7, SkillMastery.Master)]
        [TestCase(10, SkillMastery.Grandmaster)]
        [TestCase(25, SkillMastery.Grandmaster)]
        public void MasteryForRank_UsesThresholds(int rank, SkillMastery expected) =>
            Assert.AreEqual(expected, SkillRules.MasteryForRank(rank));

        [Test]
        public void EffectiveMastery_IsCappedByClass()
        {
            Assert.AreEqual(SkillMastery.Expert, SkillRules.EffectiveMastery(12, SkillMastery.Expert));
            Assert.AreEqual(SkillMastery.Basic, SkillRules.EffectiveMastery(3, SkillMastery.Grandmaster));
            Assert.AreEqual(SkillMastery.None, SkillRules.EffectiveMastery(0, SkillMastery.Grandmaster));
            Assert.AreEqual(SkillMastery.Basic, SkillRules.EffectiveMastery(5, SkillMastery.None), "a known skill is always at least Basic");
        }

        [Test]
        public void RankBonus_RoundsDown()
        {
            Assert.AreEqual(2, SkillRules.RankBonus(5, 0.5f));
            Assert.AreEqual(1, SkillRules.RankBonus(10, 0.1f));
            Assert.AreEqual(0, SkillRules.RankBonus(0, 3f));
        }

        [Test]
        public void NewMember_KnowsClassStartingSkills_Only()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.AreEqual(1, m.SkillRank(sword));
            Assert.AreEqual(2, m.SkillRank(plate));
            Assert.AreEqual(0, m.SkillRank(toughness));
            Assert.AreEqual(0, m.Skills.UnspentPoints);
        }

        [Test]
        public void RaisingCostsTheNextRank_AndNeedsPoints()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.IsFalse(m.TryRaiseSkill(sword), "no points yet");

            m.Skills.AddPoints(5);
            Assert.AreEqual(2, m.Skills.RaiseCost(sword));
            Assert.IsTrue(m.TryRaiseSkill(sword));   // 1 -> 2 costs 2
            Assert.AreEqual(3, m.Skills.UnspentPoints);
            Assert.IsTrue(m.TryRaiseSkill(sword));   // 2 -> 3 costs 3
            Assert.AreEqual(0, m.Skills.UnspentPoints);
            Assert.AreEqual(3, m.SkillRank(sword));
            Assert.IsFalse(m.TryRaiseSkill(sword));
        }

        [Test]
        public void UnknownSkill_CantBeRaised_ButCanBeLearnedIfClassAllows()
        {
            var m = new PartyMember("Aldric", fighter);
            m.Skills.AddPoints(50);
            Assert.IsFalse(m.TryRaiseSkill(toughness));
            Assert.IsTrue(m.LearnSkill(toughness));
            Assert.AreEqual(1, m.SkillRank(toughness));
            Assert.IsFalse(m.LearnSkill(meditation), "not on the fighter's list");
        }

        [Test]
        public void WeaponSkill_RaisesAttackRating_OnlyWithThatWeapon()
        {
            var withSkill = new PartyMember("A", fighter);
            fighter.startingWeapon = null;
            var unarmed = new PartyMember("B", fighter);

            // Base AR at Accuracy 10 is 10. Sword rank 1 at Basic: +1.
            Assert.AreEqual(11, withSkill.AttackRating);
            Assert.AreEqual(10, unarmed.AttackRating);
        }

        [Test]
        public void ExpertWeaponSkill_AddsDamageAndQuickerRecovery()
        {
            var m = new PartyMember("A", fighter);
            m.Skills.SetRank(sword, 4); // Expert: +1 attack, +0.5 damage, 10% quicker per rank (capped at 50%)
            var b = m.SkillBonuses;
            Assert.AreEqual(4, b.attack);
            Assert.AreEqual(2, b.damage);
            Assert.AreEqual(0.4f, b.recoveryReduction, 1e-5);
            Assert.AreEqual(1.5f * 0.6f, m.AttackRecoveryTime, 1e-4);

            m.Skills.SetRank(sword, 9);
            Assert.AreEqual(SkillRules.MaxRecoveryReduction, m.SkillBonuses.recoveryReduction, 1e-5);
        }

        [Test]
        public void ArmorSkill_AddsArmorClass_UsingClassCappedMastery()
        {
            var m = new PartyMember("A", fighter);
            // 1 base + 10 plate + plate rank 2 x 1 AC.
            Assert.AreEqual(13, m.ArmorClass);
            m.TemporaryArmorClass = 5;
            Assert.AreEqual(18, m.ArmorClass);
        }

        [Test]
        public void NeverSkills_GiveNoPassiveBonus()
        {
            var m = new PartyMember("A", fighter);
            Assert.AreEqual(1, m.SkillRank(fire));
            Assert.AreEqual(11, m.AttackRating, "Fire's tier says +99 attack but it never applies passively");
        }

        [Test]
        public void Toughness_AddsMaxHp_AndGrantsItWhenRaised()
        {
            var m = new PartyMember("A", fighter);
            int baseMax = m.MaxHitPoints;
            m.TakeDamage(5);
            m.LearnSkill(toughness); // +2 HP at rank 1
            Assert.AreEqual(baseMax + 2, m.MaxHitPoints);
            Assert.AreEqual(baseMax - 5 + 2, m.CurrentHitPoints, "the new HP is added, damage stays");
        }

        [Test]
        public void Meditation_NeedsASpellPointPool()
        {
            fighter.skills.Add(new ClassSkillAccess { skill = meditation, maxMastery = SkillMastery.Master, startingRank = 2 });
            var noMagic = new PartyMember("A", fighter);
            Assert.AreEqual(0, noMagic.MaxSpellPoints);

            fighter.spellPointAttribute = SpellPointAttribute.Intellect;
            fighter.baseSpellPoints = 10;
            var caster = new PartyMember("B", fighter);
            Assert.AreEqual(10 + 6, caster.MaxSpellPoints);
        }

        [Test]
        public void LevelUp_GrantsSkillPoints()
        {
            var m = new PartyMember("A", fighter);
            int levels = m.AddExperience(ExperienceTable.TotalForLevel(3));
            Assert.AreEqual(2, levels);
            Assert.AreEqual(2 * SkillRules.SkillPointsPerLevel, m.Skills.UnspentPoints);
        }

        [Test]
        public void Scholarship_AddsExperiencePercent()
        {
            var m = new PartyMember("A", fighter);
            m.LearnSkill(scholarship);
            m.Skills.SetRank(scholarship, 3); // Basic (class cap), 10% per rank = 30%
            m.AddExperience(100);
            Assert.AreEqual(130, m.Experience);
        }

        [Test]
        public void SetRank_ZeroForgets()
        {
            var skills = new CharacterSkills();
            skills.SetRank(sword, 3);
            Assert.AreEqual(3, skills.RankOf(sword));
            skills.SetRank(sword, 0);
            Assert.IsFalse(skills.Knows(sword));
        }

        [Test]
        public void Applies_FollowsEquipment()
        {
            var unarmored = Skill(SkillAppliesWhen.Unarmored, new SkillTier());
            var robes = Make<ItemDefinition>();
            Assert.IsTrue(SkillRules.Applies(unarmored, null, null, null));
            Assert.IsTrue(SkillRules.Applies(unarmored, null, robes, null), "armor without a skill counts as unarmored");
            Assert.IsFalse(SkillRules.Applies(unarmored, null, plateArmor, null));
            Assert.IsTrue(SkillRules.Applies(plate, null, plateArmor, null));
            Assert.IsFalse(SkillRules.Applies(sword, null, plateArmor, null));
        }
    }
}
