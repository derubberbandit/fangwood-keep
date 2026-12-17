using System.Collections;
using System.Linq;
using Fangwood.Data;
using Fangwood.Items;
using Fangwood.Save;
using Fangwood.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Fangwood.Tests
{
    public class LootArtTests
    {
        [UnityTest]
        public IEnumerator IconsCoverEveryItemAndTreasureStillLooksClosedAfterSaving()
        {
            yield return SceneManager.LoadSceneAsync("TestRoom");
            yield return null;
            var loot = LootManager.Instance;
            var db = SaveManager.Instance.database;
            foreach (var item in db.items)
                Assert.IsNotNull(loot.Art.ForItem(item), item.DisplayName);
            Assert.AreNotSame(loot.Art.ForItem(db.Get<ItemDefinition>("item.redroot_tonic")),
                loot.Art.ForItem(db.Get<ItemDefinition>("item.mossglass_draught")));
            var chest = WorldPickup.All.First(p => p.IsChest);
            var art = chest.GetComponentInChildren<SpriteRenderer>();
            Assert.AreEqual("Chest", art.sprite.name);
            Assert.IsTrue(chest.GetComponent<Collider>().isTrigger);
            Assert.IsTrue(chest.HasUnrolledSlots);
            var prompt = chest.Prompt;
            SaveManager.Instance.Capture();
            Assert.IsFalse(chest.HasUnrolledSlots);
            Assert.AreEqual(prompt, chest.Prompt);
            Assert.AreSame(loot.Art.ForPickup(chest), art.sprite);
            var pack = Object.FindAnyObjectByType<InventoryUI>();
            pack.Open();
            yield return null;
            Assert.IsTrue(GameObject.Find("Backpack").GetComponentsInChildren<Image>()
                .Any(i => i.name == "Icon" && i.sprite != null && !i.raycastTarget));
            pack.Close();
        }
    }
}
