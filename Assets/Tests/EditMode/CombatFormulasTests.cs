using Fangwood.Combat;
using NUnit.Framework;

namespace Fangwood.Tests
{
    public class CombatFormulasTests
    {
        [TestCase(10, 0)]
        [TestCase(11, 0)]
        [TestCase(12, 1)]
        [TestCase(16, 3)]
        [TestCase(9, -1)]
        [TestCase(6, -2)]
        public void AttributeBonus(int attribute, int expected) =>
            Assert.AreEqual(expected, CombatFormulas.AttributeBonus(attribute));

        [Test]
        public void SpeedFactor_AverageIsOne_AndIsClamped()
        {
            Assert.AreEqual(1f, CombatFormulas.SpeedFactor(10), 1e-5);
            Assert.AreEqual(1.9f, CombatFormulas.SpeedFactor(22), 1e-5);
            Assert.AreEqual(2f, CombatFormulas.SpeedFactor(60), 1e-5);
            Assert.AreEqual(0.5f, CombatFormulas.SpeedFactor(-40), 1e-5);
        }

        [Test]
        public void HitChances_StayBetweenZeroAndOne()
        {
            for (int ar = 0; ar < 60; ar += 5)
            for (int ac = 0; ac < 60; ac += 5)
            {
                float p = CombatFormulas.PartyHitChance(ar, ac);
                float m = CombatFormulas.MonsterHitChance(ar, ac);
                Assert.That(p, Is.GreaterThan(0f).And.LessThan(1f));
                Assert.That(m, Is.GreaterThan(0f).And.LessThan(1f));
            }
        }

        [Test]
        public void HitChance_FallsAsArmorRises()
        {
            Assert.Greater(CombatFormulas.PartyHitChance(10, 0), CombatFormulas.PartyHitChance(10, 20));
            Assert.Greater(CombatFormulas.MonsterHitChance(3, 1), CombatFormulas.MonsterHitChance(3, 18));
        }

        [Test]
        public void RollDamage_StaysInRange_AndIsAtLeastOne()
        {
            var rng = new SystemRandomSource(1234);
            for (int i = 0; i < 1000; i++)
            {
                int d = CombatFormulas.RollDamage(rng, 2, 6, 1);
                Assert.That(d, Is.InRange(3, 13));
                Assert.GreaterOrEqual(CombatFormulas.RollDamage(rng, 1, 2, -5), 1);
            }
        }

        [Test]
        public void MaxHitPoints_GrowsWithLevelAndEndurance()
        {
            Assert.AreEqual(18, CombatFormulas.MaxHitPoints(18, 10, 4, 1));
            Assert.AreEqual(24, CombatFormulas.MaxHitPoints(18, 16, 4, 1));
            Assert.AreEqual(32, CombatFormulas.MaxHitPoints(18, 16, 4, 3));
            Assert.AreEqual(1, CombatFormulas.MaxHitPoints(1, 0, 0, 1));
        }

        [Test]
        public void ArmorClass_IsOnePlusEquipment() =>
            Assert.AreEqual(18, CombatFormulas.ArmorClass(12, 5));
    }
}
