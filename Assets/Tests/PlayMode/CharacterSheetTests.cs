using System.Collections;
using System.Linq;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Party;
using Fangwood.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Fangwood.Tests
{
    public class CharacterSheetTests
    {
        private CharacterSheetUI sheet;
        private PartyManager party;

        [UnitySetUp]
        public IEnumerator LoadRoom()
        {
            yield return SceneManager.LoadSceneAsync("TestRoom");
            yield return null;
            sheet = Object.FindAnyObjectByType<CharacterSheetUI>();
            party = PartyManager.Instance;
        }

        [UnityTest]
        public IEnumerator PartyCardsTrackSelectionVitalsRecoveryAndFallenMembers()
        {
            yield return null;
            var cards = Enumerable.Range(1, 4).Select(i => GameObject.Find("Member " + i)).ToArray();
            Text Label(int i, string key) => cards[i].transform.Find(key).GetComponent<Text>();
            var faces = cards.Select(c => c.GetComponentInChildren<RawImage>()).ToArray();
            Assert.AreEqual(4, faces.Select(f => f.uvRect).Distinct().Count());
            Assert.IsTrue(faces.All(f => f.texture != null && f.texture == faces[0].texture));
            StringAssert.StartsWith("Armor Class", Label(0, "Secondary").text);
            StringAssert.StartsWith("SP", Label(1, "Secondary").text);
            cards[2].GetComponent<UiPointer>().OnPointerClick(
                new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            var fighter = party.Members[0];
            fighter.TakeDamage(fighter.MaxHitPoints - 2);
            party.Members[1].BeginRecovery(10);
            party.Members[3].TakeDamage(1000);
            yield return null;
            Assert.AreEqual("ACTIVE", Label(2, "Status").text);
            Assert.AreEqual($"HP   2 / {fighter.MaxHitPoints}", Label(0, "Health").text);
            StringAssert.StartsWith("Recovering", Label(1, "Status").text);
            Assert.AreEqual("FALLEN", Label(3, "Status").text);
            sheet.OpenFor(party.Members[2]);
            yield return null;
            Assert.IsFalse(cards[0].activeInHierarchy);
            var portrait = GameObject.Find("Character Sheet Canvas").GetComponentInChildren<RawImage>();
            Assert.AreSame(faces[2].texture, portrait.texture);
            Assert.AreEqual(faces[2].uvRect, portrait.uvRect);
            sheet.Close();
            yield return null;
            Assert.IsTrue(cards[0].activeInHierarchy);
        }

        private string[] Labels() => GameObject.Find("Character Sheet Canvas")
            .GetComponentsInChildren<Text>().Select(label => label.text).ToArray();

        [UnityTest]
        public IEnumerator KeyboardTogglesSheetAndRestoresGameplay()
        {
            var settings = InputSystem.settings;
#if UNITY_EDITOR
            var routing = settings.editorInputBehaviorInPlayMode;
#endif
            var focus = settings.backgroundBehavior;
            Keyboard keyboard = null;
            try
            {
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                keyboard = InputSystem.AddDevice<Keyboard>();
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.P));
                yield return null;
                yield return null;
                Assert.IsTrue(GameInput.Instance.CharacterSheet.enabled);
                Assert.IsTrue(sheet.IsOpen, $"Key pressed {keyboard.pKey.isPressed}, action pressed {GameInput.Instance.CharacterSheet.IsPressed()}");
                Assert.IsTrue(GamePause.IsPaused && GameInput.GameplayBlocked);
                CollectionAssert.Contains(Labels(), $"<b>{party.ActiveMember.Name}</b>");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                Assert.IsFalse(sheet.IsOpen || GamePause.IsPaused || GameInput.GameplayBlocked);
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = routing;
#endif
                settings.backgroundBehavior = focus;
                sheet.Close();
            }
        }

        [UnityTest]
        public IEnumerator InspectingPortraitAndTabsLeavesInitiativeAlone()
        {
            GameModeManager.Instance.SetMode(GameMode.TurnBased);
            var turn = CombatTurnManager.Instance.CurrentPartyMember;
            Assert.IsNotNull(turn);
            var active = party.ActiveMember;
            var mage = party.Members[3];
            GameObject.Find("Member 4").GetComponent<UiPointer>().OnPointerClick(
                new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Right });
            yield return null;
            CollectionAssert.Contains(Labels(), $"<b>{mage.Name}</b>");
            foreach (var m in party.Members)
            {
                GameObject.Find("Button " + m.Name).GetComponent<Button>().onClick.Invoke();
                yield return null;
                var labels = Labels();
                CollectionAssert.Contains(labels, $"<b>{m.Name}</b>");
                CollectionAssert.Contains(labels, $"{m.CurrentHitPoints:N0} / {m.MaxHitPoints:N0}");
                CollectionAssert.Contains(labels, $"{m.MinMeleeDamage}–{m.MaxMeleeDamage}");
                CollectionAssert.Contains(labels, $"{m.ReactionTime:0.00} s");
            }
            sheet.Close();
            Assert.AreSame(active, party.ActiveMember);
            Assert.AreSame(turn, CombatTurnManager.Instance.CurrentPartyMember);
            Assert.IsFalse(GamePause.IsPaused);
        }
    }
}
