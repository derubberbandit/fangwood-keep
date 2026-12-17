using System.Collections;
using System.Linq;
using Fangwood.Data;
using Fangwood.Party;
using Fangwood.Save;
using Fangwood.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Fangwood.Tests
{
    public class PaperdollTests
    {
        private InventoryUI pack;
        private PartyMember fighter;
        private PartyMember mage;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            yield return SceneManager.LoadSceneAsync("TestRoom");
            yield return null;
            pack = Object.FindAnyObjectByType<InventoryUI>();
            fighter = PartyManager.Instance.Members[0];
            mage = PartyManager.Instance.Members[3];
            pack.OpenFor(fighter);
            yield return null;
        }

        [TearDown]
        public void Close()
        {
            if (pack != null) pack.Close();
        }

        private static void Click(string name, bool right = false)
        {
            var target = GameObject.Find(name);
            Assert.IsNotNull(target, name);
            target.GetComponent<UiPointer>().OnPointerClick(new PointerEventData(EventSystem.current)
            {
                button = right ? PointerEventData.InputButton.Right : PointerEventData.InputButton.Left
            });
        }

        [UnityTest]
        public IEnumerator BodyCanRemoveReequipAndReturnTheSameArmor()
        {
            var armor = fighter.EquippedItem(EquipSlot.Armor);
            int ac = fighter.ArmorClass;
            Assert.IsNotNull(GameObject.Find("Worn Armor"));
            Click("Wear Armor");
            yield return null;
            Assert.IsNull(GameObject.Find("Worn Armor"));
            Assert.Less(fighter.ArmorClass, ac);
            Click("Wear Helm"); // Holding armor resolves to its own slot anywhere on the figure.
            yield return null;
            Assert.AreSame(armor, fighter.EquippedItem(EquipSlot.Armor));
            Assert.AreEqual(ac, fighter.ArmorClass);
            Click("Wear Armor", true);
            yield return null;
            Assert.IsNull(GameObject.Find("Worn Armor"));
            Assert.IsTrue(fighter.Inventory.Contains(armor));
        }

        [UnityTest]
        public IEnumerator AllStartersHaveSeparateFacesAndArtForTheirEquipment()
        {
            var faces = new System.Collections.Generic.HashSet<Rect>();
            foreach (var member in PartyManager.Instance.Members)
            {
                GameObject.Find("Button " + member.Name).GetComponent<Button>().onClick.Invoke();
                yield return null;
                var stage = GameObject.Find("Paperdoll").transform;
                Assert.IsTrue(faces.Add(stage.Find("Hero").GetComponent<RawImage>().uvRect));
                foreach (var slot in PartyMember.Slots)
                {
                    Assert.IsNotNull(GameObject.Find(slot + " Slot"));
                    if (member.Equipped(slot) == null) continue;
                    var layer = stage.Find("Worn " + slot).GetComponent<RawImage>();
                    Assert.IsNotNull(layer.texture);
                    Assert.IsFalse(layer.raycastTarget);
                }
            }
        }

        [UnityTest]
        public IEnumerator CrossMemberTransferAndBothRingSlotsPreserveOwnership()
        {
            var ring = SaveManager.Instance.database.items.First(i => i.type == ItemType.Ring);
            fighter.Equip(ring);
            mage.Equip(ring);
            var original = mage.EquippedItem(EquipSlot.Ring1);
            var gift = fighter.EquippedItem(EquipSlot.Ring1);
            pack.Close();
            pack.OpenFor(fighter);
            yield return null;
            Click("Ring1 Slot");
            yield return null;
            GameObject.Find("Button " + mage.Name).GetComponent<Button>().onClick.Invoke();
            yield return null;
            Click("Wear Armor");
            yield return null;
            Assert.IsNull(fighter.Equipped(EquipSlot.Ring1));
            Assert.AreSame(original, mage.EquippedItem(EquipSlot.Ring1));
            Assert.AreSame(gift, mage.EquippedItem(EquipSlot.Ring2));
            Assert.IsNotNull(GameObject.Find("Worn Ring2"));
            Assert.IsNotNull(GameObject.Find("Worn Ring1"));
            Click("Wear MainHand");
            yield return null;
            pack.Close();
            Assert.IsNotNull(mage.Equipped(EquipSlot.MainHand));
        }
    }
}
