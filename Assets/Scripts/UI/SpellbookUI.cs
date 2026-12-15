using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Magic;
using Fangwood.Party;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fangwood.UI
{
    /// <summary>
    /// Spellbook (C): a party member's known spells with cost, requirements and current power.
    /// Cast casts it now (closing the book); Quick makes it the spell the Quick Cast key (S) uses.
    /// In turn-based mode it opens on the member whose turn it is.
    /// </summary>
    public class SpellbookUI : GameMenu
    {
        protected override string MenuName => "Spellbook";
        protected override Vector2 PanelSize => new Vector2(900, 560);
        protected override InputAction ToggleAction(GameInput input) => input.Spellbook;

        protected override PartyMember DefaultMember(PartyManager party)
        {
            var caster = SpellCaster.Instance != null ? SpellCaster.Instance.CurrentCaster : null;
            return caster ?? party.ActiveMember;
        }

        protected override void Build()
        {
            var m = Member;
            UiKit.Label(Content, $"<b>Spellbook of {m.Name}</b>   <size=14>{m.Class.DisplayName}, level {m.Level}</size>",
                new Vector2(16, -52), new Vector2(560, 32), 22, UiKit.Gold);
            UiKit.Label(Content, m.MaxSpellPoints > 0 ? $"SP {m.CurrentSpellPoints}/{m.MaxSpellPoints}" : "No spell points",
                new Vector2(PanelSize.x - 216, -52), new Vector2(200, 32), 18, Color.white, TextAnchor.MiddleRight);

            float y = -96f;
            if (m.KnownSpells.Count == 0)
            {
                UiKit.Label(Content, $"{m.Name} knows no spells.", new Vector2(16, y), new Vector2(600, 28), 16, UiKit.Muted);
            }

            var caster = SpellCaster.Instance;
            foreach (var spell in m.KnownSpells)
            {
                var s = spell;
                int rank = m.SpellPower(s);
                var check = m.CheckCast(s);
                bool quick = m.QuickSpell == s;
                string school = s.school != null ? s.school.DisplayName : "No school";

                UiKit.Label(Content, (quick ? "<color=#ffd27f>[Quick]</color> " : "") + $"<b>{s.DisplayName}</b>",
                    new Vector2(16, y), new Vector2(260, 26), 18);
                UiKit.Label(Content, $"{school} ({s.requiredMastery})   {s.spellPointCost} SP   recovery {m.SpellRecoveryTime(s):0.0}s",
                    new Vector2(280, y), new Vector2(420, 26), 15, UiKit.Muted);

                string status = check == SpellCastCheck.Ok
                    ? SpellRules.DescribeEffect(s, rank)
                    : SpellRules.CheckMessage(check, m, s);
                UiKit.Label(Content, status, new Vector2(36, y - 24), new Vector2(660, 22), 14,
                    check == SpellCastCheck.Ok ? new Color(0.8f, 0.9f, 0.8f) : UiKit.Warning);
                if (!string.IsNullOrEmpty(s.Description))
                    UiKit.Label(Content, s.Description, new Vector2(36, y - 44), new Vector2(660, 20), 13, UiKit.Muted);

                bool canAct = caster != null && caster.CanActNow(m, out _);
                UiKit.Button(Content, "Cast", new Vector2(PanelSize.x - 196, y), new Vector2(80, 28), () => Cast(s),
                    interactable: check == SpellCastCheck.Ok && canAct);
                UiKit.Button(Content, quick ? "Quick *" : "Quick", new Vector2(PanelSize.x - 108, y), new Vector2(80, 28), () =>
                {
                    Member.SetQuickSpell(s);
                    Rebuild();
                }, interactable: !quick);

                y -= 72f;
            }

            string turnNote = "";
            if (caster != null && !caster.CanActNow(m, out string reason)) turnNote = reason + " ";
            UiKit.Label(Content, turnNote + "Cast closes the book and uses the action. S casts the quick spell. C or Esc closes.",
                new Vector2(16, -PanelSize.y + 40), new Vector2(PanelSize.x - 32, 24), 14, UiKit.Muted);
        }

        private void Cast(SpellDefinition spell)
        {
            var member = Member;
            Close(); // unpause and unblock first: the cast starts recovery and the turn-based beat
            if (SpellCaster.Instance != null) SpellCaster.Instance.TryCast(member, spell);
            else CombatEvents.RaiseLog("No SpellCaster on the party.");
        }
    }
}
