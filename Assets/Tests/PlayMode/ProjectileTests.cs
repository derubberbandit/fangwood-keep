using System.Collections;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Magic;
using Fangwood.Party;
using Fangwood.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Fangwood.Tests
{
    public class ProjectileTests
    {
        [UnityTest]
        public IEnumerator SwitchingModesAndSavingRespectPendingImpacts()
        {
            yield return SceneManager.LoadSceneAsync("TestRoom");
            yield return null;
            string slot = "flight_test_" + System.Guid.NewGuid().ToString("N");
            try
            {
                var saves = SaveManager.Instance;
                var party = PartyManager.Instance;
                int before = party.Gold;
                Assert.IsTrue(saves.Save(slot));
                var start = party.transform.position;
                int hits = 0;
                WeaponProjectile.Launch(start, start + Vector3.forward, 0.1f, Color.white, 0.3f, () => hits++);
                SpellProjectile.Launch(start, start + Vector3.right, 0.3f, Color.cyan, 0, () => hits++);
                party.AddGold(7);
                GameModeManager.Instance.SetMode(GameMode.TurnBased);
                Assert.IsFalse(CombatTurnManager.Instance.IsWaitingForPartyInput);
                Assert.IsFalse(saves.Save(slot));
                Assert.IsTrue(SaveSystem.TryRead(slot, out var saved));
                Assert.AreEqual(before, saved.gold);
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(2, hits);
                Assert.IsFalse(ProjectileFlight.AnyPending);
                Assert.IsTrue(CombatTurnManager.Instance.IsWaitingForPartyInput);
                Assert.IsTrue(saves.Save(slot));
                Assert.IsTrue(SaveSystem.TryRead(slot, out saved));
                Assert.AreEqual(before + 7, saved.gold);
            }
            finally { SaveSystem.Delete(slot); }
        }
    }
}
