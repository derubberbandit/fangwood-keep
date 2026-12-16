using System.Collections;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Monsters;
using Fangwood.Party;
using Fangwood.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Fangwood.Tests
{
    public class GravecallerTests
    {
        private class AlwaysHit : IRandomSource
        {
            public float Value() => 0f;
            public int Range(int minInclusive, int maxExclusive) => minInclusive;
        }

        private IRandomSource original;
        private PartyManager party;
        private MonsterAI caster;
        private int hp;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            original = GameRandom.Source;
            GameRandom.Source = new AlwaysHit();
            yield return SceneManager.LoadSceneAsync("TestRoom");
            yield return null;
            party = PartyManager.Instance;
            hp = party.Members[0].CurrentHitPoints;
            caster = GameObject.Find("Gravecaller").GetComponent<MonsterAI>();
        }

        private void EnterRange()
        {
            party.GetComponent<FirstPersonController>().Teleport(new Vector3(-10, 1, 0), 0, 0);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void RestoreRandom() => GameRandom.Source = original;

        private IEnumerator WaitForBolt()
        {
            float timeout = Time.realtimeSinceStartup + 4f;
            while (!ProjectileFlight.AnyPending && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.IsTrue(ProjectileFlight.AnyPending);
            Assert.AreEqual(hp, party.Members[0].CurrentHitPoints);
            Assert.AreEqual(7f, caster.transform.position.z, 0.01f);
        }

        [UnityTest]
        public IEnumerator RealTimeBoltCanBeDodged()
        {
            EnterRange();
            yield return WaitForBolt();
            party.GetComponent<FirstPersonController>().Teleport(new Vector3(-12, 1, 0), 0, 0);
            yield return new WaitForSeconds(1.1f);
            Assert.IsFalse(ProjectileFlight.AnyPending);
            Assert.AreEqual(hp, party.Members[0].CurrentHitPoints);
        }

        [UnityTest]
        public IEnumerator SolidCoverStopsIncomingMagic()
        {
            EnterRange();
            yield return WaitForBolt();
            var wall = new GameObject("Cover").AddComponent<BoxCollider>();
            wall.transform.position = new Vector3(-10, 1, 3);
            wall.size = new Vector3(3, 3, 0.3f);
            Physics.SyncTransforms();
            Assert.IsFalse(caster.IsAwareOfParty(party));
            yield return new WaitForSeconds(1.1f);
            Assert.AreEqual(hp, party.Members[0].CurrentHitPoints);
        }

        [UnityTest]
        public IEnumerator TurnBasedBoltResolvesBeforeAnotherTurn()
        {
            EnterRange();
            var turns = CombatTurnManager.Instance;
            turns.actionPresentationDelay = 0f;
            GameModeManager.Instance.SetMode(GameMode.TurnBased);
            // The skeleton at the edge of detection may walk before the caster reacts.
            float timeout = Time.realtimeSinceStartup + 5f;
            while (!ProjectileFlight.AnyPending && Time.realtimeSinceStartup < timeout)
            {
                if (turns.IsWaitingForPartyInput) turns.WaitCurrentPartyMember();
                yield return null;
            }
            yield return WaitForBolt();
            Assert.AreEqual(caster.CombatName, turns.CurrentActorName);
            float clock = turns.TimelineClock;
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(clock, turns.TimelineClock);
            Assert.IsFalse(turns.IsWaitingForPartyInput);
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(turns.IsWaitingForPartyInput);
            Assert.Less(party.Members[0].CurrentHitPoints, hp);
            Assert.Greater(caster.RecoveryRemaining, 0);
        }
    }
}
