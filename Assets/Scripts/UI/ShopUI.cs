using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Items;
using Fangwood.Party;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fangwood.UI
{
    /// <summary>A local merchant. Selecting a row only previews the offer. Confirming commits it.</summary>
    public class ShopUI : GameMenu
    {
        public Sprite portrait;
        public SkillDefinition trading;
        public ItemDefinition[] stock;
        protected override string MenuName => "Quartermaster";
        protected override Vector2 PanelSize => new Vector2(1060, 644);
        protected override InputAction ToggleAction(GameInput input) => null; // Only through the NPC.

        private enum Mode { Buy, Sell, Identify, Repair }
        private Mode mode;
        private const int PageSize = 7;
        private int page;
        private PartyMember owner;
        private ItemInstance selection;
        private string message;
        private readonly List<ItemInstance> offers = new List<ItemInstance>();
        private static readonly Color Brass = new Color32(109, 82, 38, 255);
        private static readonly Color Dark = new Color32(35, 33, 29, 255);
        private static readonly Color Sage = new Color32(149, 220, 178, 255);

        protected override void OnClosing()
        {
            owner = null;
            mode = Mode.Buy;
            offers.Clear();
            ResetPage();
        }

        private void ResetPage()
        {
            selection = null;
            message = "";
            page = 0;
        }

        protected override void Build()
        {
            var party = PartyManager.Instance;
            if (owner != Member)
            {
                owner = Member;
                ResetPage();
                party.IdentifyAndRepairAll();
            }
            int power = TradeRules.Power(party);
            Label("<b>Torren's Stores</b>", 20, 54, 380, 36, 25, UiKit.Gold);
            Label($"Party gold    <b>{party.Gold:N0}</b>", 768, 54, 270, 36, 20, UiKit.Gold, TextAnchor.MiddleRight);
            DrawKeeper(party, power);

            foreach (Mode section in System.Enum.GetValues(typeof(Mode)))
            {
                var tab = section;
                UiKit.Button(Content, tab.ToString(), new Vector2(270 + (int)tab * 108, -104), new Vector2(102, 36),
                    () => { mode = tab; ResetPage(); Rebuild(); }, tab == mode ? Brass : UiKit.ButtonColor);
            }
            FillOffers();
            page = Mathf.Clamp(page, 0, Mathf.Max(0, (offers.Count - 1) / PageSize));
            if (selection == null && mode == Mode.Buy && offers.Count > 0) selection = offers[page * PageSize];
            if (offers.Count == 0)
            {
                string empty = mode == Mode.Sell ? "No items in this backpack." :
                    mode == Mode.Identify ? "Everything is identified." : "Nothing needs repair.";
                Label(empty, 276, 174, 406, 60, 17, UiKit.Muted);
            }
            for (int i = page * PageSize; i < Mathf.Min(offers.Count, (page + 1) * PageSize); i++)
            {
                var offer = offers[i];
                float y = 151 + i % PageSize * 52;
                var row = UiKit.Image(Content, "Offer " + offer.Name, offer == selection ? Brass : Dark);
                UiKit.TopLeft(row.rectTransform, new Vector2(270, -y), new Vector2(426, 48));
                row.raycastTarget = true;
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = row;
                button.onClick.AddListener(() => { selection = offer; message = ""; Rebuild(); });
                var icon = UiKit.Image(row.rectTransform, "Icon", Color.white);
                icon.sprite = LootManager.Instance.Art.ForItem(offer.Definition);
                icon.preserveAspect = true;
                UiKit.TopLeft(icon.rectTransform, new Vector2(8, -5), new Vector2(38, 38));
                var title = UiKit.Label(row.rectTransform, offer.Name, new Vector2(57, -1), new Vector2(273, 46), 16);
                title.resizeTextForBestFit = true;
                title.resizeTextMinSize = 11;
                title.resizeTextMaxSize = 16;
                UiKit.Label(row.rectTransform, Price(offer, power) + " g", new Vector2(333, -1), new Vector2(81, 46),
                    16, UiKit.Gold, TextAnchor.MiddleRight);
            }
            if (offers.Count > PageSize)
            {
                UiKit.Button(Content, "Previous", new Vector2(270, -524), new Vector2(107, 30),
                    () => ChangePage(-1), interactable: page > 0);
                Label($"{page + 1} / {(offers.Count + PageSize - 1) / PageSize}", 380, 524, 206, 30, 16, UiKit.Muted, TextAnchor.MiddleCenter);
                UiKit.Button(Content, "Next", new Vector2(589, -524), new Vector2(107, 30),
                    () => ChangePage(1), interactable: (page + 1) * PageSize < offers.Count);
            }
            DrawOffer(party, power);
            Label(message, 20, 579, 1020, 46, 17, Sage, TextAnchor.MiddleCenter);
        }

        private void DrawKeeper(PartyManager party, int power)
        {
            var field = UiKit.Image(Content, "Smith", new Color32(47, 37, 32, 255));
            UiKit.TopLeft(field.rectTransform, new Vector2(20, -104), new Vector2(227, 270));
            UiBits.Outline(field.rectTransform, Brass, 2f);
            var art = UiKit.Image(Content, "Torren", Color.white);
            art.sprite = portrait;
            art.preserveAspect = true;
            UiKit.TopLeft(art.rectTransform, new Vector2(34, -112), new Vector2(203, 254));
            Label("TRADING", 22, 385, 218, 26, 15, UiKit.Gold);
            party.BestSkillPower(TradeRules.TradingId, out var trader);
            Label(trader == null ? "No trained trader" : $"{trader.Name}    Power {power}", 22, 415, 225, 28, 17, Color.white);
            Label($"Buy at {Mathf.Max(100, 150 - power * 2)}% of value\nSell at {30 + power}% of known value", 22, 448, 235, 52, 15, UiKit.Muted);
            if (trading == null) return;
            if (!Member.IsDead && Member.Class.CanLearn(trading) && !Member.Skills.Knows(trading))
            {
                UiKit.Button(Content, $"Learn Trading    {TradeRules.LessonCost} g", new Vector2(20, -516), new Vector2(227, 38),
                    () =>
                    {
                        if (TradeRules.LearnTrading(party, Member, trading))
                        {
                            message = $"{Member.Name} learned Trading. Raise it in Skills (K).";
                            CombatEvents.RaiseLog(message);
                            Rebuild();
                        }
                    }, Brass, party.Gold >= TradeRules.LessonCost);
            }
            else if (trader == null)
                Label("Select a living Cleric to learn Trading.", 22, 510, 223, 52, 15, UiKit.Muted);
        }

        private void FillOffers()
        {
            offers.Clear();
            if (mode == Mode.Buy)
            {
                foreach (var item in stock)
                    if (item != null) offers.Add(selection != null && item == selection.Definition ? selection : new ItemInstance(item));
            }
            else if (mode == Mode.Sell) offers.AddRange(Member.Inventory.Items);
            else foreach (var item in Member.AllItems())
                if (mode == Mode.Identify ? !item.Identified : item.Broken) offers.Add(item);
        }

        private void ChangePage(int delta)
        {
            page += delta;
            selection = null;
            message = "";
            Rebuild();
        }

        private int Price(ItemInstance item, int power)
        {
            switch (mode)
            {
                case Mode.Buy: return TradeRules.BuyPrice(item, power);
                case Mode.Sell: return TradeRules.SellPrice(item, power);
                case Mode.Identify: return TradeRules.IdentifyPrice(item);
                default: return TradeRules.RepairPrice(item);
            }
        }

        private void DrawOffer(PartyManager party, int power)
        {
            var pane = UiKit.Image(Content, "Inspection", Dark);
            UiKit.TopLeft(pane.rectTransform, new Vector2(716, -104), new Vector2(324, 450));
            UiBits.Outline(pane.rectTransform, Brass, 1f);
            Label($"{Member.Name.ToUpperInvariant()}   /   {mode.ToString().ToUpperInvariant()}", 734, 118, 288, 30, 16, UiKit.Gold);
            if (selection == null)
            {
                if (offers.Count > 0) Label("Select an item to see the price and confirm.", 734, 161, 286, 84, 16, UiKit.Muted);
                return;
            }
            int price = Price(selection, power);
            var desc = UiKit.Label(Content, InventoryUI.Describe(selection, Member), new Vector2(734, -168),
                new Vector2(288, 256), 15, Color.white, TextAnchor.UpperLeft);
            desc.resizeTextForBestFit = true;
            desc.resizeTextMinSize = 11;
            desc.resizeTextMaxSize = 15;
            desc.verticalOverflow = VerticalWrapMode.Truncate;
            string reason = "";
            if (price <= 0) reason = "No offer for this item.";
            else if (mode != Mode.Sell && price > party.Gold) reason = "Not enough gold.";
            else if (mode == Mode.Buy && !Member.Inventory.FindFirstFit(selection.Definition, out _, out _))
                reason = "No room in this backpack.";
            else if (mode == Mode.Sell && price > int.MaxValue - party.Gold) reason = "Party purse full.";
            string hint = mode == Mode.Sell ? "Sold items cannot be bought back." :
                mode == Mode.Buy ? $"Goes into {Member.Name}'s backpack." :
                Member.IsEquipped(selection) ? "Currently equipped." : "In the backpack.";
            Label(reason.Length > 0 ? reason : hint, 734, 443, 290, 39, 15, reason.Length > 0 ? UiKit.Warning : UiKit.Muted);
            var offer = selection;
            UiKit.Button(Content, $"{mode} for {price} gold", new Vector2(734, -494), new Vector2(288, 42),
                () => Confirm(party, offer), Brass, reason.Length == 0);
        }

        private void Confirm(PartyManager party, ItemInstance item)
        {
            if (!IsOpen || item != selection) return;
            bool ok;
            switch (mode)
            {
                case Mode.Buy: ok = TradeRules.Buy(party, Member, item.Definition); break;
                case Mode.Sell: ok = TradeRules.Sell(party, Member, item); break;
                default: ok = TradeRules.Service(party, Member, item, mode == Mode.Repair); break;
            }
            if (!ok) return;
            message = mode == Mode.Buy ? $"{Member.Name} bought {item.Name}." :
                mode == Mode.Sell ? $"{Member.Name} sold {item.Name}." :
                mode == Mode.Repair ? $"Repaired {item.Name}." : $"Identified {item.Name}.";
            CombatEvents.RaiseLog(message);
            if (mode != Mode.Buy) selection = null;
            Rebuild();
        }

        private void Label(string text, int x, int y, int width, int height, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft) =>
            UiKit.Label(Content, text, new Vector2(x, -y), new Vector2(width, height), size, color, align);
    }
}
