using System.Collections;
using System.Linq;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Items;
using Fangwood.Party;
using Fangwood.Save;
using Fangwood.UI;
using Fangwood.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Fangwood.Tests
{
    public class ShopTests
    {
        private PartyManager party;
        private ShopUI shop;
        private PartyMember fighter;
        private PartyMember cleric;
        private ItemDefinition tonic;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            yield return SceneManager.LoadSceneAsync("TestRoom");
            yield return null;
            party = PartyManager.Instance;
            fighter = party.Members[0];
            cleric = party.Members[1];
            shop = Object.FindAnyObjectByType<Quartermaster>().shop;
            Assert.IsNotNull(shop.portrait);
            Assert.IsTrue(shop.stock.All(i => i != null));
            tonic = shop.stock.First(i => i.Id == "item.redroot_tonic");
        }

        [UnityTest]
        public IEnumerator TradesAreAtomicAndOnlySpendAvailableGold()
        {
            int amount = fighter.Inventory.Items.Count;
            Assert.IsFalse(TradeRules.Buy(party, fighter, tonic));
            Assert.AreEqual(amount, fighter.Inventory.Items.Count);
            party.AddGold(100);
            Assert.IsTrue(TradeRules.Buy(party, fighter, tonic));
            Assert.AreEqual(70, party.Gold);
            var bought = fighter.Inventory.Items.Last();
            Assert.IsFalse(TradeRules.Sell(party, cleric, bought));
            Assert.IsFalse(TradeRules.Sell(party, fighter, fighter.EquippedItem(EquipSlot.MainHand)));
            Assert.IsTrue(TradeRules.Sell(party, fighter, bought));
            Assert.IsFalse(TradeRules.Sell(party, fighter, bought));
            Assert.AreEqual(76, party.Gold);
            while (fighter.Inventory.TryAdd(tonic) != null) { }
            Assert.IsFalse(TradeRules.Buy(party, fighter, tonic));
            Assert.AreEqual(76, party.Gold);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LessonsAndPurchasesPersistWithoutChangingActiveMember()
        {
            var initial = party.ActiveMember;
            party.AddGold(75);
            Assert.IsFalse(TradeRules.LearnTrading(party, fighter, shop.trading));
            var slot = "trade_test_" + System.Guid.NewGuid().ToString("N");
            try
            {
                int count = cleric.Inventory.Items.Count;
                Object.FindAnyObjectByType<Quartermaster>().Use();
                Assert.IsTrue(GamePause.IsPaused);
                GameObject.Find("Button " + cleric.Name).GetComponent<Button>().onClick.Invoke();
                yield return null;
                GameObject.Find("Button Learn Trading    25 g").GetComponent<Button>().onClick.Invoke();
                yield return null;
                Assert.AreEqual(1, TradeRules.Power(party));
                Assert.IsFalse(TradeRules.LearnTrading(party, cleric, shop.trading));
                Assert.AreEqual(50, party.Gold);
                GameObject.Find("Button Buy for 30 gold").GetComponent<Button>().onClick.Invoke();
                yield return null;
                shop.Close();
                Assert.AreSame(initial, party.ActiveMember);
                Assert.IsFalse(GamePause.IsPaused);
                Assert.IsTrue(SaveManager.Instance.Save(slot));
                Assert.IsTrue(SaveManager.Instance.Load(slot));
                yield return null;
                yield return null;
                Assert.AreEqual(20, PartyManager.Instance.Gold);
                Assert.AreEqual(1, TradeRules.Power(PartyManager.Instance));
                Assert.AreEqual(count + 1, PartyManager.Instance.Members[1].Inventory.Items.Count);
            }
            finally { SaveSystem.Delete(slot); }
        }

        [UnityTest]
        public IEnumerator ServicesUpdateEquippedStatsOnceAndRespectOwnership()
        {
            var armor = fighter.EquippedItem(EquipSlot.Armor);
            int ac = fighter.ArmorClass;
            armor.Broken = true;
            armor.Identified = false;
            fighter.EquipmentChanged();
            int repair = TradeRules.RepairPrice(armor);
            int identify = TradeRules.IdentifyPrice(armor);
            Assert.Less(fighter.ArmorClass, ac);
            Assert.IsFalse(TradeRules.Service(party, fighter, armor, true));
            party.AddGold(repair + identify);
            Assert.IsFalse(TradeRules.Service(party, cleric, armor, false));
            Assert.IsTrue(TradeRules.Service(party, fighter, armor, false));
            Assert.IsFalse(TradeRules.Service(party, fighter, armor, false));
            Assert.AreEqual(repair, party.Gold);
            Assert.IsTrue(TradeRules.Service(party, fighter, armor, true));
            Assert.AreEqual(ac, fighter.ArmorClass);
            Assert.AreEqual(0, party.Gold);
            yield return null;
        }
    }
}
