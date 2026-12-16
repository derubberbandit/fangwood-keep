using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Party;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fangwood.UI
{
    /// <summary>
    /// Prototype HUD built in code (no prefab to maintain): party panels with HP and recovery bars,
    /// active-member highlight, mode and current actor, target, a short combat log, and a red screen
    /// flash when the party is hit. Replace with an authored canvas when the real UI is designed.
    /// Left-clicking a member's panel makes them active in real time, if they are ready (turn based: initiative decides).
    /// </summary>
    public class PlayerHUD : MonoBehaviour
    {
        [Min(1)] public int logLines = 6;
        [Min(0f)] public float hitFlashDuration = 0.25f;
        [Range(0f, 1f)] public float hitFlashAlpha = 0.35f;

        private class MemberPanel
        {
            public Image background;
            public Text title;
            public Text stats;
            public RectTransform hpFill;
            public Image hpImage;
            public RectTransform recoveryFill;
            public float flash;
        }

        private readonly List<MemberPanel> panels = new List<MemberPanel>();
        private readonly Queue<string> log = new Queue<string>();
        private Font font;
        private Text modeText;
        private Text targetText;
        private Text logText;
        private Text centerText;
        private Text effectsText;
        private Image screenFlash;
        private float screenFlashTimer;
        private PartyManager party;
        private TargetingSystem targeting;

        private void Start()
        {
            party = PartyManager.Instance;
            targeting = party != null ? party.GetComponent<TargetingSystem>() : null;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();

            if (party != null)
            {
                party.MemberDamaged += OnMemberDamaged;
                party.MemberLeveledUp += OnLevelUp;
                party.ExperienceAwarded += OnExperience;
            }
            CombatEvents.Log += AddLog;
        }

        private void OnDestroy()
        {
            if (party != null)
            {
                party.MemberDamaged -= OnMemberDamaged;
                party.MemberLeveledUp -= OnLevelUp;
                party.ExperienceAwarded -= OnExperience;
            }
            CombatEvents.Log -= AddLog;
        }

        private void OnMemberDamaged(int index, int damage)
        {
            if (index >= 0 && index < panels.Count) panels[index].flash = 1f;
            screenFlashTimer = hitFlashDuration;
        }

        private void OnLevelUp(int index, int level) => AddLog($"{party.Members[index].Name} reaches level {level}!");
        private void OnExperience(int total, int shared) => AddLog($"The party gains {total} experience.");

        private void AddLog(string line)
        {
            log.Enqueue(line);
            while (log.Count > logLines) log.Dequeue();
            if (logText != null) logText.text = string.Join("\n", log);
        }

        private void Update()
        {
            if (party == null) return;

            var mode = GameModeManager.Instance;
            var turns = CombatTurnManager.Instance;
            bool turnBased = mode != null && mode.IsTurnBased;
            modeText.text = turnBased
                ? $"TURN BASED   {(turns != null && turns.CurrentActorName.Length > 0 ? "Acting: " + turns.CurrentActorName : "")}"
                : "REAL TIME";
            modeText.color = turnBased ? new Color(1f, 0.85f, 0.4f) : Color.white;

            var target = targeting != null ? targeting.CurrentTarget : null;
            targetText.text = target != null
                ? $"{target.DisplayName}{(targeting.SelectedTarget == target ? " (selected)" : "")}   {target.CurrentHitPoints}/{target.MaxHitPoints}" +
                  (target.IsWeakened ? $"   <color=#c9a0ff>weakened {target.WeakenRemaining:0}s</color>" : "")
                : "";

            effectsText.text = DescribeEffects();

            for (int i = 0; i < panels.Count && i < party.Members.Count; i++)
                RefreshPanel(panels[i], party.Members[i], i == party.ActiveMemberIndex);

            centerText.text = party.IsDefeated ? "THE PARTY HAS FALLEN" : "";

            screenFlashTimer = Mathf.Max(0f, screenFlashTimer - Time.deltaTime);
            float a = hitFlashDuration > 0f ? screenFlashTimer / hitFlashDuration * hitFlashAlpha : 0f;
            screenFlash.color = new Color(0.8f, 0f, 0f, a);
        }

        private void RefreshPanel(MemberPanel p, PartyMember m, bool active)
        {
            p.title.text = $"{m.Name}  <size=12>Lv {m.Level} {m.Class.DisplayName}</size>";
            p.stats.text = m.IsDead
                ? "DEAD"
                : $"HP {m.CurrentHitPoints}/{m.MaxHitPoints}" + (m.MaxSpellPoints > 0 ? $"   SP {m.CurrentSpellPoints}/{m.MaxSpellPoints}" : "") +
                  $"   AC {m.ArmorClass}   {(m.IsReady ? "READY" : m.RecoveryRemaining.ToString("0.0") + "s")}\n" +
                  $"{m.WeaponName}" + (m.EquippedItem(EquipSlot.Ranged) != null ? $" / {m.RangedWeaponName}" : "") + (m.QuickSpell != null ? $"   Quick: {m.QuickSpell.DisplayName}" : "") + "\n" +
                  $"XP {m.Experience}/{ExperienceTable.TotalForLevel(m.Level + 1)}" +
                  (m.Skills.UnspentPoints > 0 ? $"   <color=#ffd27f>{m.Skills.UnspentPoints} skill pts (K)</color>" : "");

            float hp = m.MaxHitPoints > 0 ? (float)m.CurrentHitPoints / m.MaxHitPoints : 0f;
            p.hpFill.anchorMax = new Vector2(hp, 1f);
            p.hpImage.color = Color.Lerp(new Color(0.8f, 0.1f, 0.1f), new Color(0.2f, 0.8f, 0.2f), hp);

            // Recovery bar empties as the member recovers; full width = just acted.
            float reference = Mathf.Max(0.01f, Mathf.Max(m.AttackRecoveryTime, m.RangedRecoveryTime));
            p.recoveryFill.anchorMax = new Vector2(Mathf.Clamp01(m.RecoveryRemaining / reference), 1f);

            p.flash = Mathf.Max(0f, p.flash - Time.deltaTime * 4f);
            Color baseColor = m.IsDead ? new Color(0.15f, 0.05f, 0.05f, 0.85f)
                : active ? new Color(0.25f, 0.22f, 0.1f, 0.9f)
                : new Color(0.08f, 0.08f, 0.1f, 0.85f);
            p.background.color = Color.Lerp(baseColor, new Color(0.7f, 0.05f, 0.05f, 0.95f), p.flash);
            p.title.color = active ? new Color(1f, 0.9f, 0.5f) : Color.white;
        }

        private void OnPanelClicked(int index)
        {
            if (party == null || party.IsDefeated) return;
            if (GameModeManager.Instance != null && GameModeManager.Instance.IsTurnBased) return;
            party.TrySelectReadyMember(index);
        }

        private string DescribeEffects()
        {
            var lines = new List<string> { $"<color=#ffe080>Gold {party.Gold}</color>" };
            foreach (var effect in party.Effects)
                lines.Add($"{effect.Spell.DisplayName} {effect.Remaining:0}s");
            return string.Join("\n", lines);
        }

        // ---------- construction ----------

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.GetComponent<RectTransform>();

            screenFlash = MakeImage(root, "Hit Flash", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            screenFlash.raycastTarget = false;

            modeText = MakeText(root, "Mode", new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -12), new Vector2(700, 30), 20, TextAnchor.UpperLeft);
            targetText = MakeText(root, "Target", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-300, -12), new Vector2(600, 30), 20, TextAnchor.UpperCenter);
            centerText = MakeText(root, "Center", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-400, -40), new Vector2(800, 80), 42, TextAnchor.MiddleCenter);
            centerText.color = new Color(0.9f, 0.2f, 0.2f);
            logText = MakeText(root, "Log", new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 310), new Vector2(800, 150), 16, TextAnchor.LowerLeft);
            logText.color = new Color(0.85f, 0.85f, 0.85f);
            effectsText = MakeText(root, "Effects", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-416, -12), new Vector2(400, 60), 16, TextAnchor.UpperRight);
            effectsText.color = new Color(0.75f, 0.85f, 1f);

            int count = party != null ? party.Members.Count : 0;
            float width = 300f, gap = 12f;
            float total = count * width + (count - 1) * gap;
            for (int i = 0; i < count; i++)
            {
                float x = -total / 2f + i * (width + gap) + width / 2f;
                panels.Add(MakePanel(root, i, new Vector2(x, 12), new Vector2(width, 136)));
            }
        }

        private MemberPanel MakePanel(RectTransform root, int index, Vector2 position, Vector2 size)
        {
            var p = new MemberPanel();
            p.background = MakeImage(root, "Member " + (index + 1), new Vector2(0.5f, 0), new Vector2(0.5f, 0), position, size, Color.black);
            var rt = p.background.rectTransform;
            // The panel catches clicks (so they no longer pass through to monster targeting) and selects its member.
            p.background.raycastTarget = true;
            p.background.gameObject.AddComponent<UiPointer>().Clicked = e =>
            {
                if (e.button == PointerEventData.InputButton.Left) OnPanelClicked(index);
            };
            p.title = MakeText(rt, "Title", new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -6), new Vector2(size.x - 16, 26), 18, TextAnchor.UpperLeft);
            p.stats = MakeText(rt, "Stats", new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -32), new Vector2(size.x - 16, 60), 14, TextAnchor.UpperLeft);

            var hpBack = MakeImage(rt, "HP", new Vector2(0, 0), new Vector2(0, 0), new Vector2(8, 26), new Vector2(size.x - 16, 14), new Color(0, 0, 0, 0.6f));
            p.hpImage = MakeImage(hpBack.rectTransform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.green);
            p.hpFill = p.hpImage.rectTransform;

            var recBack = MakeImage(rt, "Recovery", new Vector2(0, 0), new Vector2(0, 0), new Vector2(8, 10), new Vector2(size.x - 16, 8), new Color(0, 0, 0, 0.6f));
            p.recoveryFill = MakeImage(recBack.rectTransform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.95f, 0.75f, 0.2f)).rectTransform;
            return p;
        }

        private static Image MakeImage(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin == anchorMax ? anchorMin : new Vector2(0, 0);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            if (anchorMin != anchorMax) { rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Text MakeText(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }
    }
}
