using Fangwood.Combat;
using Fangwood.Data;
using Fangwood.Party;
using NUnit.Framework;
using UnityEngine;

namespace Fangwood.Tests
{
    public class PartyTests
    {
        private CharacterClassDefinition fighter;
        private ItemDefinition dagger;

        [SetUp]
        public void SetUp()
        {
            dagger = ScriptableObject.CreateInstance<ItemDefinition>();
            dagger.type = ItemType.Weapon;
            dagger.damageDiceCount = 1;
            dagger.damageDiceSides = 4;
            dagger.recoveryMultiplier = 0.8f;

            fighter = ScriptableObject.CreateInstance<CharacterClassDefinition>();
            fighter.baseHitPoints = 18;
            fighter.hitPointsPerLevel = 4;
            fighter.reactionTime = 1f;
            fighter.baseRecovery = 1.5f;
            fighter.startingAttributes = new CharacterAttributes { endurance = 16, speed = 10 };
            fighter.startingWeapon = dagger;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(fighter);
            Object.DestroyImmediate(dagger);
        }

        [Test]
        public void NewMember_StartsAtFullHealth_AndReady()
        {
            var m = new PartyMember("Aldric", fighter);
            Assert.AreEqual(24, m.MaxHitPoints);
            Assert.AreEqual(24, m.CurrentHitPoints);
            Assert.IsTrue(m.IsReady);
        }

        [Test]
        public void WeaponRecoveryMultiplierApplies() =>
            Assert.AreEqual(1.2f, new PartyMember("A", fighter).AttackRecoveryTime, 1e-5);

        [Test]
        public void ClassAttributesAreCopied_NotShared()
        {
            var m = new PartyMember("A", fighter);
            m.Attributes.might = 99;
            Assert.AreEqual(10, fighter.startingAttributes.might);
        }

        [Test]
        public void DamageCanKill_AndDeadCannotHealOrAct()
        {
            var m = new PartyMember("A", fighter);
            m.TakeDamage(100);
            Assert.IsTrue(m.IsDead);
            Assert.IsFalse(m.CanAct);
            Assert.AreEqual(0, m.Heal(10));
        }

        [Test]
        public void ExperienceLevelsUp_AndGrantsHitPoints()
        {
            var m = new PartyMember("A", fighter);
            m.TakeDamage(10);
            int gained = m.AddExperience(1000);
            Assert.AreEqual(1, gained);
            Assert.AreEqual(2, m.Level);
            Assert.AreEqual(28, m.MaxHitPoints);
            Assert.AreEqual(18, m.CurrentHitPoints); // 14 + 4 gained
        }

        [Test]
        public void ExperienceTable_Curve()
        {
            Assert.AreEqual(0, ExperienceTable.TotalForLevel(1));
            Assert.AreEqual(1000, ExperienceTable.TotalForLevel(2));
            Assert.AreEqual(3000, ExperienceTable.TotalForLevel(3));
            Assert.AreEqual(1, ExperienceTable.LevelForExperience(999));
            Assert.AreEqual(3, ExperienceTable.LevelForExperience(3000));
        }

        [Test]
        public void SaveRoundTrip_KeepsProgress()
        {
            var db = ScriptableObject.CreateInstance<GameDatabase>();
            SetId(fighter, "class.fighter");
            SetId(dagger, "item.dagger");
            db.classes.Add(fighter);
            db.items.Add(dagger);

            var m = new PartyMember("Aldric", fighter);
            m.AddExperience(1500);
            m.TakeDamage(5);

            var restored = PartyMember.FromSave(m.ToSave(), db);
            Assert.AreEqual("Aldric", restored.Name);
            Assert.AreEqual(m.Level, restored.Level);
            Assert.AreEqual(m.Experience, restored.Experience);
            Assert.AreEqual(m.CurrentHitPoints, restored.CurrentHitPoints);
            Assert.AreSame(dagger, restored.Weapon);
            Object.DestroyImmediate(db);
        }

        [Test]
        public void PortraitClick_SelectsOnlyReadyMembers()
        {
            var go = new GameObject("Party");
            var party = go.AddComponent<PartyManager>();
            var a = new PartyMember("A", fighter);
            var b = new PartyMember("B", fighter);
            var c = new PartyMember("C", fighter);
            var d = new PartyMember("D", fighter);
            party.SetMembers(new[] { a, b, c, d }, 0);

            Assert.IsTrue(party.TrySelectReadyMember(2), "a ready member can be clicked");
            Assert.AreEqual(2, party.ActiveMemberIndex);

            b.BeginRecovery(1f);
            Assert.IsFalse(party.TrySelectReadyMember(1), "still recovering");
            Assert.AreEqual(2, party.ActiveMemberIndex, "selection unchanged");

            d.TakeDamage(9999);
            Assert.IsFalse(party.TrySelectReadyMember(3), "dead");
            Assert.IsFalse(party.TrySelectReadyMember(7), "out of range");
            Assert.AreEqual(2, party.ActiveMemberIndex);

            b.AdvanceRecovery(1f);
            Assert.IsTrue(party.TrySelectReadyMember(1), "recovered again");
            Assert.AreEqual(1, party.ActiveMemberIndex);
            Object.DestroyImmediate(go);
        }

        private static void SetId(GameDataAsset asset, string id)
        {
            var field = typeof(GameDataAsset).GetField("id", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field.SetValue(asset, id);
        }
    }
}
