using System.Collections;
using Fangwood.Items;
using Fangwood.Party;
using Fangwood.Save;
using Fangwood.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Fangwood.Tests
{
    public class DoorTests
    {
        private SlidingDoor oak, gate;
        private FirstPersonController party;

        [UnitySetUp]
        public IEnumerator LoadRoom()
        {
            yield return SceneManager.LoadSceneAsync("TestRoom");
            yield return null;
            party = PartyManager.Instance.GetComponent<FirstPersonController>();
            oak = GameObject.Find("Oak Door").GetComponent<SlidingDoor>();
            gate = GameObject.Find("Iron Gate").GetComponent<SlidingDoor>();
        }

        private void Stand(float x, float z, float yaw = 0f)
        {
            party.Teleport(new Vector3(x, 1, z), yaw, 0f);
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator DoorBlocksSightAndCannotCloseOnParty()
        {
            Stand(-5.35f, -7.5f);
            var from = party.transform.position;
            var to = from + Vector3.forward * 4f;
            Assert.IsTrue(Physics.Linecast(from, to, out var hit));
            Assert.AreSame(oak.leaf, hit.collider);
            oak.Use();
            yield return new WaitForSeconds(oak.duration + 0.1f);
            Assert.IsFalse(Physics.Linecast(from, to));
            Stand(-5.35f, -5.3f);
            oak.Use();
            Assert.IsTrue(oak.IsOpen);
            Stand(-5.35f, -7.5f);
            oak.Use();
            Assert.IsFalse(oak.IsOpen);
            yield return null;
            Stand(-5.35f, -5.3f);
            yield return null;
            Assert.IsTrue(oak.IsOpen);
        }

        [UnityTest]
        public IEnumerator GateRequiresLeverAndRestoresAfterSavingMidSlide()
        {
            Stand(-5.35f, -5.86f); // Against the closed oak door, outside its panel.
            gate.Use();
            Assert.IsFalse(gate.IsOpen);
            GameObject.Find("Outer lever").GetComponent<GateLever>().Use();
            Assert.IsTrue(gate.IsOpen && gate.Moving);
            string slot = "door_test_" + System.Guid.NewGuid().ToString("N");
            try
            {
                Assert.IsTrue(SaveManager.Instance.Save(slot));
                Assert.IsTrue(SaveManager.Instance.Load(slot));
                yield return null;
                yield return null;
                var restored = GameObject.Find("Iron Gate").GetComponent<SlidingDoor>();
                Assert.IsTrue(restored.IsOpen && !restored.Moving);
                Assert.IsFalse(GameObject.Find("Oak Door").GetComponent<SlidingDoor>().IsOpen);
                var levers = Object.FindObjectsByType<GateLever>(FindObjectsInactive.Exclude);
                Assert.AreEqual(2, levers.Length);
                foreach (var lever in levers) Assert.AreSame(restored, lever.gate);
                GameObject.Find("Inner lever").GetComponent<GateLever>().Use();
                yield return new WaitForSeconds(restored.duration + 0.1f);
                Assert.IsFalse(restored.IsOpen || restored.Moving);
            }
            finally { SaveSystem.Delete(slot); }
        }

        [UnityTest]
        public IEnumerator InteractUsesOneTargetAndClickActivatesLever()
        {
            var settings = InputSystem.settings;
#if UNITY_EDITOR
            var routing = settings.editorInputBehaviorInPlayMode;
#endif
            var focus = settings.backgroundBehavior;
            Keyboard keyboard = null;
            Mouse mouse = null;
            try
            {
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                keyboard = InputSystem.AddDevice<Keyboard>();
                mouse = InputSystem.AddDevice<Mouse>();
                yield return null;
                int count = WorldPickup.All.Count;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                yield return null;
                Assert.AreEqual(count - 1, WorldPickup.All.Count, "E should still take the starter tonic.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Stand(-5.35f, -6.6f);
                var pile = LootManager.Instance.SpawnPile(new Vector3(-5.35f, 0, -4.55f), 12, null);
                yield return null;
                yield return null;
                Assert.AreSame(oak, party.GetComponent<WorldInteraction>().Focus);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                yield return null;
                Assert.IsTrue(oak.IsOpen);
                Assert.IsTrue(pile != null && pile.gold == 12);
                Stand(3.52f, -8f);
                var point = Camera.main.WorldToScreenPoint(GameObject.Find("Outer lever").transform.position);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
                yield return null;
                yield return null;
                Assert.IsTrue(gate.IsOpen);
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                if (mouse != null) InputSystem.RemoveDevice(mouse);
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = routing;
#endif
                settings.backgroundBehavior = focus;
            }
        }
    }
}
