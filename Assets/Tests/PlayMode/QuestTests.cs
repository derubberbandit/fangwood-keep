using System.Collections;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Items;
using Fangwood.Monsters;
using Fangwood.Party;
using Fangwood.Save;
using Fangwood.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Fangwood.Tests
{
    public class QuestTests
    {
        private string slot;
        private QuestGiver Keeper => Object.FindAnyObjectByType<QuestGiver>();
        private HuntQuestDefinition Quest => Keeper.quest;
        private HuntStage Current => HuntQuest.Stage(Quest, SaveManager.Instance);

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            slot = "hunt_" + System.Guid.NewGuid().ToString("N");
            yield return SceneManager.LoadSceneAsync("TestRoom");
            yield return null;
            Assert.IsNotNull(GameInput.Instance.Journal);
            Assert.AreSame(Quest, SaveManager.Instance.database.Get<HuntQuestDefinition>(Quest.Id));
            Assert.IsNotNull(Quest.giverSprite);
        }

        [UnityTest]
        public IEnumerator LanternheartSurvivesReloadInTheGravecallerPile()
        {
            GameObject.Find("Gravecaller").GetComponent<MonsterHealth>().TakeDamage(1000);
            yield return null;
            yield return Reload();
            var data = SaveManager.Instance.Capture();
            const string id = "item.lanternheart";
            Assert.IsTrue(data.world.Has("artifact.found." + id));
            var all = data.pickups.ConvertAll(p => p.items.Find(i => i.id == id)).FindAll(i => i != null);
            Assert.AreEqual(1, all.Count);
            var item = ItemInstance.FromSave(all[0], SaveManager.Instance.database);
            Assert.IsFalse(item.Identified);
            Assert.IsFalse(PartyManager.Instance.TryIdentify(item, false));
            var party = PartyManager.Instance;
            var member = party.Members[3];
            member.Equip(item, EquipSlot.Amulet);
            int before = member.MaxSpellPoints;
            party.AddGold(40);
            Assert.IsTrue(TradeRules.Service(party, member, item, false));
            Assert.AreEqual(before + 25, member.MaxSpellPoints);
            Assert.AreEqual(1, member.EquipmentBonuses.regenSpellPoints);
            member.Unequip(EquipSlot.Amulet);
            Assert.AreEqual(before, member.MaxSpellPoints);
            party.Members[0].Equip(item, EquipSlot.Amulet);
            Assert.AreEqual(0, party.Members[0].MaxSpellPoints);
        }

        [TearDown]
        public void DeleteTemporarySlot() => SaveSystem.Delete(slot);

        private IEnumerator Reload()
        {
            var previous = SaveManager.Instance;
            Assert.IsTrue(previous.Save(slot));
            Assert.IsTrue(previous.Load(slot));
            yield return null;
            yield return null;
            Assert.IsTrue(previous == null);
        }

        [UnityTest]
        public IEnumerator DialogueJournalAndSinglePaymentSurviveReload()
        {
            Assert.AreEqual(HuntStage.Offered, Current);
            Keeper.Use();
            Assert.IsTrue(GamePause.IsPaused);
            GameObject.Find("Button Accept the hunt").GetComponent<Button>().onClick.Invoke();
            Keeper.journal.Close();
            Assert.IsFalse(GamePause.IsPaused);
            yield return Reload();
            Assert.AreEqual(HuntStage.Accepted, Current);
            Assert.IsFalse(HuntQuest.Claim(Quest));
            GameObject.Find("Gravecaller").GetComponent<MonsterHealth>().TakeDamage(1000);
            yield return Reload();
            Assert.AreEqual(HuntStage.Return, Current);
            Keeper.journal.Open();
            yield return null;
            Assert.IsNull(GameObject.Find("Button Collect reward"), "The journal cannot pay a reward remotely.");
            Keeper.journal.Close();
            var party = PartyManager.Instance;
            int gold = party.Gold;
            int xp = party.Members[0].Experience;
            Keeper.Use();
            GameObject.Find("Button Collect reward").GetComponent<Button>().onClick.Invoke();
            Keeper.journal.Close();
            Assert.AreEqual(gold + Quest.gold, party.Gold);
            Assert.Greater(party.Members[0].Experience, xp);
            yield return Reload();
            Assert.AreEqual(HuntStage.Completed, Current);
            Assert.IsFalse(HuntQuest.Claim(Quest));
            Assert.AreEqual(gold + Quest.gold, PartyManager.Instance.Gold);
        }

        [UnityTest]
        public IEnumerator KillingTheTargetBeforeMeetingEddaStillCounts()
        {
            GameObject.Find("Giant Rat").GetComponent<MonsterHealth>().TakeDamage(1000);
            Assert.AreEqual(HuntStage.Offered, Current);
            GameObject.Find("Gravecaller").GetComponent<MonsterHealth>().TakeDamage(1000);
            Assert.AreEqual(HuntStage.Return, Current);
            Assert.IsFalse(HuntQuest.Accept(Quest));
            Assert.IsTrue(HuntQuest.Claim(Quest));
            Assert.IsFalse(HuntQuest.Claim(Quest));
            yield return null;
        }
    }
}
