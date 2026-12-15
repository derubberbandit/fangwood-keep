using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Party;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fangwood.UI
{
    /// <summary>
    /// Skills screen (K): a member's skills by category with rank, mastery and the class's best mastery,
    /// unspent skill points and a + button to raise a skill (cost = next rank). Skills the class can learn but
    /// the member doesn't know yet are listed greyed out (learned later from trainers or books).
    /// Click a skill name to read what it does at each mastery.
    /// </summary>
    public class SkillsUI : GameMenu
    {
        private SkillDefinition selected;

        protected override string MenuName => "Skills";
        protected override Vector2 PanelSize => new Vector2(900, 640);
        protected override InputAction ToggleAction(GameInput input) => input.Skills;

        protected override void Build()
        {
            var m = Member;
            UiKit.Label(Content, $"<b>Skills of {m.Name}</b>   <size=14>{m.Class.DisplayName}, level {m.Level}</size>",
                new Vector2(16, -52), new Vector2(560, 32), 22, UiKit.Gold);
            UiKit.Label(Content, $"Skill points: <b>{m.Skills.UnspentPoints}</b>",
                new Vector2(PanelSize.x - 236, -52), new Vector2(220, 32), 18,
                m.Skills.UnspentPoints > 0 ? UiKit.Gold : Color.white, TextAnchor.MiddleRight);

            var b = m.SkillBonuses;
            UiKit.Label(Content,
                $"From skills now: attack +{b.attack}, damage +{b.damage}, AC +{b.armorClass}, recovery -{b.recoveryReduction:P0}, " +
                $"HP +{b.hitPoints}, SP +{b.spellPoints}, XP +{b.experiencePercent}%",
                new Vector2(16, -84), new Vector2(PanelSize.x - 32, 22), 14, UiKit.Muted);

            float y = -116f;
            foreach (SkillCategory category in System.Enum.GetValues(typeof(SkillCategory)))
            {
                var skills = SkillsIn(m, category);
                if (skills.Count == 0) continue;
                UiKit.Label(Content, $"<b>{category}</b>", new Vector2(16, y), new Vector2(200, 22), 16, UiKit.Gold);
                y -= 24f;
                foreach (var skill in skills)
                {
                    Row(m, skill, y);
                    y -= 28f;
                }
                y -= 6f;
            }

            if (selected != null) Details(selected, y - 4f);

            UiKit.Label(Content, "Mastery rises at rank 4 (Expert), 7 (Master) and 10 (Grandmaster), up to the class's best. " +
                                 $"{SkillRules.SkillPointsPerLevel} points per level. K or Esc closes.",
                new Vector2(16, -PanelSize.y + 40), new Vector2(PanelSize.x - 32, 24), 14, UiKit.Muted);
        }

        private void Row(PartyMember m, SkillDefinition skill, float y)
        {
            var s = skill;
            int rank = m.SkillRank(s);
            bool known = rank > 0;
            var cap = m.Class.MaxMasteryFor(s);
            var color = known ? Color.white : UiKit.Muted;

            UiKit.Button(Content, s.DisplayName, new Vector2(32, y), new Vector2(190, 24), () =>
            {
                selected = selected == s ? null : s;
                Rebuild();
            }, selected == s ? new Color(0.35f, 0.3f, 0.15f) : new Color(0.14f, 0.13f, 0.12f));

            if (!known)
            {
                UiKit.Label(Content, $"not learned (class best: {cap})", new Vector2(236, y), new Vector2(400, 24), 15, color);
                return;
            }

            var mastery = m.MasteryIn(s);
            string next = "";
            var nextMastery = mastery + 1;
            if (mastery < cap && nextMastery <= SkillMastery.Grandmaster)
                next = $"   ({nextMastery} at rank {SkillRules.RankFor(nextMastery)})";
            UiKit.Label(Content, $"rank <b>{rank}</b>", new Vector2(236, y), new Vector2(90, 24), 15, color);
            UiKit.Label(Content, $"{mastery}{(mastery < cap ? $" / best {cap}" : "")}{next}", new Vector2(330, y), new Vector2(420, 24), 15, color);

            int cost = m.Skills.RaiseCost(s);
            if (cost > 0)
                UiKit.Button(Content, $"+  ({cost})", new Vector2(PanelSize.x - 112, y), new Vector2(90, 24), () =>
                {
                    if (Member.TryRaiseSkill(s))
                        CombatEvents.RaiseLog($"{Member.Name}'s {s.DisplayName} rises to {Member.SkillRank(s)}.");
                    Rebuild();
                }, interactable: m.Skills.CanRaise(s) && !m.IsDead);
        }

        private void Details(SkillDefinition s, float y)
        {
            string text = $"<b>{s.DisplayName}</b>  {s.Description}";
            foreach (SkillMastery mastery in new[] { SkillMastery.Basic, SkillMastery.Expert, SkillMastery.Master, SkillMastery.Grandmaster })
            {
                var tier = s.TierFor(mastery);
                if (tier != null && !string.IsNullOrEmpty(tier.summary))
                    text += $"\n  {mastery}: {tier.summary}";
            }
            UiKit.Label(Content, text, new Vector2(16, y), new Vector2(PanelSize.x - 32, 110), 14, new Color(0.85f, 0.85f, 0.8f), TextAnchor.UpperLeft);
        }

        /// <summary>Skills the class can learn plus any other skill the member knows, in class list order.</summary>
        private static List<SkillDefinition> SkillsIn(PartyMember m, SkillCategory category)
        {
            var result = new List<SkillDefinition>();
            if (m.Class.skills != null)
                foreach (var access in m.Class.skills)
                    if (access != null && access.skill != null && access.skill.category == category && !result.Contains(access.skill))
                        result.Add(access.skill);
            foreach (var entry in m.Skills.Entries)
                if (entry.Skill.category == category && !result.Contains(entry.Skill))
                    result.Add(entry.Skill);
            return result;
        }
    }
}
