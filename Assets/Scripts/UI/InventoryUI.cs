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
    /// Inventory screen (I): a member's stats, paperdoll (weapon, armor, shield) and backpack grid.
    ///
    /// Mouse, old-school style: left-click an item to pick it up onto the cursor, left-click a cell to put it down
    /// (dropping onto a single item swaps the two). Click a paperdoll slot to equip the held item or pick up what is
    /// equipped. Click "Drink" with a potion held to drink it. Right-click an item for its quick use (equip or drink),
    /// or anywhere while holding something to put it back. Switch member tabs while holding an item to hand it over.
    /// Hover anything to inspect it.
    /// </summary>
    public class InventoryUI : GameMenu
    {
        private const float Cell = 40f;
        private static readonly Vector2 GridOrigin = new Vector2(620, -60);

        protected override string MenuName => "Inventory";
        protected override Vector2 PanelSize => new Vector2(1200, 700);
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

            // Behind everything: right-click anywhere puts the held item back.
            var catcher = UiKit.Image(Content, "Click Catcher", new Color(0, 0, 0, 0));
            catcher.raycastTarget = true;
            UiKit.Stretch(catcher.rectTransform);
            catcher.transform.SetAsFirstSibling();
            catcher.gameObject.AddComponent<UiPointer>().Clicked = e =>
            {
                if (e.button == PointerEventData.InputButton.Right) PutBackHeld();
            };

            UiKit.Label(Content, $"<b>{m.Name}</b>   <size=14>{m.Class.DisplayName}, level {m.Level}{(m.IsDead ? "  <color=#e06050>(dead)</color>" : "")}</size>",
                new Vector2(16, -52), new Vector2(580, 32), 22, UiKit.Gold);
            BuildStats(m);
            BuildPaperdoll(m);

            inspectText = UiKit.Label(Content, "", new Vector2(16, -470), new Vector2(580, 180), 15);
            inspectText.verticalOverflow = VerticalWrapMode.Truncate;
            inspectText.alignment = TextAnchor.UpperLeft;
            ShowInspect(held != null ? held.Definition : null);

            BuildGrid(m);

            UiKit.Label(Content, message ?? "", new Vector2(GridOrigin.x, GridOrigin.y - m.Inventory.Rows * Cell - 10),
                new Vector2(m.Inventory.Columns * Cell, 48), 15, UiKit.Warning, TextAnchor.UpperLeft);
            UiKit.Label(Content,
                "Left-click: pick up / put down.  Right-click: equip or drink, or put back what you hold.  " +
                "Change tabs while holding an item to give it to someone.  E or a click takes loot from the ground.  I or Esc closes.",
                new Vector2(16, -PanelSize.y + 44), new Vector2(PanelSize.x - 32, 36), 13, UiKit.Muted, TextAnchor.UpperLeft);

            BuildHeldVisual();
        }

        private void BuildStats(PartyMember m)
        {
            string sp = m.MaxSpellPoints > 0 ? $"SP {m.CurrentSpellPoints}/{m.MaxSpellPoints}\n" : "";
            UiKit.Label(Content,
                $"HP {m.CurrentHitPoints}/{m.MaxHitPoints}\n{sp}" +
                $"Armor Class {m.ArmorClass}\nAttack {m.AttackRating}\n" +
                $"Damage {m.MinMeleeDamage}-{m.MaxMeleeDamage} ({m.WeaponName})\n" +
                $"Recovery {m.AttackRecoveryTime:0.00}s",
                new Vector2(16, -92), new Vector2(330, 130), 15);
            var party = PartyManager.Instance;
            UiKit.Label(Content, $"Party gold: <b>{(party != null ? party.Gold : 0)}</b>",
                new Vector2(360, -92), new Vector2(230, 24), 16, UiKit.Gold);
        }

        private void BuildPaperdoll(PartyMember m)
        {
            float y = -232f;
            SlotBox(m, EquipSlot.Weapon, new Vector2(16, y), new Vector2(110, 200));
            SlotBox(m, EquipSlot.Armor, new Vector2(136, y), new Vector2(150, 200));
            SlotBox(m, EquipSlot.Shield, new Vector2(296, y), new Vector2(110, 200));

            var drink = UiKit.Image(Content, "Drink", new Color(0.3f, 0.12f, 0.16f));
            drink.raycastTarget = true;
            UiKit.TopLeft(drink.rectTransform, new Vector2(420, y), new Vector2(150, 200));
            UiKit.Label(drink.rectTransform, "Drink\n<size=12>(click with a potion held)</size>", Vector2.zero, new Vector2(150, 200), 15,
                UiKit.Muted, TextAnchor.MiddleCenter);
            drink.gameObject.AddComponent<UiPointer>().Clicked = e =>
            {
                if (e.button == PointerEventData.InputButton.Left) DrinkHeld();
                else PutBackHeld();
            };
        }

        private void SlotBox(PartyMember m, EquipSlot slot, Vector2 position, Vector2 size)
        {
            var item = m.Equipped(slot);
            var box = UiKit.Image(Content, slot + " Slot", new Color(0.16f, 0.15f, 0.13f));
            box.raycastTarget = true;
            UiKit.TopLeft(box.rectTransform, position, size);
            UiKit.Label(box.rectTransform, slot.ToString(), new Vector2(0, 0), new Vector2(size.x, 20), 12, UiKit.Muted, TextAnchor.MiddleCenter);
            if (item != null)
                ItemFace(box.rectTransform, item, new Vector2(8, -24), new Vector2(size.x - 16, size.y - 32));
            else
                UiKit.Label(box.rectTransform, "(empty)", Vector2.zero, size, 13, UiKit.Muted, TextAnchor.MiddleCenter);

            var pointer = box.gameObject.AddComponent<UiPointer>();
            pointer.Clicked = e => OnSlotClicked(slot, e.button);
            pointer.Entered = () => ShowInspect(item);
            pointer.Exited = () => ShowInspect(held?.Definition);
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
                    var cell = UiKit.Image(gridRect, "Cell", new Color(0.13f, 0.12f, 0.11f));
                    UiKit.TopLeft(cell.rectTransform, new Vector2(x * Cell + 1, -y * Cell - 1), new Vector2(Cell - 2, Cell - 2));
                }

            foreach (var item in inventory.Items)
            {
                var it = item;
                var face = ItemFace(gridRect, it.Definition, new Vector2(it.X * Cell + 2, -it.Y * Cell - 2),
                    new Vector2(it.Width * Cell - 4, it.Height * Cell - 4));
                face.raycastTarget = true;
                var pointer = face.gameObject.AddComponent<UiPointer>();
                pointer.Clicked = e => OnItemClicked(it, e);
                pointer.Entered = () => ShowInspect(it.Definition);
                pointer.Exited = () => ShowInspect(held?.Definition);
            }
        }

        /// <summary>A coloured block with the item's icon (if any) and name.</summary>
        private static Image ItemFace(RectTransform parent, ItemDefinition item, Vector2 position, Vector2 size)
        {
            var face = UiKit.Image(parent, item.DisplayName, ColorFor(item));
            UiKit.TopLeft(face.rectTransform, position, size);
            if (item.Icon != null)
            {
                var icon = UiKit.Image(face.rectTransform, "Icon", Color.white);
                icon.sprite = item.Icon;
                icon.preserveAspect = true;
                UiKit.Stretch(icon.rectTransform);
            }
            var label = UiKit.Label(face.rectTransform, item.DisplayName, new Vector2(2, -2), new Vector2(size.x - 4, size.y - 4), 11,
                Color.white, TextAnchor.UpperCenter);
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return face;
        }

        private static Color ColorFor(ItemDefinition item)
        {
            switch (item.type)
            {
                case ItemType.Weapon: return new Color(0.42f, 0.24f, 0.12f);
                case ItemType.Armor: return new Color(0.22f, 0.30f, 0.38f);
                case ItemType.Shield: return new Color(0.26f, 0.36f, 0.22f);
                case ItemType.Potion: return new Color(0.50f, 0.16f, 0.22f);
                default: return new Color(0.32f, 0.30f, 0.27f);
            }
        }

        private void BuildHeldVisual()
        {
            heldVisual = null;
            if (held == null) return;
            var face = ItemFace(Content, held.Definition, Vector2.zero, new Vector2(held.Width * Cell - 4, held.Height * Cell - 4));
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

        private void ShowInspect(ItemDefinition item)
        {
            if (inspectText == null) return;
            inspectText.text = item == null ? "<color=#99948c>Hover over an item to inspect it.</color>" : Describe(item, Member);
        }

        private static string Describe(ItemDefinition item, PartyMember m)
        {
            var lines = new List<string> { $"<b><color=#ffe080>{item.DisplayName}</color></b>   <size=13>{item.type}</size>" };
            if (item.IsWeapon)
            {
                string bonus = item.damageBonus > 0 ? $"+{item.damageBonus}" : item.damageBonus < 0 ? item.damageBonus.ToString() : "";
                lines.Add($"Damage {item.damageDiceCount}d{item.damageDiceSides}{bonus}, recovery x{item.recoveryMultiplier:0.0#}");
            }
            if ((item.IsArmor || item.IsShield) && item.armorClass > 0) lines.Add($"Armor Class +{item.armorClass}");
            if (item.restoreHitPoints > 0) lines.Add($"Restores {item.restoreHitPoints} hit points");
            if (item.restoreSpellPoints > 0) lines.Add($"Restores {item.restoreSpellPoints} spell points");
            if (item.skill != null)
            {
                int rank = m != null ? m.SkillRank(item.skill) : 0;
                lines.Add($"Skill: {item.skill.DisplayName}" + (m == null ? "" : rank > 0 ? $" ({m.Name}: rank {rank})" : $" (<color=#f07055>{m.Name} lacks it</color>)"));
            }
            lines.Add($"<size=13>Size {item.width}x{item.height}, worth {item.value} gold</size>");
            if (!string.IsNullOrEmpty(item.Description)) lines.Add($"<i>{item.Description}</i>");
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
                Hold(new ItemInstance(item), m, true, slot, -1, -1);
                Changed(null);
                return;
            }

            var definition = held.Definition;
            if (definition.Slot != slot)
            {
                Changed(definition.IsEquippable ? $"That goes in the {definition.Slot} slot." : "That can't be equipped.");
                return;
            }
            var check = m.CheckEquip(definition);
            if (check != EquipCheck.Ok)
            {
                Changed(EquipMessage(check, m, definition));
                return;
            }
            var old = m.Equip(definition);
            held = null;
            if (old != null) Hold(new ItemInstance(old), m, true, slot, -1, -1);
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

            if (heldFromSlot && owner.Equipped(heldSlot) == null && owner.CheckEquip(item.Definition) == EquipCheck.Ok)
                owner.Equip(item.Definition);
            else if (!heldFromSlot && owner.Inventory.TryPlace(item, heldX, heldY)) { }
            else if (owner.Inventory.TryAdd(item)) { }
            else if (Member != null && Member.Inventory.TryAdd(item)) { }
            else if (PartyManager.Instance != null && PartyManager.Instance.GiveItem(item.Definition) != null) { }
            else if (LootManager.Instance != null) LootManager.Instance.DropInFrontOfParty(item.Definition);
            else Debug.LogWarning($"InventoryUI: nowhere to put {item.Definition.DisplayName}; it is lost.");

            Changed(null);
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
                default: return "That can't be equipped.";
            }
        }

        private static string DrinkMessage(DrinkCheck check, PartyMember m)
        {
            switch (check)
            {
                case DrinkCheck.Dead: return $"{m.Name} is beyond the help of potions.";
                case DrinkCheck.NothingToRestore: return $"{m.Name} doesn't need that now.";
                default: return "That can't be drunk.";
            }
        }
    }
}
