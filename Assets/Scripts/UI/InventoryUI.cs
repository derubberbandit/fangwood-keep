using System.Collections.Generic;
using Fangwood.Core;
using Fangwood.Data;
using Fangwood.Items;
using Fangwood.Party;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fangwood.UI
{
    /// <summary>
    /// Inventory screen (I): a member's stats, paperdoll (eleven equipment slots) and backpack grid.
    /// Opening it lets the party's Appraisal and Repair identify and mend whatever they can.
    ///
    /// Mouse, old-school style: left-click an item to pick it up onto the cursor, left-click a cell to put it down
    /// (dropping onto a single item swaps the two). Click a paperdoll slot to equip the held item or pick up what is
    /// equipped. Click "Drink" with a potion held to drink it. Right-click an item for its quick use (equip or drink),
    /// or anywhere while holding something to put it back. Switch member tabs while holding an item to hand it over.
    /// Hover anything to inspect it.
    /// </summary>
    public class InventoryUI : GameMenu
    {
        public PaperdollArt paperdoll = new PaperdollArt();
        private const float Cell = 44f;
        private static readonly Vector2 GridOrigin = new Vector2(20, -88);

        protected override string MenuName => "Inventory";
        protected override Vector2 PanelSize => new Vector2(1232, 760);
        protected override InputAction ToggleAction(GameInput input) => input.Inventory;

        // The item on the cursor, and where it came from (to put it back).
        private ItemInstance held;
        private PartyMember heldOwner;
        private bool heldFromSlot;
        private EquipSlot heldSlot;
        private int heldX, heldY;
        private Vector2Int grabCell;

        private string message;
        private RectTransform gridRect;
        private RectTransform heldVisual;
        private Text inspectText;

        // ---------------------------------------------------------------- layout

        protected override void Build()
        {
            var m = Member;
            if (PartyManager.Instance != null) PartyManager.Instance.IdentifyAndRepairAll();

            // Behind everything: right-click anywhere puts the held item back.
            var catcher = UiKit.Image(Content, "Click Catcher", new Color(0, 0, 0, 0));
            catcher.raycastTarget = true;
            UiKit.Stretch(catcher.rectTransform);
            catcher.transform.SetAsFirstSibling();
            catcher.gameObject.AddComponent<UiPointer>().Clicked = e =>
            {
                if (e.button == PointerEventData.InputButton.Right) PutBackHeld();
            };

            UiKit.Label(Content, "BACKPACK", new Vector2(20, -51), new Vector2(210, 30), 19, UiKit.Gold);
            UiKit.Label(Content, $"Party gold   <b>{PartyManager.Instance.Gold}</b>", new Vector2(330, -51),
                new Vector2(306, 30), 17, UiKit.Gold, TextAnchor.MiddleRight);
            UiKit.Label(Content, $"<b>{m.Name}</b>     {m.Class.DisplayName}   /   Level {m.Level}" +
                (m.IsDead ? "   <color=#f08068>Fallen</color>" : ""), new Vector2(650, -49),
                new Vector2(564, 34), 21, UiKit.Gold, TextAnchor.MiddleCenter);
            BuildGrid(m);
            UiBits.Outline(gridRect, Brass, 2);
            UiKit.Label(Content, "<color=#ffe080>+  Enchanted</color>      <color=#c1c6f7>?  Unidentified</color>      <color=#ff9670>!  Broken</color>",
                new Vector2(20, -489), new Vector2(615, 27), 15);
            Panel("Vitals", 20, 522, 261, 178);
            Panel("Inspection", 287, 522, 349, 178);
            BuildStats(m);
            inspectText = UiKit.Label(Content, "", new Vector2(300, -532), new Vector2(323, 158), 16);
            inspectText.verticalOverflow = VerticalWrapMode.Truncate;
            inspectText.alignment = TextAnchor.UpperLeft;
            inspectText.resizeTextForBestFit = true;
            inspectText.resizeTextMinSize = 11;
            inspectText.resizeTextMaxSize = 16;
            ShowInspect(held);
            BuildPaperdoll(m);
            UiKit.Label(Content, message ?? (held == null
                ? "Pick up an item and click the hero to equip it.  Right-click worn gear to return it to the pack."
                : held.Definition.IsConsumable ? $"Holding {held.Name}     •     Click the hero to drink     •     Right-click to return"
                : $"Holding {held.Name}     •     Click another tab to transfer     •     Right-click to return"),
                new Vector2(20, -710), new Vector2(1192, 35), 16, message == null ? UiKit.Muted : UiKit.Warning,
                TextAnchor.MiddleCenter);

            BuildHeldVisual();
        }

        private static readonly Color Brass = new Color32(145, 114, 68, 255);

        private RectTransform Panel(string title, float x, float y, float w, float h)
        {
            var panel = UiKit.Image(Content, title, new Color32(23, 24, 26, 255)).rectTransform;
            UiKit.TopLeft(panel, new Vector2(x, -y), new Vector2(w, h));
            UiBits.Outline(panel, Brass, 1);
            return panel;
        }

        private void BuildStats(PartyMember m)
        {
            var riders = new List<string>();
            foreach (var r in m.EquipmentBonuses.riders) riders.Add($"+{r.dice}d{r.sides} {r.type.ToString().ToLowerInvariant()}");
            var resists = new List<string>();
            foreach (var type in Resistances.All)
            {
                int points = m.Resistance(type);
                if (points != 0) resists.Add($"{type} {points}");
            }
            var a = m.EffectiveAttributes;
            string sp = m.MaxSpellPoints > 0 ? $"    SP {m.CurrentSpellPoints}/{m.MaxSpellPoints}" : "";
            var stats = UiKit.Label(Content,
                $"<color=#ffe080><b>HP {m.CurrentHitPoints}/{m.MaxHitPoints}{sp}</b></color>\n" +
                $"Armor Class {m.ArmorClass}     Attack {m.AttackRating}\n" +
                $"Damage {m.MinMeleeDamage}-{m.MaxMeleeDamage} {string.Join(" ", riders)}\n" +
                $"Recovery {m.AttackRecoveryTime:0.00}s" + RangedLine(m) +
                $"\n<color=#d6bf95>Mig {a.might}   Int {a.intellect}   Per {a.personality}\nEnd {a.endurance}   Acc {a.accuracy}   Spd {a.speed}   Lck {a.luck}</color>" +
                (resists.Count > 0 ? "\nResist: " + string.Join(", ", resists) : ""),
                new Vector2(32, -532), new Vector2(237, 158), 15, Color.white, TextAnchor.UpperLeft);
            stats.resizeTextForBestFit = true;
            stats.resizeTextMinSize = 10;
            stats.resizeTextMaxSize = 15;
            stats.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>"Shoot: atk 14, dmg 2-7, rec 1.10s" when the member has a working ranged weapon.</summary>
        private static string RangedLine(PartyMember m)
        {
            if (!m.HasRangedAttack) return "";
            var riders = new List<string>();
            foreach (var r in m.EquipmentBonuses.Ranged.riders) riders.Add($"+{r.dice}d{r.sides} {r.type.ToString().ToLowerInvariant()}");
            return $"\nShoot: atk {m.RangedAttackRating}, dmg {m.MinRangedDamage}-{m.MaxRangedDamage}" +
                   $"{(riders.Count > 0 ? " " + string.Join(" ", riders) : "")}, rec {m.RangedRecoveryTime:0.00}s";
        }

        private static readonly EquipSlot[] SideSlots =
        {
            EquipSlot.Helm, EquipSlot.Ranged, EquipSlot.MainHand, EquipSlot.Gloves, EquipSlot.Ring1, EquipSlot.Boots,
            EquipSlot.Amulet, EquipSlot.Cloak, EquipSlot.OffHand, EquipSlot.Armor, EquipSlot.Ring2
        };

        private void BuildPaperdoll(PartyMember m)
        {
            var stage = Panel("Paperdoll", 742, 88, 388, 610);
            paperdoll.Draw(stage, m);
            UiBits.Outline(stage, Brass, 2);
            // Body regions are independent of transparent texture bounds. The side slots remain accessible
            // when layers cover each other or the player wants a specific ring or hand.
            Region(stage, EquipSlot.Armor, 0, 0, 388, 610);
            if (m.Equipped(EquipSlot.Cloak) != null) Region(stage, EquipSlot.Cloak, 55, 398, 278, 45);
            Region(stage, EquipSlot.Boots, 78, 443, 232, 137);
            if (m.Equipped(EquipSlot.Ranged) != null) Region(stage, EquipSlot.Ranged, 247, 52, 119, 135);
            Region(stage, EquipSlot.Helm, 131, 18, 126, 124);
            if (m.Equipped(EquipSlot.Amulet) != null) Region(stage, EquipSlot.Amulet, 161, 143, 66, 75);

            Region(stage, EquipSlot.MainHand, 12, 57, 110, 334);
            Region(stage, EquipSlot.OffHand, 266, 205, 115, 214);
            if (m.Equipped(EquipSlot.Gloves) != null) Region(stage, EquipSlot.Gloves, 85, 256, 39, 61);
            if (m.Equipped(EquipSlot.Ring1) != null) Region(stage, EquipSlot.Ring1, 92, 336, 15, 15);
            if (m.Equipped(EquipSlot.Ring2) != null)
                Region(stage, EquipSlot.Ring2, m.Equipped(EquipSlot.OffHand)?.IsShield == true ? 107 : 279, 336, 16, 15);
            for (int i = 0; i < SideSlots.Length; i++)
                SlotBox(m, SideSlots[i], new Vector2(i < 6 ? 652 : 1138, -88 - i % 6 * 103), new Vector2(82, 95));

            var drink = UiKit.Image(Content, "Drink", new Color32(83, 36, 39, 255));
            drink.raycastTarget = true;
            UiKit.TopLeft(drink.rectTransform, new Vector2(1138, -603), new Vector2(82, 95));
            UiBits.Outline(drink.rectTransform, Brass, 1);
            UiKit.Label(drink.rectTransform, "Drink\n<size=12>Held potion</size>", Vector2.zero, drink.rectTransform.sizeDelta,
                16, UiKit.Gold, TextAnchor.MiddleCenter);
            drink.gameObject.AddComponent<UiPointer>().Clicked = e =>
            {
                if (e.button == PointerEventData.InputButton.Left) DrinkHeld();
                else PutBackHeld();
            };
        }

        private void Region(RectTransform stage, EquipSlot slot, float x, float y, float w, float h)
        {
            var area = UiKit.Image(stage, "Wear " + slot, Color.clear);
            UiKit.TopLeft(area.rectTransform, new Vector2(x, -y), new Vector2(w, h));
            area.raycastTarget = true;
            var pointer = area.gameObject.AddComponent<UiPointer>();
            pointer.Entered = () => ShowInspect(held ?? Member.EquippedItem(slot));
            pointer.Exited = () => ShowInspect(held);
            pointer.Clicked = e =>
            {
                if (held == null || e.button != PointerEventData.InputButton.Left)
                    OnSlotClicked(slot, e.button);
                else if (held.Definition.IsConsumable) DrinkHeld();
                else if (!held.Definition.IsEquippable) Changed("That cannot be worn.");
                else OnSlotClicked(held.Definition.Fits(slot) ? slot : Member.SlotFor(held.Definition), e.button);
            };
        }

        private static string SlotName(EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.MainHand: return "Main hand";
                case EquipSlot.OffHand: return "Off hand";
                case EquipSlot.Armor: return "Body";
                case EquipSlot.Ring1: case EquipSlot.Ring2: return "Ring";
                default: return slot.ToString();
            }
        }

        private void SlotBox(PartyMember m, EquipSlot slot, Vector2 position, Vector2 size)
        {
            var item = m.EquippedItem(slot);
            var box = UiKit.Image(Content, slot + " Slot", new Color32(34, 32, 30, 255));
            box.raycastTarget = true;
            UiKit.TopLeft(box.rectTransform, position, size);
            UiKit.Label(box.rectTransform, SlotName(slot), new Vector2(0, 0), new Vector2(size.x, 20), 12, UiKit.Muted, TextAnchor.MiddleCenter);
            if (item != null)
                ItemFace(box.rectTransform, item, new Vector2(6, -22), new Vector2(size.x - 12, size.y - 28));
            else if (slot == EquipSlot.OffHand && m.Equipped(EquipSlot.MainHand) != null && m.Equipped(EquipSlot.MainHand).twoHanded)
                UiKit.Label(box.rectTransform, "(both hands)", Vector2.zero, size, 12, UiKit.Muted, TextAnchor.MiddleCenter);
            else
                UiKit.Label(box.rectTransform, "(empty)", Vector2.zero, size, 13, UiKit.Muted, TextAnchor.MiddleCenter);

            bool target = held != null && held.Definition.Fits(slot);
            UiBits.Outline(box.rectTransform, target ? UiKit.Gold : Brass, target ? 3 : 1);
            var pointer = box.gameObject.AddComponent<UiPointer>();
            pointer.Clicked = e => OnSlotClicked(slot, e.button);
            pointer.Entered = () => ShowInspect(item);
            pointer.Exited = () => ShowInspect(held);
        }

        private void BuildGrid(PartyMember m)
        {
            var inventory = m.Inventory;
            var background = UiKit.Image(Content, "Backpack", new Color(0.05f, 0.05f, 0.05f));
            background.raycastTarget = true;
            gridRect = background.rectTransform;
            UiKit.TopLeft(gridRect, GridOrigin, new Vector2(inventory.Columns * Cell, inventory.Rows * Cell));
            background.gameObject.AddComponent<UiPointer>().Clicked = e => OnGridClicked(e);

            for (int y = 0; y < inventory.Rows; y++)
                for (int x = 0; x < inventory.Columns; x++)
                {
                    var cell = UiKit.Image(gridRect, "Cell", (x + y) % 2 == 0 ? new Color32(40, 54, 65, 255) : new Color32(36, 49, 61, 255));
                    UiKit.TopLeft(cell.rectTransform, new Vector2(x * Cell + 1, -y * Cell - 1), new Vector2(Cell - 2, Cell - 2));
                }

            foreach (var item in inventory.Items)
            {
                var it = item;
                var face = ItemFace(gridRect, it, new Vector2(it.X * Cell + 2, -it.Y * Cell - 2),
                    new Vector2(it.Width * Cell - 4, it.Height * Cell - 4));
                face.raycastTarget = true;
                var pointer = face.gameObject.AddComponent<UiPointer>();
                pointer.Clicked = e => OnItemClicked(it, e);
                pointer.Entered = () => ShowInspect(it);
                pointer.Exited = () => ShowInspect(held);
            }
        }

        /// <summary>Compact items use a condition badge. Hover always exposes the full name and stats.</summary>
        private Image ItemFace(RectTransform parent, ItemInstance item, Vector2 position, Vector2 size)
        {
            var definition = item.Definition;
            bool magic = item.Identified && (item.Enchantments.Count > 0 || definition.fixedEnchantments?.Count > 0);
            var border = item.Broken ? UiKit.Warning : !item.Identified ? new Color(0.65f, 0.68f, 0.9f) :
                magic ? UiKit.Gold : ColorFor(definition);
            var face = UiKit.Image(parent, item.Name, item.Broken ? new Color(0.3f, 0.07f, 0.06f) : new Color(0.11f, 0.1f, 0.09f));
            UiKit.TopLeft(face.rectTransform, position, size);
            UiBits.Outline(face.rectTransform, border, 1f);

            if (!paperdoll.DrawIcon(face.rectTransform, item, size))
            {
                var sprite = LootManager.Instance != null ? LootManager.Instance.Art.ForItem(definition) : definition.Icon;
                bool caption = size.x >= 68 && size.y >= 72;
                if (sprite != null)
                {
                    var icon = UiKit.Image(face.rectTransform, "Icon", item.Broken ? new Color(1f, 0.5f, 0.5f) : Color.white);
                    icon.sprite = sprite;
                    icon.preserveAspect = true;
                    var rt = icon.rectTransform;
                    rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.one * 0.5f;
                    rt.anchoredPosition = new Vector2(0, caption ? 13 : 0);
                    rt.sizeDelta = new Vector2(size.x - 6, size.y - (caption ? 32 : 6));
                }
                if (caption || sprite == null)
                {
                    float height = sprite == null ? size.y : 28;
                    var label = UiKit.Label(face.rectTransform, item.Name, new Vector2(2, height - size.y),
                        new Vector2(size.x - 4, height), 12, magic ? UiKit.Gold : Color.white, TextAnchor.MiddleCenter);
                    label.resizeTextForBestFit = true;
                    label.resizeTextMinSize = 9;
                    label.resizeTextMaxSize = 12;
                    label.verticalOverflow = VerticalWrapMode.Truncate;
                }
            }
            if (item.Broken || !item.Identified || magic)
            {
                var badge = UiKit.Image(face.rectTransform, "Condition", new Color(0.06f, 0.04f, 0.04f, 0.94f));
                UiKit.TopLeft(badge.rectTransform, new Vector2(size.x - 16, -1), new Vector2(15, 16));
                UiKit.Label(badge.rectTransform, item.Broken ? "!" : !item.Identified ? "?" : "+",
                    Vector2.zero, badge.rectTransform.sizeDelta, 15, border, TextAnchor.MiddleCenter);
            }
            return face;
        }

        private static Color ColorFor(ItemDefinition item)
        {
            switch (item.type)
            {
                case ItemType.Weapon: return new Color(0.42f, 0.24f, 0.12f);
                case ItemType.Armor: return new Color(0.22f, 0.30f, 0.38f);
                case ItemType.Shield: return new Color(0.26f, 0.36f, 0.22f);
                case ItemType.Helm: case ItemType.Cloak: case ItemType.Gloves: case ItemType.Boots: return new Color(0.27f, 0.27f, 0.36f);
                case ItemType.Ring: case ItemType.Amulet: return new Color(0.40f, 0.33f, 0.12f);
                case ItemType.Potion: return new Color(0.50f, 0.16f, 0.22f);
                default: return new Color(0.32f, 0.30f, 0.27f);
            }
        }

        private void BuildHeldVisual()
        {
            heldVisual = null;
            if (held == null) return;
            var face = ItemFace(Content, held, Vector2.zero, new Vector2(held.Width * Cell - 4, held.Height * Cell - 4));
            var c = face.color;
            face.color = new Color(c.r, c.g, c.b, 0.85f);
            heldVisual = face.rectTransform;
            heldVisual.SetAsLastSibling();
            FollowPointer();
        }

        protected override void Update()
        {
            base.Update();
            if (IsOpen) FollowPointer();
        }

        private void FollowPointer()
        {
            var input = GameInput.Instance;
            if (heldVisual == null || input == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(Content, input.PointerScreenPosition, null, out var local))
            {
                // Content is stretched over the panel with a centred pivot; TopLeft anchors at the panel's top-left.
                var rect = Content.rect;
                var fromTopLeft = new Vector2(local.x - rect.xMin, local.y - rect.yMax);
                heldVisual.anchoredPosition = fromTopLeft - new Vector2(grabCell.x * Cell + Cell / 2f, -(grabCell.y * Cell + Cell / 2f));
            }
        }

        // ---------------------------------------------------------------- inspect

        private void ShowInspect(ItemInstance item)
        {
            if (inspectText == null) return;
            inspectText.text = item == null ? "<color=#e0c290>INSPECT</color>\n\nHover over an item or worn gear for details.\n\nRight-click a packed item to equip it or drink a potion." : Describe(item, Member);
        }

        internal static string Describe(ItemInstance instance, PartyMember m)
        {
            var item = instance.Definition;
            string kind = item.type == ItemType.Weapon && item.twoHanded ? "Two-handed weapon" : item.type.ToString();
            string tier = item.baseTier > 0 ? $", tier {item.baseTier}" : "";
            var lines = new List<string> { $"<b><color=#ffe080>{instance.Name}</color></b>   <size=13>{kind}{tier}</size>" };
            if (instance.Broken) lines.Add("<color=#f07055>Broken: it does nothing until repaired.</color>");
            if (item.IsWeapon)
            {
                string bonus = item.damageBonus > 0 ? $"+{item.damageBonus}" : item.damageBonus < 0 ? item.damageBonus.ToString() : "";
                lines.Add($"Damage {item.damageDiceCount}d{item.damageDiceSides}{bonus}, recovery x{item.recoveryMultiplier:0.0#}" +
                    (item.offHandAllowed ? ", can be wielded in the off hand" : ""));
            }
            if (item.armorClass > 0) lines.Add($"Armor Class +{item.armorClass}");
            if (item.spellPointBonus > 0) lines.Add($"Spell points +{item.spellPointBonus}");
            foreach (var line in ItemRules.EnchantmentLines(instance)) lines.Add($"<color=#ffe080>{line}</color>");
            if (!instance.Identified && item.IsUnique)
                lines.Add("<color=#b0b0d0>Unknown magic. Seek Torren or a Master of Appraisal (power 16).</color>");
            else if (!instance.Identified)
                lines.Add($"<color=#b0b0d0>Unidentified: works with its base stats only. Needs Appraisal power {ItemRules.IdentifyDifficulty(instance)}.</color>");
            if (instance.Broken)
                lines.Add($"<color=#b0b0d0>Needs Repair power {ItemRules.RepairDifficulty(instance)}.</color>");
            if (item.restoreHitPoints > 0) lines.Add($"Restores {item.restoreHitPoints} hit points");
            if (item.restoreSpellPoints > 0) lines.Add($"Restores {item.restoreSpellPoints} spell points");
            if (item.skill != null)
            {
                int rank = m != null ? m.SkillRank(item.skill) : 0;
                lines.Add($"Skill: {item.skill.DisplayName}" + (m == null ? "" : rank > 0 ? $" ({m.Name}: rank {rank})" : $" (<color=#f07055>{m.Name} lacks it</color>)"));
            }
            lines.Add($"<size=13>Size {item.width}x{item.height}, worth {ItemRules.KnownValue(instance)} gold</size>");
            if ((!item.IsUnique || instance.Identified) && !string.IsNullOrEmpty(item.Description)) lines.Add($"<i>{item.Description}</i>");
            return string.Join("\n", lines);
        }

        // ---------------------------------------------------------------- clicks

        private void OnGridClicked(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right) { PutBackHeld(); return; }
            if (held != null && CellUnder(e, out var cell)) PlaceHeld(cell);
        }

        private void OnItemClicked(ItemInstance item, PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right)
            {
                if (held != null) PutBackHeld();
                else QuickUse(item);
                return;
            }
            if (e.button != PointerEventData.InputButton.Left) return;

            if (held != null)
            {
                if (CellUnder(e, out var cell)) PlaceHeld(cell);
                return;
            }

            // Pick it up, remembering which of its cells was grabbed so it stays under the cursor the same way.
            CellUnder(e, out var grabbed);
            Member.Inventory.Remove(item);
            Hold(item, Member, false, EquipSlot.None, item.X, item.Y);
            grabCell = new Vector2Int(Mathf.Clamp(grabbed.x - item.X, 0, item.Width - 1), Mathf.Clamp(grabbed.y - item.Y, 0, item.Height - 1));
            Changed(null);
        }

        private void OnSlotClicked(EquipSlot slot, PointerEventData.InputButton button)
        {
            var m = Member;
            if (button == PointerEventData.InputButton.Right)
            {
                if (held != null) { PutBackHeld(); return; }
                if (m.Equipped(slot) == null) return;
                Changed(m.TryUnequipToInventory(slot) ? null : "No room in the pack for that.");
                return;
            }
            if (button != PointerEventData.InputButton.Left) return;

            if (held == null)
            {
                var item = m.Unequip(slot);
                if (item == null) return;
                Hold(item, m, true, slot, -1, -1);
                Changed(null);
                return;
            }

            var definition = held.Definition;
            if (!definition.Fits(slot))
            {
                Changed(definition.IsEquippable ? $"That goes in the {SlotName(definition.Slot)} slot." : "That can't be equipped.");
                return;
            }
            var check = m.CheckEquip(held, slot);
            if (check != EquipCheck.Ok)
            {
                Changed(EquipMessage(check, m, definition));
                return;
            }
            var displaced = m.Equip(held, slot);
            held = null;
            for (int i = 0; i < displaced.Count; i++)
            {
                if (i == 0) Hold(displaced[i], m, true, slot, -1, -1);
                else PutAway(displaced[i], m);
            }
            Changed(null);
        }

        private void QuickUse(ItemInstance item)
        {
            var m = Member;
            var definition = item.Definition;
            if (definition.IsConsumable)
            {
                var check = m.CheckDrink(definition);
                if (check != DrinkCheck.Ok) { Changed(DrinkMessage(check, m)); return; }
                m.Inventory.Remove(item);
                Changed(DrinkResult(m, definition));
            }
            else if (definition.IsEquippable)
            {
                var check = m.TryEquipFromInventory(item);
                Changed(check == EquipCheck.Ok ? null : EquipMessage(check, m, definition));
            }
            else
            {
                Changed("Nothing to do with that yet.");
            }
        }

        private void DrinkHeld()
        {
            if (held == null) return;
            var m = Member;
            var check = m.CheckDrink(held.Definition);
            if (check != DrinkCheck.Ok) { Changed(DrinkMessage(check, m)); return; }
            var definition = held.Definition;
            held = null;
            Changed(DrinkResult(m, definition));
        }

        private static string DrinkResult(PartyMember m, ItemDefinition potion)
        {
            int hp = m.CurrentHitPoints, sp = m.CurrentSpellPoints;
            m.Drink(potion);
            var parts = new List<string>();
            if (m.CurrentHitPoints > hp) parts.Add($"+{m.CurrentHitPoints - hp} HP");
            if (m.CurrentSpellPoints > sp) parts.Add($"+{m.CurrentSpellPoints - sp} SP");
            string line = $"{m.Name} drinks the {potion.DisplayName} ({string.Join(", ", parts)}).";
            Combat.CombatEvents.RaiseLog(line);
            return line;
        }

        // ---------------------------------------------------------------- held item

        private void Hold(ItemInstance item, PartyMember owner, bool fromSlot, EquipSlot slot, int x, int y)
        {
            held = item;
            heldOwner = owner;
            heldFromSlot = fromSlot;
            heldSlot = slot;
            heldX = x;
            heldY = y;
            grabCell = Vector2Int.zero;
        }

        /// <summary>Puts the held item down with the grabbed cell at <paramref name="cell"/>. Dropping onto exactly one item swaps them.</summary>
        private void PlaceHeld(Vector2Int cell)
        {
            var inventory = Member.Inventory;
            int x = Mathf.Clamp(cell.x - grabCell.x, 0, Mathf.Max(0, inventory.Columns - held.Width));
            int y = Mathf.Clamp(cell.y - grabCell.y, 0, Mathf.Max(0, inventory.Rows - held.Height));

            if (inventory.TryPlace(held, x, y))
            {
                held = null;
                Changed(null);
                return;
            }

            // Swap with the single item underneath, if taking it out makes room.
            ItemInstance under = null;
            int count = 0;
            foreach (var other in inventory.Items)
                if (x < other.X + other.Width && x + held.Width > other.X && y < other.Y + other.Height && y + held.Height > other.Y)
                {
                    under = other;
                    count++;
                }
            if (count == 1 && x + held.Width <= inventory.Columns && y + held.Height <= inventory.Rows)
            {
                int ux = under.X, uy = under.Y;
                inventory.Remove(under);
                if (inventory.TryPlace(held, x, y))
                {
                    Hold(under, Member, false, EquipSlot.None, ux, uy);
                    Changed(null);
                    return;
                }
                inventory.TryPlace(under, ux, uy);
            }
            Changed("It doesn't fit there.");
        }

        /// <summary>Returns the held item where it came from, or anywhere it fits, or to the ground as a last resort.</summary>
        private void PutBackHeld()
        {
            if (held == null) return;
            var item = held;
            var owner = heldOwner ?? Member;
            held = null;

            if (heldFromSlot && owner.EquippedItem(heldSlot) == null && owner.CheckEquip(item, heldSlot) == EquipCheck.Ok)
                owner.Equip(item, heldSlot);
            else if (!heldFromSlot && owner.Inventory.TryPlace(item, heldX, heldY)) { }
            else PutAway(item, owner);

            Changed(null);
        }

        /// <summary>Puts an item in the owner's pack, the shown member's, anyone's, or on the ground as a last resort.</summary>
        private void PutAway(ItemInstance item, PartyMember owner)
        {
            if (owner != null && owner.Inventory.TryAdd(item)) { }
            else if (Member != null && Member.Inventory.TryAdd(item)) { }
            else if (PartyManager.Instance != null && PartyManager.Instance.GiveItem(item) != null) { }
            else if (LootManager.Instance != null) LootManager.Instance.DropInFrontOfParty(item);
            else Debug.LogWarning($"InventoryUI: nowhere to put {item.Name}; it is lost.");
        }

        protected override void OnClosing()
        {
            PutBackHeld();
            message = null;
        }

        // ---------------------------------------------------------------- helpers

        private bool CellUnder(PointerEventData e, out Vector2Int cell)
        {
            cell = Vector2Int.zero;
            if (gridRect == null ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(gridRect, e.position, e.pressEventCamera, out var local))
                return false;
            // gridRect's pivot is its top-left corner: x grows right, y grows down as negative.
            cell = new Vector2Int(Mathf.FloorToInt(local.x / Cell), Mathf.FloorToInt(-local.y / Cell));
            return true;
        }

        private void Changed(string newMessage)
        {
            message = newMessage;
            Rebuild();
        }

        private static string EquipMessage(EquipCheck check, PartyMember m, ItemDefinition item)
        {
            switch (check)
            {
                case EquipCheck.Dead: return $"{m.Name} is dead.";
                case EquipCheck.MissingSkill: return $"{m.Name} needs the {item.skill.DisplayName} skill to use that.";
                case EquipCheck.NoRoomForOldItem: return "No room in the pack for what is equipped now.";
                case EquipCheck.HandsFull: return $"{m.Name} needs both hands for the {m.Equipped(EquipSlot.MainHand).DisplayName}.";
                default: return "That can't be equipped.";
            }
        }

        private static string DrinkMessage(DrinkCheck check, PartyMember m)
        {
            switch (check)
            {
                case DrinkCheck.HealingBlocked: return $"Something {m.Name} wears prevents potion healing.";
                case DrinkCheck.Dead: return $"{m.Name} is beyond the help of potions.";
                case DrinkCheck.NothingToRestore: return $"{m.Name} doesn't need that now.";
                default: return "That can't be drunk.";
            }
        }
    }
}
