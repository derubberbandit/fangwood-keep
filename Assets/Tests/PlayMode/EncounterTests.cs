using System.Collections;
using System.Linq;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Monsters;
using Fangwood.Party;
using Fangwood.Save;
using Fangwood.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Fangwood.Tests
{
    public class EncounterTests
    {
        private MonsterAI rat;
        private PartyManager party;
        private CombatTurnManager turns;

        [UnitySetUp]
        public IEnumerator LoadRoom()
        {
            yield return SceneManager.LoadSceneAsync("TestRoom");
            yield return null;
            party = PartyManager.Instance;
            rat = MonsterHealth.Living.Single(m => SaveableId.For(m.gameObject) == "testroom.rat.1")
                .GetComponent<MonsterAI>();
            turns = CombatTurnManager.Instance;
            turns.actionPresentationDelay = turns.movementEndDelay = 0f;
        }

        private void Approach()
        {
            party.GetComponent<FirstPersonController>().Teleport(new Vector3(0, 1, -4), 0, 0);
            Physics.SyncTransforms();
        }

        private static Collider Obstacle()
        {
            var wall = new GameObject("Sight blocker").AddComponent<BoxCollider>();
            wall.transform.position = Vector3.up;
            wall.size = new Vector3(2, 3, 0.3f);
            Physics.SyncTransforms();
            return wall;
        }

        private IEnumerator WaitForParty()
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!turns.IsWaitingForPartyInput && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(turns.IsWaitingForPartyInput);
        }

        [UnityTest]
        public IEnumerator ThreatTracksDistanceAndCoverWithoutClearingProvocation()
        {
            Assert.AreEqual(PartyThreat.Clear, MonsterAI.AssessThreat(party));
            Approach();
            Assert.AreEqual(PartyThreat.Pursued, MonsterAI.AssessThreat(party));
            var wall = Obstacle();
            var health = rat.GetComponent<MonsterHealth>();
            health.TakeDamage(1);
            Assert.AreEqual(PartyThreat.Clear, MonsterAI.AssessThreat(party));
            Assert.IsTrue(health.Provoked);
            wall.enabled = false;
            party.GetComponent<FirstPersonController>().Teleport(new Vector3(0, 1, 2.8f), 0, 0);
            Physics.SyncTransforms();
            Assert.AreEqual(PartyThreat.InRange, MonsterAI.AssessThreat(party));
            yield return null;
        }

        [UnityTest]
        public IEnumerator VisibleRatActsOnEntryAndKeepsItsRecovery()
        {
            Approach();
            float start = rat.transform.position.z;
            GameModeManager.Instance.SetMode(GameMode.TurnBased);
            // The starter rat reacts just before the Rogue.
            Assert.AreEqual(rat.ReactionTime, turns.TimelineClock, 0.001f);
            yield return WaitForParty();
            Assert.Less(rat.transform.position.z, start);
            float elapsed = turns.TimelineClock - rat.ReactionTime;
            Assert.AreEqual(rat.RecoveryTime - elapsed, rat.RecoveryRemaining, 0.001f);
        }

        [UnityTest]
        public IEnumerator DistantMonstersStayIdleUntilOneIsHit()
        {
            float start = rat.transform.position.z;
            GameModeManager.Instance.SetMode(GameMode.TurnBased);
            Assert.IsTrue(turns.IsWaitingForPartyInput);
            turns.WaitCurrentPartyMember();
            yield return WaitForParty();
            Assert.AreEqual(start, rat.transform.position.z, 0.01f);
            Assert.AreEqual(0f, rat.RecoveryRemaining);

            rat.GetComponent<MonsterHealth>().TakeDamage(1);
            for (int i = 0; i < 8 && rat.transform.position.z == start; i++)
            {
                turns.WaitCurrentPartyMember();
                yield return WaitForParty();
            }
            Assert.Less(rat.transform.position.z, start);
            foreach (var other in MonsterHealth.Living)
                if (other.gameObject != rat.gameObject)
                    Assert.AreEqual(0f, other.GetComponent<MonsterAI>().RecoveryRemaining);
        }

        [UnityTest]
        public IEnumerator CoverBlocksEntryAndRemovesAnActiveMonster()
        {
            Approach();
            var wall = Obstacle();
            Assert.IsFalse(rat.IsAwareOfParty(party));
            GameModeManager.Instance.SetMode(GameMode.TurnBased);
            Assert.AreEqual(0f, rat.RecoveryRemaining);
            wall.isTrigger = true;
            Assert.IsTrue(rat.IsAwareOfParty(party));
            float start = rat.transform.position.z;
            for (int i = 0; i < 8 && rat.transform.position.z == start; i++)
            {
                turns.WaitCurrentPartyMember();
                yield return WaitForParty();
            }
            Assert.Less(rat.transform.position.z, start);

            wall.isTrigger = false;
            float remaining = rat.RecoveryRemaining;
            Assert.Greater(remaining, 0f);
            float clock = turns.TimelineClock;
            turns.WaitCurrentPartyMember();
            yield return WaitForParty();
            Assert.Greater(turns.TimelineClock, clock);
            Assert.AreEqual(remaining, rat.RecoveryRemaining);
        }

        [UnityTest]
        public IEnumerator ProvocationSurvivesLoadAndEndsBehindCover()
        {
            var health = rat.GetComponent<MonsterHealth>();
            health.TakeDamage(1);
            var save = SaveSystem.FromJson(SaveSystem.ToJson(SaveManager.Instance.Capture()));
            var wall = Obstacle();
            Assert.IsFalse(rat.IsAwareOfParty(party));
            wall.enabled = false;
            Assert.IsFalse(rat.IsAwareOfParty(party));
            SaveManager.Instance.Apply(save);
            Assert.IsTrue(rat.IsAwareOfParty(party));
            yield return null;
            Assert.IsTrue(rat.IsAwareOfParty(party));
        }
    }
}
