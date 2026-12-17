using System.Collections;
using System.Linq;
using Fangwood.Party;
using Fangwood.Save;
using Fangwood.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Fangwood.Tests
{
    public class TorchTests
    {
        [UnityTest]
        public IEnumerator TheSixLampsRememberIndependentStates()
        {
            yield return SceneManager.LoadSceneAsync("TestRoom");
            yield return null;
            var torches = Object.FindObjectsByType<WallTorch>(FindObjectsInactive.Exclude);
            Assert.AreEqual(6, torches.Length);
            Assert.IsTrue(torches.All(t => t.Lit && t.flame.sprite != null && t.glow.enabled));
            var party = PartyManager.Instance;
            party.GetComponent<FirstPersonController>().Teleport(new Vector3(0, 1, -4.25f), 270, 0);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            var west = GameObject.Find("Torch west").GetComponent<WallTorch>();
            Assert.AreSame(west, party.GetComponent<WorldInteraction>().Focus);
            west.Use();
            Assert.IsFalse(west.Lit || west.glow.enabled || west.flame.enabled);
            string slot = "torch_test_" + System.Guid.NewGuid().ToString("N");
            try
            {
                Assert.IsTrue(SaveManager.Instance.Save(slot));
                west.Use();
                Assert.IsTrue(west.Lit);
                Assert.IsTrue(SaveManager.Instance.Load(slot));
                yield return null;
                yield return null;
                torches = Object.FindObjectsByType<WallTorch>(FindObjectsInactive.Exclude);
                Assert.AreEqual(5, torches.Count(t => t.Lit));
                west = GameObject.Find("Torch west").GetComponent<WallTorch>();
                Assert.IsFalse(west.Lit || west.glow.enabled || west.flame.enabled);
                west.Use();
                Assert.IsTrue(west.Lit && west.glow.enabled && west.flame.enabled);
            }
            finally { SaveSystem.Delete(slot); }
        }
    }
}
