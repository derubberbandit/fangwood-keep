using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Party;
using Fangwood.Monsters;
using Fangwood.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fangwood.UI
{
    /// <summary>
    /// Prototype HUD built in code (no prefab to maintain). Along the bottom: a row of framed party portraits,
    /// each with a vertical HP bar (left) and SP bar (right), a recovery bar under it, a frame coloured by
    /// condition (green / yellow / red, dimmed while recovering), and a gold ring on the active member.
    /// Hovering a portrait shows the member's details. Top right: the minimap (see <see cref="Minimap"/>),
    /// with gold and active spell effects under it. Also: mode and current actor, target, a short combat log,
    /// and a red screen flash when the party is hit.
    /// Left-clicking a member's portrait makes them active in real time, if they are ready (turn based: initiative decides).
    /// Portraits are procedural placeholders (<see cref="PortraitArt"/>).
    /// </summary>
    public class PlayerHUD : MonoBehaviour
    {
        [Min(1)] public int logLines = 6;
        [Min(0f)] public float hitFlashDuration = 0.25f;
        [Range(0f, 1f)] public float hitFlashAlpha = 0.35f;

        [Header("Party portraits")]
        [Min(40f)] public float portraitWidth = 80f;
        [Min(50f)] public float portraitHeight = 100f;
        [Min(0f)] public float portraitSpacing = 26f;

        [Header("Minimap")]
        [Min(80f)] public float minimapSize = 200f;
        [Min(2f)] public float minimapRadius = 12f;

        private class MemberPanel
        {
            public RectTransform root;
            public Image activeRing;
            public Image frame;
            public RawImage portrait;
            public RectTransform hpFill;
            public Image hpImage;
            public RectTransform spFill;
            public RectTransform recoveryFill;
            public Text name;
            public Text dead;
            public Text badge;
            public float flash;
        }

        private const float BarWidth = 8f;
        private const float BarGap = 6f;
        private const float FrameBorder = 6f;
        private const float PortraitBottom = 30f;

        private readonly List<MemberPanel> panels = new List<MemberPanel>();
        private readonly Queue<string> log = new Queue<string>();
        private Font font;
        private Text modeText;
        private Text threatText;
        private Image threatGem;
        private float nextThreatCheck;
        private Text targetText;
        private Text logText;
        private WorldInteraction interaction;
        private Text prompt;
        private Image promptBack;
        private Text centerText;
        private Text effectsText;
        private Image tooltipBack;
        private Text tooltipText;
        private int hovered = -1;
        private Image screenFlash;
        private float screenFlashTimer;
        private Minimap minimap;
        private PartyManager party;
        private TargetingSystem targeting;

        private void Start()
        {
            party = PartyManager.Instance;
            interaction = party != null ? party.GetComponent<WorldInteraction>() : null;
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

            if (Time.unscaledTime >= nextThreatCheck)
            {
                nextThreatCheck = Time.unscaledTime + 0.15f;
                var threat = MonsterAI.AssessThreat(party);
                threatText.text = party.IsDefeated ? "FALLEN" : threat == PartyThreat.InRange ? "IN STRIKING RANGE" :
                    threat == PartyThreat.Pursued ? "PURSUED" : "ALL CLEAR";
                threatGem.color = threatText.color = party.IsDefeated ? UiKit.Muted :
                    threat == PartyThreat.InRange ? UiKit.Warning : threat == PartyThreat.Pursued ? UiKit.Gold :
                    new Color(0.55f, 0.94f, 0.65f);
            }

            var target = targeting != null ? targeting.CurrentTarget : null;
            targetText.text = target != null
                ? $"{target.DisplayName}{(targeting.SelectedTarget == target ? " (selected)" : "")}   {target.CurrentHitPoints}/{target.MaxHitPoints}" +
                  (target.IsWeakened ? $"   <color=#c9a0ff>weakened {target.WeakenRemaining:0}s</color>" : "")
                : "";

            effectsText.text = DescribeEffects();
            var focus = interaction != null ? interaction.Focus : null;
            bool showPrompt = focus != null && !GameInput.GameplayBlocked && !party.IsDefeated;
            if (showPrompt != promptBack.gameObject.activeSelf) promptBack.gameObject.SetActive(showPrompt);
            if (showPrompt) prompt.text = "<color=#ffda80><b>[E]</b></color>   " + focus.Prompt;

            for (int i = 0; i < panels.Count && i < party.Members.Count; i++)
                RefreshPanel(panels[i], party.Members[i], i == party.ActiveMemberIndex);
            RefreshTooltip();

            minimap.Refresh(party, targeting);

            centerText.text = party.IsDefeated ? "THE PARTY HAS FALLEN" : "";

            screenFlashTimer = Mathf.Max(0f, screenFlashTimer - Time.deltaTime);
            float a = hitFlashDuration > 0f ? screenFlashTimer / hitFlashDuration * hitFlashAlpha : 0f;
            screenFlash.color = new Color(0.8f, 0f, 0f, a);
        }

        /// <summary>Frame colour for a member's condition: green, yellow under half HP, red under a quarter, dark when dead.</summary>
        public static Color ConditionColor(PartyMember m)
        {
            if (m.IsDead) return new Color(0.3f, 0.07f, 0.07f);
            float hp = m.MaxHitPoints > 0 ? (float)m.CurrentHitPoints / m.MaxHitPoints : 0f;
            if (hp < 0.25f) return new Color(0.9f, 0.2f, 0.15f);
            if (hp < 0.5f) return new Color(0.95f, 0.8f, 0.2f);
            return new Color(0.3f, 0.85f, 0.35f);
        }

        private void RefreshPanel(MemberPanel p, PartyMember m, bool active)
        {
            p.flash = Mathf.Max(0f, p.flash - Time.deltaTime * 4f);

            // Bright frame = ready to act; dimmed while recovering.
            Color frame = ConditionColor(m);
            if (!m.IsDead && !m.IsReady) frame = Color.Lerp(frame, new Color(0.12f, 0.11f, 0.1f), 0.55f);
            p.frame.color = Color.Lerp(frame, new Color(1f, 0.1f, 0.05f), p.flash);
            p.activeRing.enabled = active && !m.IsDead;

            Color tint = m.IsDead ? new Color(0.35f, 0.3f, 0.3f) : Color.white;
            p.portrait.color = Color.Lerp(tint, new Color(1f, 0.35f, 0.3f), p.flash);
            p.dead.enabled = m.IsDead;

            float hp = m.MaxHitPoints > 0 ? Mathf.Clamp01((float)m.CurrentHitPoints / m.MaxHitPoints) : 0f;
            p.hpFill.anchorMax = new Vector2(1f, hp);
            p.hpImage.color = hp < 0.25f ? new Color(0.85f, 0.15f, 0.1f) : hp < 0.5f ? new Color(0.9f, 0.75f, 0.15f) : new Color(0.2f, 0.8f, 0.25f);
            float sp = m.MaxSpellPoints > 0 ? Mathf.Clamp01((float)m.CurrentSpellPoints / m.MaxSpellPoints) : 0f;
            p.spFill.anchorMax = new Vector2(1f, sp);

            // Recovery bar empties as the member recovers; full width = just acted.
            float reference = Mathf.Max(0.01f, Mathf.Max(m.AttackRecoveryTime, m.RangedRecoveryTime));
            p.recoveryFill.anchorMax = new Vector2(m.IsDead ? 0f : Mathf.Clamp01(m.RecoveryRemaining / reference), 1f);

            p.name.text = m.Name;
            p.name.color = active ? new Color(1f, 0.88f, 0.45f) : new Color(0.85f, 0.82f, 0.75f);
            p.badge.enabled = !m.IsDead && m.Skills.UnspentPoints > 0;
        }

        private void RefreshTooltip()
        {
            bool show = hovered >= 0 && hovered < party.Members.Count && hovered < panels.Count;
            if (tooltipBack.gameObject.activeSelf != show) tooltipBack.gameObject.SetActive(show);
            if (!show) return;
            var m = party.Members[hovered];
            tooltipText.text =
                $"<b>{m.Name}</b>   Lv {m.Level} {m.Class.DisplayName}     <color=#ffd27f>Right-click to inspect</color>\n" +
                (m.IsDead ? "DEAD\n" :
                    $"HP {m.CurrentHitPoints}/{m.MaxHitPoints}" + (m.MaxSpellPoints > 0 ? $"   SP {m.CurrentSpellPoints}/{m.MaxSpellPoints}" : "") +
                    $"   AC {m.ArmorClass}   {(m.IsReady ? "READY" : m.RecoveryRemaining.ToString("0.0") + "s")}\n") +
                $"{m.WeaponName}" + (m.EquippedItem(EquipSlot.Ranged) != null ? $" / {m.RangedWeaponName}" : "") + (m.QuickSpell != null ? $"   Quick: {m.QuickSpell.DisplayName}" : "") + "\n" +
                $"XP {m.Experience}/{ExperienceTable.TotalForLevel(m.Level + 1)}" +
                (m.Skills.UnspentPoints > 0 ? $"   <color=#ffd27f>{m.Skills.UnspentPoints} skill pts (K)</color>" : "");
            float x = panels[hovered].root.anchoredPosition.x;
            tooltipBack.rectTransform.anchoredPosition = new Vector2(x, PortraitBottom + portraitHeight + FrameBorder * 2f + 24f);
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
            var plaque = UiBits.Image(root, "Threat", Vector2.up, new Vector2(16, -48),
                new Vector2(208, 32), new Color(0.06f, 0.05f, 0.04f, 0.88f));
            UiBits.Outline(plaque.rectTransform, new Color(0.6f, 0.48f, 0.27f), 1f);
            threatGem = UiBits.Image(plaque.rectTransform, "Gem", new Vector2(0, 0.5f),
                new Vector2(12, 0), new Vector2(12, 12), UiKit.Gold);
            threatGem.rectTransform.pivot = Vector2.one * 0.5f;
            threatGem.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            threatText = MakeText(plaque.rectTransform, "Threat label", Vector2.up, Vector2.up,
                new Vector2(28, 0), new Vector2(176, 32), 15, TextAnchor.MiddleLeft);
            targetText = MakeText(root, "Target", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-300, -12), new Vector2(600, 30), 20, TextAnchor.UpperCenter);
            centerText = MakeText(root, "Center", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-400, -40), new Vector2(800, 80), 42, TextAnchor.MiddleCenter);
            centerText.color = new Color(0.9f, 0.2f, 0.2f);
            promptBack = UiBits.Image(root, "Interaction", new Vector2(0.5f, 0.38f), Vector2.zero,
                new Vector2(390, 40), new Color(0.06f, 0.05f, 0.04f, 0.91f));
            UiBits.Outline(promptBack.rectTransform, new Color(0.62f, 0.5f, 0.26f), 1f);
            prompt = MakeText(promptBack.rectTransform, "Prompt", Vector2.up, Vector2.up, Vector2.zero,
                new Vector2(390, 40), 18, TextAnchor.MiddleCenter);
            prompt.resizeTextForBestFit = true;
            prompt.resizeTextMaxSize = 18;
            prompt.horizontalOverflow = HorizontalWrapMode.Wrap;
            promptBack.gameObject.SetActive(false);

            minimap = new Minimap { viewRadius = minimapRadius };
            minimap.Build(root, font, new Vector2(minimapSize, minimapSize));
            effectsText = MakeText(root, "Effects", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-416, -(minimapSize + 40f)), new Vector2(400, 60), 16, TextAnchor.UpperRight);
            effectsText.color = new Color(0.75f, 0.85f, 1f);

            int count = party != null ? party.Members.Count : 0;
            float unitWidth = UnitWidth;
            float total = count * unitWidth + Mathf.Max(0, count - 1) * portraitSpacing;
            float barHeight = PortraitBottom + portraitHeight + FrameBorder * 2f + 14f;

            // Dark band behind the portraits with a gold top edge.
            var band = UiBits.Image(root, "Party Band", new Vector2(0.5f, 0), Vector2.zero, new Vector2(total + 48f, barHeight), new Color(0.07f, 0.06f, 0.05f, 1f));
            UiBits.Outline(band.rectTransform, new Color(0.62f, 0.5f, 0.26f), 2f);

            logText = MakeText(root, "Log", new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, barHeight + 16f), new Vector2(800, 150), 16, TextAnchor.LowerLeft);
            logText.color = new Color(0.85f, 0.85f, 0.85f);

            var ring = PortraitArt.Ring(128, 160, 9f);
            var activeRing = PortraitArt.Ring(128, 160, 5f);
            var oval = PortraitArt.Oval(64, 80);
            for (int i = 0; i < count; i++)
            {
                float x = -total / 2f + i * (unitWidth + portraitSpacing) + unitWidth / 2f;
                panels.Add(MakePanel(root, i, x, ring, activeRing, oval));
            }

            tooltipBack = UiBits.Image(root, "Tooltip", new Vector2(0.5f, 0), Vector2.zero, new Vector2(460, 88), new Color(0.05f, 0.04f, 0.03f, 0.93f));
            UiBits.Outline(tooltipBack.rectTransform, new Color(0.62f, 0.5f, 0.26f), 1f);
            tooltipText = UiBits.Text(tooltipBack.rectTransform, font, "Text", new Vector2(0, 1), new Vector2(10, -8), new Vector2(440, 76), 14, TextAnchor.UpperLeft);
            tooltipBack.gameObject.SetActive(false);
        }

        private float UnitWidth => portraitWidth + FrameBorder * 2f + (BarGap + BarWidth) * 2f;

        private MemberPanel MakePanel(RectTransform root, int index, float centerX, Sprite ring, Sprite activeRing, Sprite oval)
        {
            var p = new MemberPanel();
            float w = UnitWidth;
            float frameW = portraitWidth + FrameBorder * 2f, frameH = portraitHeight + FrameBorder * 2f;
            float cx = w / 2f, cy = PortraitBottom + frameH / 2f;

            // The whole unit catches clicks (so they don't pass through to monster targeting) and hover.
            var unit = UiBits.Image(root, "Member " + (index + 1), new Vector2(0.5f, 0), new Vector2(centerX, 4f), new Vector2(w, PortraitBottom + frameH + 6f), new Color(0, 0, 0, 0));
            p.root = unit.rectTransform;
            unit.raycastTarget = true;
            var pointer = unit.gameObject.AddComponent<UiPointer>();
            pointer.Clicked = e =>
            {
                if (e.button == PointerEventData.InputButton.Left) OnPanelClicked(index);
                else if (e.button == PointerEventData.InputButton.Right && !GameInput.GameplayBlocked &&
                         party != null && index < party.Members.Count && TryGetComponent<CharacterSheetUI>(out var sheet))
                    sheet.OpenFor(party.Members[index]);
            };
            pointer.Entered = () => hovered = index;
            pointer.Exited = () => { if (hovered == index) hovered = -1; };
            var rt = p.root;

            p.activeRing = Centered(rt, "Active", cx, cy, frameW + 12f, frameH + 14f, new Color(1f, 0.82f, 0.3f));
            p.activeRing.sprite = activeRing;
            var back = Centered(rt, "Backing", cx, cy, portraitWidth + 2f, portraitHeight + 2f, new Color(0.03f, 0.03f, 0.03f));
            back.sprite = oval;

            var portraitGo = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage));
            p.portrait = portraitGo.GetComponent<RawImage>();
            var prt = p.portrait.rectTransform;
            prt.SetParent(rt, false);
            prt.anchorMin = prt.anchorMax = Vector2.zero;
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = new Vector2(cx, cy);
            prt.sizeDelta = new Vector2(portraitWidth, portraitHeight);
            p.portrait.raycastTarget = false;
            if (party != null)
            {
                var m = party.Members[index];
                p.portrait.texture = PortraitArt.Portrait(m.Name, m.Class != null ? m.Class.Id + " " + m.Class.DisplayName : "");
            }

            p.frame = Centered(rt, "Frame", cx, cy, frameW, frameH, Color.green);
            p.frame.sprite = ring;

            float barH = portraitHeight;
            float barY = cy - barH / 2f;
            p.hpImage = Bar(rt, "HP", 0f, barY, barH, new Color(0.2f, 0.8f, 0.25f), out p.hpFill);
            Bar(rt, "SP", w - BarWidth, barY, barH, new Color(0.25f, 0.45f, 1f), out p.spFill);

            var recBack = UiBits.Image(rt, "Recovery", Vector2.zero, new Vector2(BarWidth + BarGap, PortraitBottom - 10f), new Vector2(frameW, 5f), new Color(0, 0, 0, 0.75f));
            p.recoveryFill = MakeImage(recBack.rectTransform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.95f, 0.75f, 0.2f)).rectTransform;

            p.name = UiBits.Text(rt, font, "Name", Vector2.zero, new Vector2(0, PortraitBottom - 12f), new Vector2(w, 16), 13, TextAnchor.UpperCenter);
            p.dead = UiBits.Text(rt, font, "Dead", Vector2.zero, new Vector2(0, cy + 10f), new Vector2(w, 20), 16, TextAnchor.MiddleCenter);
            p.dead.text = "<b>DEAD</b>";
            p.dead.color = new Color(0.9f, 0.25f, 0.2f);
            p.badge = UiBits.Text(rt, font, "Skill Points", Vector2.zero, new Vector2(w - BarWidth - BarGap - 18f, cy + frameH / 2f + 4f), new Vector2(18, 18), 18, TextAnchor.MiddleCenter);
            p.badge.text = "<b>+</b>";
            p.badge.color = new Color(1f, 0.85f, 0.4f);
            return p;
        }

        private static Image Centered(RectTransform parent, string name, float cx, float cy, float w, float h, Color color)
        {
            var image = UiBits.Image(parent, name, Vector2.zero, new Vector2(cx, cy), new Vector2(w, h), color);
            image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            image.rectTransform.anchoredPosition = new Vector2(cx, cy);
            return image;
        }

        // Vertical bar that fills from the bottom; returns the fill image.
        private static Image Bar(RectTransform parent, string name, float x, float y, float height, Color color, out RectTransform fill)
        {
            var back = UiBits.Image(parent, name, Vector2.zero, new Vector2(x, y), new Vector2(BarWidth, height), new Color(0.02f, 0.02f, 0.02f, 0.9f));
            UiBits.Outline(back.rectTransform, new Color(0.45f, 0.36f, 0.2f), 1f);
            var image = MakeImage(back.rectTransform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, color);
            fill = image.rectTransform;
            fill.offsetMin = new Vector2(1, 1);
            fill.offsetMax = new Vector2(-1, -1);
            return image;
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
