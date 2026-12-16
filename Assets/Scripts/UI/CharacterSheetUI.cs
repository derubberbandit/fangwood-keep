using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Party;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fangwood.UI
{
    /// <summary>Read-only party inspection. Switching tabs never selects a combatant.</summary>
    public class CharacterSheetUI : GameMenu
    {
        protected override string MenuName => "Character Sheet";
        protected override Vector2 PanelSize => new Vector2(1100, 680);
        protected override InputAction ToggleAction(GameInput input) => input.CharacterSheet;

        private static readonly Color Brass = new Color32(147, 115, 64, 255);
        private static readonly Color Ink = new Color32(26, 29, 27, 255);
        private static readonly Color Ivory = new Color32(239, 230, 207, 255);
        private static readonly Color Sage = new Color32(147, 218, 172, 255);
        private static readonly Color Sand = new Color32(195, 183, 155, 255);
        private const TextAnchor Right = TextAnchor.MiddleRight;
        private const string Hint = "Hover over an attribute, combat value or resistance for details.";
        private Text hint;
        private Sprite ring;

        protected override void Build()
        {
            Header();
            Attributes();
            CombatStats();
            Defenses();
            Box("Rule", 16, 548, 1068, 1, Brass);
            Write("QUICK SPELL", 28, 561, 135, 14, UiKit.Gold);
            var spell = Member.QuickSpell;
            Write(spell == null ? "None" : $"{spell.DisplayName}    {spell.spellPointCost} SP    {Member.SpellRecoveryTime(spell):0.00} s",
                160, 560, 342);
            Write("PARTY EFFECTS", 526, 561, 150, 14, UiKit.Gold);
            var effects = new List<string>();
            foreach (var effect in PartyManager.Instance.Effects)
                effects.Add($"{effect.Spell.DisplayName}  {Mathf.CeilToInt(effect.Remaining)} s");
            Write(effects.Count == 0 ? "None" : string.Join("     ", effects), 680, 560, 390);
            Box("Detail strip", 16, 602, 1068, 60, Ink);
            hint = Write(Hint, 30, 620, 1040, 16, Sand);
        }

        private void Header()
        {
            Box("Border", 16, 54, 1068, 168, Brass);
            Box("Profile", 17, 55, 1066, 166, new Color32(26, 39, 36, 255));
            var m = Member;
            var portrait = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            portrait.transform.SetParent(Content, false);
            UiKit.TopLeft(portrait.rectTransform, new Vector2(36, -68), new Vector2(112, 140));
            portrait.raycastTarget = false;
            portrait.texture = PortraitArt.Portrait(m.Name, m.Class.Id + " " + m.Class.DisplayName);
            if (m.IsDead) portrait.color = Color.gray;
            if (ring == null) ring = PortraitArt.Ring(128, 160, 4f);
            Box("Frame", 34, 66, 116, 144, UiKit.Gold).sprite = ring;

            Write("CHARACTER", 172, 76, 182, 14, UiKit.Gold);
            Write($"<b>{m.Name}</b>", 170, 102, 206, 32, Ivory, TextAnchor.MiddleLeft, 42);
            Write($"Level {m.Level}   {m.Class.DisplayName}", 172, 146, 200, 19);
            Write(m.IsDead ? "Dead" : m.IsReady ? "Ready" : $"Recovering   {m.RecoveryRemaining:0.00} s",
                172, 175, 206, 16, m.IsDead ? UiKit.Warning : m.IsReady ? Sage : UiKit.Gold);

            Meter("Hit points", 70, m.CurrentHitPoints, m.MaxHitPoints, 0, new Color32(191, 74, 61, 255));
            Meter("Spell points", 116, m.CurrentSpellPoints, m.MaxSpellPoints, 0, new Color32(82, 147, 207, 255));
            Meter("Experience", 162, m.Experience, ExperienceTable.TotalForLevel(m.Level + 1),
                ExperienceTable.TotalForLevel(m.Level), new Color32(213, 168, 76, 255));

            Box("Divider", 786, 74, 1, 128, Brass);
            Summary("XP to level " + (m.Level + 1), (ExperienceTable.TotalForLevel(m.Level + 1) - m.Experience).ToString("N0"), 76);
            Summary("Skill points", m.Skills.UnspentPoints.ToString(), 109);
            Summary("Skills learned", m.Skills.Entries.Count.ToString(), 142);
            Summary("Spells known", m.KnownSpells.Count.ToString(), 175);
        }

        private void Summary(string label, string value, float y)
        {
            Write(label, 812, y, 158, 17, Sand);
            Write(value, 972, y, 84, 18, UiKit.Gold, Right);
        }

        private void Meter(string title, int y, int current, int max, int start, Color color)
        {
            Write(title, 390, y, 126, 16, Ivory);
            Write(max > 0 ? $"{current:N0} / {max:N0}" : "None", 516, y, 240, 16, Ivory, Right);
            Box(title, 390, y + 28, 366, 8, new Color32(12, 16, 15, 255));
            float fraction = Mathf.InverseLerp(start, max, current);
            if (fraction > 0) Box(title + " fill", 390, y + 28, 366 * fraction, 8, color);
        }

        private void Attributes()
        {
            const int x = 16;
            Section(x, "ATTRIBUTES");
            Write("Base", x + 120, 278, 63, 14, Sand, Right);
            Write("Total", x + 190, 278, 62, 14, Sand, Right);
            Write("Bonus", x + 258, 278, 72, 14, Sand, Right);
            var a = Member.Attributes;
            var b = Member.EffectiveAttributes;
            Attribute(0, "Might", a.might, b.might, "Adds to physical melee damage.");
            Attribute(1, "Intellect", a.intellect, b.intellect, "Increases spell points for classes that cast with Intellect.");
            Attribute(2, "Personality", a.personality, b.personality, "Increases spell points for classes that cast with Personality.");
            Attribute(3, "Endurance", a.endurance, b.endurance, "Each bonus point adds two hit points.");
            Attribute(4, "Accuracy", a.accuracy, b.accuracy, "Each bonus point adds two to attack rating.");
            Attribute(5, "Speed", a.speed, b.speed, $"Reaction and recovery times are divided by {Member.SpeedFactor:0.00}.");
            Attribute(6, "Luck", a.luck, b.luck, "Luck has no gameplay effect yet.");
        }

        private void Attribute(int index, string name, int basis, int total, string detail)
        {
            int bonus = CombatFormulas.AttributeBonus(total);
            int y = Row(16, index, name, $"{name}    {detail}    Total includes equipment. Every two points above 10 grants +1 bonus.");
            Write(basis.ToString(), 136, y, 63, 17, Sand, Right);
            Write(total.ToString(), 206, y, 62, 18, total > basis ? Sage : total < basis ? UiKit.Warning : Ivory, Right);
            Write(bonus.ToString("+0;-0;0"), 274, y, 72, 17, bonus > 0 ? Sage : bonus < 0 ? UiKit.Warning : Sand, Right);
        }

        private void CombatStats()
        {
            const int x = 376;
            var m = Member;
            Section(x, "COMBAT");
            Write("Melee", x + 142, 278, 94, 14, Sand, Right);
            Write("Ranged", x + 238, 278, 92, 14, Sand, Right);
            string weapons = $"Melee    {m.WeaponName}        Ranged    {m.RangedWeaponName}";
            Pair(0, "Attack rating", m.AttackRating.ToString(), m.RangedAttackRating.ToString(), weapons);
            Pair(1, "Physical dmg", $"{m.MinMeleeDamage}–{m.MaxMeleeDamage}", $"{m.MinRangedDamage}–{m.MaxRangedDamage}",
                "Physical damage before resistance. Extra damage from enchantments is listed separately.");
            Pair(2, "Extra damage", Extras(m.EquipmentBonuses.Melee), Extras(m.EquipmentBonuses.Ranged),
                $"Melee    {Extras(m.EquipmentBonuses.Melee)}        Ranged    {Extras(m.EquipmentBonuses.Ranged)}");
            Pair(3, "Recovery", $"{m.AttackRecoveryTime:0.00} s", $"{m.RangedRecoveryTime:0.00} s",
                "Time after attacking until this adventurer can act again. Lower is faster.");
            Single(4, "Armor class", m.ArmorClass.ToString(),
                $"Harder to hit at higher values. Equipment +{m.EquipmentBonuses.armorClass}, skills +{m.SkillBonuses.armorClass}, magic +{m.TemporaryArmorClass}.");
            Single(5, "Reaction", $"{m.ReactionTime:0.00} s", "Delay before the first turn. Lower is faster.");
            Single(6, "Wait recovery", $"{m.BaseRecoveryTime:0.00} s", "Time spent when passing a turn with Space.");
        }

        private static string Extras(WeaponEffects effects)
        {
            var parts = new List<string>();
            foreach (var r in effects.riders) parts.Add($"{r.dice}d{r.sides} {r.type}");
            return parts.Count == 0 ? "—" : string.Join(" + ", parts);
        }

        private void Pair(int i, string label, string melee, string ranged, string detail)
        {
            int y = Row(376, i, label, detail);
            Write(melee, 514, y, 98, 17, Ivory, Right);
            Write(Member.HasRangedAttack ? ranged : "—", 615, y, 91, 17, Member.HasRangedAttack ? Ivory : UiKit.Muted, Right);
        }

        private void Single(int i, string label, string value, string detail)
        {
            int y = Row(376, i, label, detail);
            Write(value, 542, y, 164, 17, Ivory, Right);
        }

        private void Defenses()
        {
            const int x = 736;
            Section(x, "RESISTANCES");
            Write("Points", x + 124, 278, 76, 14, Sand, Right);
            Write("Taken / 100", x + 211, 278, 119, 14, Sand, Right);
            int i = 0;
            foreach (var type in Resistances.All)
            {
                int points = Member.Resistance(type);
                int taken = CombatFormulas.ResistedDamage(100, points);
                int y = Row(x, i++, type.ToString(), $"A hit of 100 {type} damage deals {taken} after resistance. 50 points halve incoming damage.");
                Write(points.ToString(), x + 124, y, 76, 17, points > 0 ? Sage : Ivory, Right);
                Write(taken.ToString(), x + 211, y, 119, 17, points > 0 ? Sage : Sand, Right);
            }
        }

        private void Section(int x, string title)
        {
            Box(title, x, 236, 348, 299, Ink);
            Box("Rule", x, 236, 348, 2, Brass);
            Write($"<b>{title}</b>", x + 16, 247, 308, 18, UiKit.Gold);
        }

        private int Row(int x, int index, string name, string detail)
        {
            int y = 309 + 32 * index;
            Color normal = index % 2 == 0 ? (Color)new Color32(39, 40, 35, 255) : Ink;
            var row = Box(name, x + 4, y - 3, 340, 31, normal);
            row.raycastTarget = true;
            var pointer = row.gameObject.AddComponent<UiPointer>();
            pointer.Entered = () => { row.color = new Color32(68, 61, 40, 255); hint.text = detail; };
            pointer.Exited = () => { row.color = normal; hint.text = Hint; };
            Write(name, x + 16, y, 124);
            return y;
        }

        private Image Box(string name, float x, float y, float width, float height, Color color)
        {
            var image = UiKit.Image(Content, name, color);
            UiKit.TopLeft(image.rectTransform, new Vector2(x, -y), new Vector2(width, height));
            return image;
        }

        private Text Write(string text, float x, float y, float width, int size = 17, Color? color = null,
            TextAnchor align = TextAnchor.MiddleLeft, float height = 24)
        {
            var label = UiKit.Label(Content, text, new Vector2(x, -y), new Vector2(width, height), size, color ?? Ivory, align);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 11;
            label.resizeTextMaxSize = size;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        private void OnDestroy()
        {
            if (ring == null) return;
            Destroy(ring.texture);
            Destroy(ring);
        }
    }
}
