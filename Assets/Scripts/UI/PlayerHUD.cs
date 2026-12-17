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
    /// Party status, targeting, minimap and world feedback. Portrait controls never override initiative.
    /// </summary>
    public class PlayerHUD : MonoBehaviour
    {
        [Min(1)] public int logLines = 6;
        [Min(0f)] public float hitFlashDuration = 0.25f;
        [Range(0f, 1f)] public float hitFlashAlpha = 0.35f;

        [Header("Party portraits")]
        public Texture2D partyPortraits;
        [Min(60f)] public float portraitWidth = 90f;
        [Min(112f)] public float portraitHeight = 120f;
        [Min(0f)] public float portraitSpacing = 6f;

        [Header("Minimap")]
        [Min(80f)] public float minimapSize = 200f;
        [Min(2f)] public float minimapRadius = 12f;

        private class MemberPanel
        {
            public RectTransform root;
            public Image frame, surface, hpFill, spFill, recoveryFill;
            public RawImage portrait;
            public Text name, badge, hp, secondary, status;
            public int lastHp = -1, lastMaxHp, lastSp = -1, lastMaxSp, lastArmor, lastPoints = -1;
            public int lastTenths = -1;
            public float flash, recoveryDuration;
        }

        private RectTransform partyBand;
        private float UnitWidth => portraitWidth + 176f;
        private float BandHeight => portraitHeight + 32f;
        private static readonly Color Brass = new Color32(143, 109, 63, 255);
        private static readonly Color Parchment = new Color32(248, 232, 198, 255);
        private static readonly Color Gold = new Color32(255, 209, 99, 255);
        private static readonly Color Jade = new Color32(144, 230, 177, 255);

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

            if (partyBand.gameObject.activeSelf == GameInput.GameplayBlocked)
            {
                partyBand.gameObject.SetActive(!GameInput.GameplayBlocked);
                hovered = -1;
            }
            for (int i = 0; i < panels.Count && i < party.Members.Count; i++)
                RefreshPanel(panels[i], party.Members[i], turnBased
                    ? turns != null && turns.CurrentPartyMember == party.Members[i]
                    : i == party.ActiveMemberIndex, hovered == i);
            float scale = Mathf.Clamp01(((RectTransform)partyBand.parent).rect.width / partyBand.sizeDelta.x);
            partyBand.localScale = Vector3.one * scale;
            RefreshTooltip();

            minimap.Refresh(party, targeting);

            centerText.text = party.IsDefeated ? "THE PARTY HAS FALLEN" : "";

            screenFlashTimer = Mathf.Max(0f, screenFlashTimer - Time.deltaTime);
            float a = hitFlashDuration > 0f ? screenFlashTimer / hitFlashDuration * hitFlashAlpha : 0f;
            screenFlash.color = new Color(0.8f, 0f, 0f, a);
        }

        private static void RefreshPanel(MemberPanel p, PartyMember m, bool active, bool hover)
        {
            p.flash = Mathf.Max(0f, p.flash - Time.deltaTime * 4f);
            active &= !m.IsDead;
            p.frame.color = Color.Lerp(active ? Gold : hover ? Parchment : Brass, Color.red, p.flash);
            p.surface.color = active ? new Color32(60, 42, 24, 255) : new Color32(25, 22, 23, 255);
            p.portrait.color = Color.Lerp(m.IsDead ? new Color(0.44f, 0.41f, 0.42f) : Color.white, new Color(1f, 0.32f, 0.23f), p.flash);
            p.name.color = active ? Gold : Parchment;
            int hp = m.CurrentHitPoints, maxHp = m.MaxHitPoints;
            if (hp != p.lastHp || maxHp != p.lastMaxHp)
            {
                p.lastHp = hp;
                p.lastMaxHp = maxHp;
                p.hp.text = $"HP   {hp} / {maxHp}";
                p.hpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)hp / Mathf.Max(1, maxHp)), 1);
                p.hpFill.color = hp * 4 < maxHp ? new Color32(193, 42, 36, 255) :
                    hp * 2 < maxHp ? new Color32(153, 85, 24, 255) : new Color32(37, 105, 70, 255);
                p.hp.color = hp * 4 < maxHp ? new Color32(255, 174, 151, 255) : Color.white;
            }
            int sp = m.CurrentSpellPoints, maxSp = m.MaxSpellPoints;
            int armor = maxSp == 0 ? m.ArmorClass : 0;
            if (sp != p.lastSp || maxSp != p.lastMaxSp || armor != p.lastArmor)
            {
                p.lastSp = sp;
                p.lastMaxSp = maxSp;
                p.lastArmor = armor;
                p.secondary.text = maxSp > 0 ? $"SP   {sp} / {maxSp}" : $"Armor Class   {armor}";
                p.spFill.rectTransform.anchorMax = new Vector2(maxSp > 0 ? Mathf.Clamp01((float)sp / maxSp) : 0, 1);
            }

            // Remember the observed duration, including spells with a different recovery from weapon attacks.
            float remaining = m.IsDead ? 0f : Mathf.Max(0, m.RecoveryRemaining);
            p.recoveryDuration = remaining > 0 ? Mathf.Max(remaining, p.recoveryDuration) : 0;
            float fraction = remaining > 0 ? 1f - remaining / p.recoveryDuration : 1f;
            p.recoveryFill.rectTransform.anchorMax = new Vector2(m.IsDead ? 0 : fraction, 1);
            p.recoveryFill.color = m.IsReady ? Jade : Gold;
            int tenths = Mathf.CeilToInt(remaining * 10);
            if (tenths != p.lastTenths || tenths == 0)
            {
                p.lastTenths = tenths;
                p.status.text = m.IsDead ? "FALLEN" : m.IsReady ? (active ? "ACTIVE" : "READY") : $"Recovering  {tenths / 10f:0.0}s";
                p.status.color = m.IsDead ? UiKit.Warning : m.IsReady && !active ? Jade : Gold;
            }
            if (p.lastPoints != m.Skills.UnspentPoints)
            {
                p.lastPoints = m.Skills.UnspentPoints;
                p.badge.text = $"{p.lastPoints} pt";
            }
            p.badge.enabled = !m.IsDead && p.lastPoints > 0;
        }

        private void RefreshTooltip()
        {
            bool show = !GameInput.GameplayBlocked && hovered >= 0 && hovered < party.Members.Count && hovered < panels.Count;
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
            float scale = partyBand.localScale.x;
            float limit = Mathf.Max(0, (((RectTransform)partyBand.parent).rect.width - tooltipBack.rectTransform.rect.width) / 2 - 8);
            float x = Mathf.Clamp(panels[hovered].root.anchoredPosition.x * scale, -limit, limit);
            tooltipBack.rectTransform.anchoredPosition = new Vector2(x, BandHeight * scale + 8);
        }

        private void OnPanelClicked(int index)
        {
            if (GameInput.GameplayBlocked || party == null || party.IsDefeated) return;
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
            float barHeight = BandHeight;
            partyBand = UiBits.Image(root, "Party Band", new Vector2(0.5f, 0), Vector2.zero,
                new Vector2(total + 16f, barHeight), new Color32(13, 11, 12, 248)).rectTransform;
            UiBits.Outline(partyBand, Brass, 2);

            logText = MakeText(root, "Log", new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, barHeight + 16f), new Vector2(800, 150), 16, TextAnchor.LowerLeft);
            logText.color = new Color(0.85f, 0.85f, 0.85f);

            for (int i = 0; i < count; i++)
            {
                float x = -total / 2f + i * (unitWidth + portraitSpacing) + unitWidth / 2f;
                panels.Add(MakePanel(partyBand, i, x));
            }

            tooltipBack = UiBits.Image(root, "Tooltip", new Vector2(0.5f, 0), Vector2.zero, new Vector2(460, 88), new Color(0.05f, 0.04f, 0.03f, 0.93f));
            UiBits.Outline(tooltipBack.rectTransform, new Color(0.62f, 0.5f, 0.26f), 1f);
            tooltipText = UiBits.Text(tooltipBack.rectTransform, font, "Text", new Vector2(0, 1), new Vector2(10, -8), new Vector2(440, 76), 14, TextAnchor.UpperLeft);
            tooltipBack.gameObject.SetActive(false);
        }

        private MemberPanel MakePanel(RectTransform root, int index, float centerX)
        {
            var p = new MemberPanel();
            var member = party.Members[index];
            float w = UnitWidth, h = BandHeight - 16;
            var unit = UiBits.Image(root, "Member " + (index + 1), new Vector2(0.5f, 0),
                new Vector2(centerX, 8), new Vector2(w, h), Brass);
            p.frame = unit;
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
            p.surface = UiBits.Image(rt, "Inset", Vector2.up, new Vector2(3, -3), new Vector2(w - 6, h - 6), Color.black);
            UiBits.Image(rt, "Portrait bevel", Vector2.up, new Vector2(7, -7),
                new Vector2(portraitWidth + 2, portraitHeight + 2), Brass);
            p.portrait = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            p.portrait.transform.SetParent(rt, false);
            UiKit.TopLeft(p.portrait.rectTransform, new Vector2(8, -8), new Vector2(portraitWidth, portraitHeight));
            p.portrait.raycastTarget = false;
            PortraitArt.Apply(p.portrait, member.Name, member.Class, partyPortraits);

            var key = UiBits.Image(rt, "Hotkey", Vector2.up, new Vector2(8, -8), new Vector2(23, 24),
                new Color32(16, 12, 11, 235));
            UiBits.Outline(key.rectTransform, Brass, 1);
            UiKit.Label(key.rectTransform, (index + 1).ToString(), Vector2.zero, new Vector2(23, 24),
                17, Gold, TextAnchor.MiddleCenter);
            float x = portraitWidth + 19, width = w - x - 12;
            p.name = Caption(rt, "Name", x, 6, width - 48, 29, 22);
            p.name.text = member.Name;
            p.name.fontStyle = FontStyle.Bold;
            p.badge = Caption(rt, "Skill Points", w - 60, 7, 48, 26, 16);
            p.badge.alignment = TextAnchor.MiddleRight;
            p.badge.color = Gold;

            p.hpFill = Gauge(rt, "HP", x, 38, width, 25, Color.green);
            p.hp = Caption(rt, "Health", x + 7, 38, width - 12, 25, 17);
            p.spFill = Gauge(rt, "SP", x, 68, width, 25, new Color32(41, 79, 156, 255));
            p.secondary = Caption(rt, "Secondary", x + 7, 68, width - 12, 25, 17);
            p.status = Caption(rt, "Status", x, h - 42, width, 26, 16);
            p.status.alignment = TextAnchor.MiddleCenter;
            p.recoveryFill = Gauge(rt, "Recovery", x, h - 14, width, 5, Gold);
            return p;
        }

        private static Text Caption(RectTransform parent, string label, float x, float y, float w, float h, int size)
        {
            var text = UiKit.Label(parent, "", new Vector2(x, -y), new Vector2(w, h), size);
            text.name = label;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 11;
            text.resizeTextMaxSize = size;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static Image Gauge(RectTransform parent, string label, float x, float y, float w, float h, Color color)
        {
            var track = UiBits.Image(parent, label, Vector2.up, new Vector2(x, -y), new Vector2(w, h),
                new Color32(10, 10, 14, 255));
            return MakeImage(track.rectTransform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, color);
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
