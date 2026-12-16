using System;
using Fangwood.Core;
using Fangwood.Party;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fangwood.UI
{
    /// <summary>
    /// Base for simple full-screen menus built in code (spellbook, skills). One menu is open at a time.
    /// While open: gameplay input is blocked and Real Time is paused (GamePause), so browsing is safe mid-fight.
    /// The menu's toggle key or Escape closes it. Content is rebuilt from scratch on every change, which is
    /// fine at this size and keeps the code simple.
    /// </summary>
    public abstract class GameMenu : MonoBehaviour
    {
        private static GameMenu openMenu;

        private RectTransform canvasRoot;
        private RectTransform panel;
        protected RectTransform Content { get; private set; }
        public bool IsOpen { get; private set; }

        /// <summary>The party member the menu shows.</summary>
        protected PartyMember Member { get; private set; }

        protected virtual bool ShowMemberTabs => true;
        protected abstract string MenuName { get; }
        protected abstract Vector2 PanelSize { get; }
        protected abstract InputAction ToggleAction(GameInput input);
        /// <summary>Fill Content for Member. Called after every change.</summary>
        protected abstract void Build();
        /// <summary>Who to show when the menu opens.</summary>
        protected virtual PartyMember DefaultMember(PartyManager party) => party.ActiveMember;
        /// <summary>Called just before the menu closes (e.g. to put back an item held on the cursor).</summary>
        protected virtual void OnClosing() { }

        protected virtual void Update()
        {
            var input = GameInput.Instance;
            if (input == null) return;

            if (input.MenuPressed(ToggleAction(input)))
            {
                if (IsOpen) Close();
                else Open();
            }
            else if (IsOpen && input.MenuPressed(input.CloseMenu))
            {
                Close();
            }
        }

        public void Open() => OpenFor(null);

        public void OpenFor(PartyMember member)
        {
            var party = PartyManager.Instance;
            if (IsOpen || party == null || party.Members.Count == 0) return;
            if (openMenu != null && openMenu != this) openMenu.Close();
            if (canvasRoot == null) BuildFrame();

            IsOpen = true;
            openMenu = this;
            GameInput.BlockGameplay();
            GamePause.Push();
            Member = member ?? DefaultMember(party) ?? party.Members[0];
            canvasRoot.gameObject.SetActive(true);
            Rebuild();
        }

        public void Close()
        {
            if (!IsOpen) return;
            OnClosing();
            IsOpen = false;
            if (openMenu == this) openMenu = null;
            GameInput.UnblockGameplay();
            GamePause.Pop();
            if (canvasRoot != null) canvasRoot.gameObject.SetActive(false);
        }

        protected virtual void OnDisable() => Close();

        protected void ShowMember(PartyMember member)
        {
            if (member == null) return;
            Member = member;
            Rebuild();
        }

        protected void Rebuild()
        {
            if (!IsOpen) return;
            for (int i = Content.childCount - 1; i >= 0; i--)
                Destroy(Content.GetChild(i).gameObject);
            if (ShowMemberTabs) BuildMemberTabs();
            Build();
        }

        private void BuildMemberTabs()
        {
            var party = PartyManager.Instance;
            if (party == null) return;
            float x = 16f;
            foreach (var member in party.Members)
            {
                var m = member;
                bool selected = m == Member;
                var button = UiKit.Button(Content, m.Name, new Vector2(x, -12), new Vector2(150, 28), () => ShowMember(m),
                    selected ? new Color(0.45f, 0.36f, 0.12f) : UiKit.ButtonColor);
                if (m.IsDead) button.GetComponentInChildren<Text>().color = new Color(0.7f, 0.3f, 0.3f);
                x += 158f;
            }
            UiKit.Button(Content, "Close", new Vector2(PanelSize.x - 96, -12), new Vector2(80, 28), Close);
        }

        private void BuildFrame()
        {
            canvasRoot = UiKit.Canvas(transform, MenuName + " Canvas", 50);
            // Dim the world behind the menu; also eats clicks so they never select monsters.
            var dim = UiKit.Image(canvasRoot, "Dim", new Color(0f, 0f, 0f, 0.55f));
            dim.raycastTarget = true;
            UiKit.Stretch(dim.rectTransform);

            var frame = UiKit.Image(canvasRoot, MenuName, new Color(0.09f, 0.08f, 0.07f, 0.97f));
            panel = frame.rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = PanelSize;
            panel.anchoredPosition = Vector2.zero;

            var content = new GameObject("Content", typeof(RectTransform));
            Content = content.GetComponent<RectTransform>();
            Content.SetParent(panel, false);
            UiKit.Stretch(Content);
            canvasRoot.gameObject.SetActive(false);
        }
    }

    /// <summary>Tiny helpers for building uGUI in code (legacy Text, like PlayerHUD).</summary>
    public static class UiKit
    {
        public static readonly Color ButtonColor = new Color(0.22f, 0.2f, 0.17f);
        public static readonly Color Muted = new Color(0.6f, 0.58f, 0.55f);
        public static readonly Color Warning = new Color(0.95f, 0.45f, 0.35f);
        public static readonly Color Gold = new Color(1f, 0.88f, 0.5f);

        private static Font font;
        private static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static RectTransform Canvas(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;
            return go.GetComponent<RectTransform>();
        }

        public static Image Image(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>Places rt with its top-left corner at position (x right, y down as negative) inside parent's top-left.</summary>
        public static void TopLeft(RectTransform rt, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        public static Text Label(RectTransform parent, string text, Vector2 position, Vector2 size, int fontSize = 16,
            Color? color = null, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            TopLeft(rt, position, size);
            var t = go.GetComponent<Text>();
            t.font = Font;
            t.fontSize = fontSize;
            t.alignment = alignment;
            t.color = color ?? Color.white;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = text;
            return t;
        }

        public static Button Button(RectTransform parent, string label, Vector2 position, Vector2 size, Action onClick,
            Color? color = null, bool interactable = true)
        {
            var image = Image(parent, "Button " + label, color ?? ButtonColor);
            image.raycastTarget = true;
            TopLeft(image.rectTransform, position, size);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.interactable = interactable;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.3f, 1.3f, 1.3f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(() => onClick());

            var text = Label(image.rectTransform, label, Vector2.zero, size, 15, interactable ? Color.white : Muted, TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return button;
        }
    }
}
