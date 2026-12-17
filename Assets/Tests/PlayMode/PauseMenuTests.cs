using System.Collections;
using System.IO;
using System.Linq;
using Fangwood.Core;
using Fangwood.Party;
using Fangwood.Save;
using Fangwood.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Fangwood.Tests
{
    public class PauseMenuTests
    {
        private string folder;
        private PauseMenu menu;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            folder = Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            SaveSystem.Directory = folder;
            yield return SceneManager.LoadSceneAsync("TestRoom");
            yield return null;
            menu = Object.FindAnyObjectByType<PauseMenu>();
            menu.Open();
            yield return null;
        }

        [TearDown]
        public void Cleanup()
        {
            if (menu != null) menu.Close();
            if (folder != null && SaveSystem.Directory == folder)
            {
                SaveSystem.Delete("1");
                if (Directory.Exists(folder)) Directory.Delete(folder);
                SaveSystem.Directory = null;
            }
        }

        private Button Find(string caption, string row = null) =>
            menu.GetComponentsInChildren<Button>().Single(b =>
                b.GetComponentInChildren<Text>().text == caption && (row == null || b.transform.parent.name == row));

        [UnityTest]
        public IEnumerator OverwriteCanBeCancelledAndLoadingResumesTheScene()
        {
            Assert.IsTrue(GameInput.GameplayBlocked && GamePause.IsPaused);
            Assert.IsFalse(Find("Load", "Slot 1").interactable);
            int gold = PartyManager.Instance.Gold;
            Find("Save", "Slot 1").onClick.Invoke();
            yield return null;
            PartyManager.Instance.AddGold(20);
            Find("Save", "Slot 1").onClick.Invoke();
            yield return null;
            Find("Cancel").onClick.Invoke();
            yield return null;
            Find("Load", "Slot 1").onClick.Invoke();
            yield return null;
            Assert.AreEqual(gold + 20, PartyManager.Instance.Gold);
            Find("Confirm").onClick.Invoke();
            yield return null;
            yield return null;
            Assert.IsTrue(menu == null);
            Assert.AreEqual(gold, PartyManager.Instance.Gold);
            Assert.IsFalse(GameInput.GameplayBlocked || GamePause.IsPaused);
        }

        [UnityTest]
        public IEnumerator QuitRequiresConfirmationAndResumeReleasesPause()
        {
            Find(Application.isEditor ? "Exit Play Mode" : "Quit to Desktop").onClick.Invoke();
            yield return null;
            Find("Cancel").onClick.Invoke();
            yield return null;
            Find("Resume").onClick.Invoke();
            Assert.IsFalse(menu.IsOpen);
            Assert.IsFalse(GameInput.GameplayBlocked || GamePause.IsPaused);
        }
    }
}
