using System;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Party;
using Fangwood.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fangwood.UI
{
    // Check Escape before other menus close and release their gameplay block.
    [DefaultExecutionOrder(-60)]
    public sealed class PauseMenu : GameMenu
    {
        protected override string MenuName => "Camp";
        protected override Vector2 PanelSize => new Vector2(680, 460);
        protected override bool ShowMemberTabs => false;
        protected override InputAction ToggleAction(GameInput input) => input.CloseMenu;

        private string notice;
        private Action pending;
        private static readonly Color Ink = new Color(0.16f, 0.14f, 0.12f);
        private static readonly Color Rust = new Color(0.42f, 0.18f, 0.12f);

        protected override void Update()
        {
            if (!IsOpen && GameInput.GameplayBlocked) return;
            if (pending != null && GameInput.Instance != null && GameInput.Instance.MenuPressed(GameInput.Instance.CloseMenu))
            {
                Cancel();
                return;
            }
            base.Update();
        }

        protected override void OnClosing()
        {
            notice = null;
            pending = null;
        }

        protected override void Build()
        {
            UiKit.Label(Content, "FANGWOOD KEEP", new Vector2(24, -16), new Vector2(632, 42),
                27, UiKit.Gold, TextAnchor.MiddleCenter);
            if (pending != null)
            {
                UiKit.Label(Content, notice, new Vector2(40, -110), new Vector2(600, 110),
                    20, Color.white, TextAnchor.MiddleCenter);
                UiKit.Button(Content, "Cancel", new Vector2(128, -269), new Vector2(200, 46), Cancel);
                UiKit.Button(Content, "Confirm", new Vector2(352, -269), new Vector2(200, 46), pending, Rust);
                return;
            }

            bool canSave = !PartyManager.Instance.IsDefeated && !ProjectileFlight.AnyPending;
            for (int i = 0; i <= GameInput.SlotCount; i++)
            {
                string slot = i == 0 ? SaveSystem.QuickSlot : SaveManager.SlotName(i - 1);
                string title = i == 0 ? "Quicksave" : $"Slot {slot}";
                bool exists = SaveSystem.Exists(slot);
                bool readable = SaveSystem.TryRead(slot, out var data);
                string detail = exists ? "Unreadable save" : "Empty";
                if (readable)
                {
                    detail = data.label ?? data.sceneName;
                    if (DateTimeOffset.TryParse(data.savedAtUtc, out var date))
                        detail += $"\n{date.LocalDateTime:dd MMM yyyy   HH:mm:ss}";
                }
                var row = UiKit.Image(Content, title, Ink);
                UiKit.TopLeft(row.rectTransform, new Vector2(24, -70 - i * 66), new Vector2(632, 60));
                var r = row.rectTransform;
                UiKit.Label(r, title, new Vector2(14, 0), new Vector2(112, 60), 17, UiKit.Gold);
                UiKit.Label(r, detail, new Vector2(126, 0), new Vector2(260, 60), 15).supportRichText = false;
                UiKit.Button(r, "Save", new Vector2(402, -11), new Vector2(100, 38), () =>
                {
                    if (SaveSystem.Exists(slot)) Ask($"Overwrite {title}?", () => Write(slot, title));
                    else Write(slot, title);
                }, interactable: canSave);
                UiKit.Button(r, "Load", new Vector2(516, -11), new Vector2(100, 38),
                    () => Ask($"Load {title}?\nUnsaved progress will be lost.", () => Read(slot)), interactable: readable);
            }

            string hint = PartyManager.Instance.IsDefeated ? "The party has fallen. Load a save to continue." :
                ProjectileFlight.AnyPending ? "Resume and let the shot land before saving." : "Esc resumes the game.";
            UiKit.Label(Content, notice ?? hint, new Vector2(24, -336), new Vector2(632, 42),
                16, UiKit.Gold, TextAnchor.MiddleCenter);
            UiKit.Button(Content, "Resume", new Vector2(24, -392), new Vector2(300, 44), Close);
            UiKit.Button(Content, Application.isEditor ? "Exit Play Mode" : "Quit to Desktop",
                new Vector2(356, -392), new Vector2(300, 44),
                () => Ask("Leave Fangwood Keep?\nUnsaved progress will be lost.", Quit), Rust);
        }

        private void Ask(string question, Action action)
        {
            pending = action;
            notice = question;
            Rebuild();
        }

        private void Cancel()
        {
            pending = null;
            notice = null;
            Rebuild();
        }

        private void Write(string slot, string title)
        {
            pending = null;
            notice = SaveManager.Instance.Save(slot) ? $"Game saved in {title}." : "Unable to save the game.";
            Rebuild();
        }

        private void Read(string slot)
        {
            if (SaveManager.Instance.Load(slot)) Close();
            else
            {
                pending = null;
                notice = "Unable to load the game.";
                Rebuild();
            }
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
