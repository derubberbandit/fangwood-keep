using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Data;
using Fangwood.Magic;
using Fangwood.Party;
using Fangwood.Save;
using NUnit.Framework;
using UnityEngine;

namespace Fangwood.Tests
{
    /// <summary>Always rolls the highest face (or a fixed float), so dice results are exact.</summary>
    internal class MaxRandom : IRandomSource
    {
        public float Value() => 0.999f;
        public int Range(int minInclusive, int maxExclusive) => maxExclusive - 1;
    }

    public class SpellTests
    {
        private readonly List<Object> created = new List<Object>();
        private SkillDefinition fire, mending;
        private SpellDefinition dart, burst, mend, ward;
        private CharacterClassDefinition mage;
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

        [SetUp]
        public void SetUp()
        {
            fire = Make<SkillDefinition>("skill.fire_magic");
            fire.category = SkillCategory.Magic;
            mending = Make<SkillDefinition>("skill.mending_magic");
            mending.category = SkillCategory.Magic;

            dart = Make<SpellDefinition>("spell.ember_dart");
            dart.school = fire;
            dart.spellPointCost = 4;
            dart.recovery = 1.5f;
            dart.dicePerRank = 1;
            dart.diceSides = 4;
            dart.flatAmount = 2;

            burst = Make<SpellDefinition>("spell.cinder_burst");
            burst.school = fire;
            burst.requiredMastery = SkillMastery.Expert;
            burst.spellPointCost = 8;
            burst.targeting = SpellTargeting.ProjectileBurst;

            mend = Make<SpellDefinition>("spell.mend_wounds");
            mend.school = mending;
            mend.targeting = SpellTargeting.InjuredAlly;
            mend.effect = SpellEffect.Heal;

            ward = Make<SpellDefinition>("spell.stone_ward");
            ward.targeting = SpellTargeting.Party;
            ward.effect = SpellEffect.ArmorClass;
            ward.durationBase = 90f;
            ward.durationPerRank = 15f;
            ward.magnitudeBase = 3f;
            ward.magnitudePerRank = 1f;

            mage = Make<CharacterClassDefinition>("class.mage");
            mage.baseHitPoints = 10;
            mage.spellPointAttribute = SpellPointAttribute.Intellect;
            mage.baseSpellPoints = 20;
            mage.spellPointsPerLevel = 3;
            mage.baseRecovery = 1.5f;
            mage.startingAttributes = new CharacterAttributes { speed = 14 }; // Speed factor 1.3
            mage.skills = new List<ClassSkillAccess>
            {
                new ClassSkillAccess { skill = fire, maxMastery = SkillMastery.Grandmaster, startingRank = 1 },
            };
            mage.startingSpells = new List<SpellDefinition> { dart, burst, mend };

            database = Make<GameDatabase>();
            database.classes.Add(mage);
            database.skills.Add(fire);
            database.skills.Add(mending);
            database.spells.AddRange(new[] { dart, burst, mend, ward });
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        [Test]
        public void StartingSpells_AreKnown_FirstIsQuickSpell()
        {
            var m = new PartyMember("Oriel", mage);
            Assert.AreEqual(3, m.KnownSpells.Count);
            Assert.AreSame(dart, m.QuickSpell);
            Assert.IsFalse(m.SetQuickSpell(ward), "can't quick-cast an unknown spell");
            Assert.IsTrue(m.SetQuickSpell(burst));
            Assert.AreSame(burst, m.QuickSpell);
        }

        [Test]
        public void CheckCast_CoversEveryRefusal()
        {
            var m = new PartyMember("Oriel", mage);
            Assert.AreEqual(SpellCastCheck.Ok, m.CheckCast(dart));
            Assert.AreEqual(SpellCastCheck.UnknownSpell, m.CheckCast(ward));
            Assert.AreEqual(SpellCastCheck.MasteryTooLow, m.CheckCast(burst));
            Assert.AreEqual(SpellCastCheck.NoSchoolSkill, m.CheckCast(mend));

            m.Skills.SetRank(fire, SkillRules.ExpertRank);
            Assert.AreEqual(SpellCastCheck.Ok, m.CheckCast(burst));

            while (m.TrySpendSpellPoints(4)) { }
            Assert.AreEqual(SpellCastCheck.NotEnoughSpellPoints, m.CheckCast(dart));

            m.TakeDamage(999);
            Assert.AreEqual(SpellCastCheck.Dead, m.CheckCast(dart));
        }

        [Test]
        public void MasteryCap_BlocksSpellsAboveIt()
        {
            mage.skills[0].maxMastery = SkillMastery.Basic;
            var m = new PartyMember("Oriel", mage);
            m.Skills.SetRank(fire, 10);
            Assert.AreEqual(SpellCastCheck.MasteryTooLow, m.CheckCast(burst));
        }

        [Test]
        public void Amount_ScalesWithRank()
        {
            var max = new MaxRandom();
            Assert.AreEqual(2 + 4, SpellRules.RollAmount(max, dart, 1));
            Assert.AreEqual(2 + 4 * 5, SpellRules.RollAmount(max, dart, 5));
            Assert.AreEqual("5d4+2", SpellRules.DescribeAmount(dart, 5));
        }

        [Test]
        public void SpellPower_IsSchoolRank()
        {
            var m = new PartyMember("Oriel", mage);
            Assert.AreEqual(1, m.SpellPower(dart));
            m.Skills.SetRank(fire, 6);
            Assert.AreEqual(6, m.SpellPower(dart));
        }

        [Test]
        public void DurationAndMagnitude_ScaleWithRank()
        {
            Assert.AreEqual(90f + 15f * 3, SpellRules.Duration(ward, 3), 1e-4);
            Assert.AreEqual(3f + 1f * 3, SpellRules.Magnitude(ward, 3), 1e-4);
        }

        [Test]
        public void SpellRecovery_IsDividedBySpeedFactor()
        {
            var m = new PartyMember("Oriel", mage);
            Assert.AreEqual(1.5f / 1.3f, m.SpellRecoveryTime(dart), 1e-4);
        }

        [Test]
        public void SkillsSpellsAndQuickSpell_SurviveASave()
        {
            var m = new PartyMember("Oriel", mage);
            m.Skills.SetRank(fire, 5);
            m.Skills.AddPoints(7);
            m.LearnSpell(ward);
            m.SetQuickSpell(ward);

            var json = SaveSystem.ToJson(new SaveData { party = { m.ToSave() } });
            var loaded = PartyMember.FromSave(SaveSystem.FromJson(json).party[0], database);

            Assert.AreEqual(5, loaded.SkillRank(fire));
            Assert.AreEqual(7, loaded.Skills.UnspentPoints);
            Assert.AreEqual(4, loaded.KnownSpells.Count);
            Assert.AreSame(ward, loaded.QuickSpell);
            Assert.AreEqual(m.CurrentSpellPoints, loaded.CurrentSpellPoints);
        }

        [Test]
        public void Version2Save_GetsClassSkillsAndSpells()
        {
            const string v2 = "{\"version\":2,\"sceneName\":\"TestRoom\",\"party\":[{\"name\":\"Oriel\",\"classId\":\"class.mage\",\"level\":1," +
                              "\"experience\":0,\"hitPoints\":10,\"spellPoints\":20,\"knownSpellIds\":[]}]," +
                              "\"monsters\":[{\"id\":\"testroom.rat.1\",\"hitPoints\":3}]}";
            var data = SaveSystem.FromJson(v2);
            Assert.IsNotNull(data);
            Assert.AreEqual(SaveData.CurrentVersion, data.version);
            Assert.AreEqual(0f, data.monsters[0].weakenRemaining);
            Assert.AreEqual(1f, data.monsters[0].weakenMultiplier);
            Assert.IsNotNull(data.partyEffects);

            var m = PartyMember.FromSave(data.party[0], database);
            Assert.AreEqual(1, m.SkillRank(fire));
            Assert.AreEqual(3, m.KnownSpells.Count);
            Assert.AreSame(dart, m.QuickSpell);
        }

        [Test]
        public void PartyEffectsAndWeaken_RoundTripInJson()
        {
            var data = new SaveData();
            data.partyEffects.Add(new PartyEffectSave { spellId = "spell.stone_ward", remaining = 42.5f, magnitude = 6f });
            data.monsters.Add(new MonsterSave { id = "m1", hitPoints = 5, weakenRemaining = 12f, weakenMultiplier = 0.5f });

            var loaded = SaveSystem.FromJson(SaveSystem.ToJson(data));
            Assert.AreEqual("spell.stone_ward", loaded.partyEffects[0].spellId);
            Assert.AreEqual(42.5f, loaded.partyEffects[0].remaining);
            Assert.AreEqual(6f, loaded.partyEffects[0].magnitude);
            Assert.AreEqual(12f, loaded.monsters[0].weakenRemaining);
            Assert.AreEqual(0.5f, loaded.monsters[0].weakenMultiplier);
        }
    }
}
