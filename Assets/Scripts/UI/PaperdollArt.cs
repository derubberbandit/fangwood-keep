using Fangwood.Data;
using Fangwood.Party;
using UnityEngine;
using UnityEngine.UI;

namespace Fangwood.UI
{
    /// <summary>Paints one equipment snapshot. Atlas rectangles use top-left coordinates in the 1774 x 887 source sheets.</summary>
    [System.Serializable]
    public sealed class PaperdollArt
    {
        public Texture2D heroes, armor, weapons, regalia, alcove, arsenal;

        public void Draw(RectTransform stage, PartyMember member)
        {
            if (heroes == null) return;
            new Figure(this, stage, member).Draw();
        }

        private readonly struct Piece
        {
            public readonly Texture2D sheet;
            public readonly Rect source;
            public readonly float x, y, width, height, angle, pivot, grip;

            public Piece(Texture2D sheet, Rect source, float x, float y, float width, float height,
                float angle = 0, float pivot = 0.5f, float grip = 0.5f)
            {
                this.sheet = sheet;
                this.source = source;
                this.x = x;
                this.y = y;
                this.width = width;
                this.height = height;
                this.angle = angle;
                this.pivot = pivot;
                this.grip = grip;
            }
        }

        private Piece Select(ItemDefinition item, int side = -1)
        {
            string skill = item.skill == null ? "" : item.skill.Id;
            switch (item.type)
            {
                case ItemType.Helm:
                    return item.uniqueKind == UniqueKind.Relic
                        ? new Piece(regalia, new Rect(460, 54, 405, 275), 0, 58, 106, 68)
                        : new Piece(regalia, new Rect(80, 0, 290, 396), 0, 89, 105, 129);
                case ItemType.Amulet: return new Piece(regalia, new Rect(477, 452, 373, 393), 0, 187, 83, 91);
                case ItemType.Cloak: return new Piece(regalia, new Rect(40, 440, 363, 442), 0, 347, 311, 414);
                case ItemType.Ring: return new Piece(regalia, new Rect(933, 511, 349, 280), side * 93, 343, 15, 13);
                case ItemType.Boots: return new Piece(regalia, new Rect(1373, 7, 363, 405), 0, 0, 0, 0);
                case ItemType.Gloves: return new Piece(regalia, new Rect(927, 58, 367, 321), 0, 0, 0, 0);
                case ItemType.Shield:
                    if (item.Id.Contains("buckler"))
                        return new Piece(arsenal, new Rect(1396, 279, 315, 319), 99, 332, 109, 109);
                    if (item.Id.Contains("round"))
                        return new Piece(arsenal, new Rect(858, 190, 483, 493), 99, 327, 149, 149);
                    return new Piece(weapons, new Rect(505, 444, 279, 436), 103, 329, 138, 202);
                case ItemType.Armor:
                    if (skill == "") return new Piece(armor, new Rect(1321, 55, 453, 805), 0, 343, 268, 414);
                    if (skill == "skill.chain") return new Piece(armor, new Rect(469, 86, 402, 646), 0, 276, 201, 269);
                    if (skill == "skill.leather") return new Piece(armor, new Rect(909, 82, 411, 644), 0, 256, 200, 230);
                    return new Piece(armor, new Rect(27, 74, 397, 656), 0, 273, 211, 269);
                case ItemType.Weapon:
                    if (skill == "skill.firearms")
                        return new Piece(arsenal, new Rect(560, 12, 157, 854), 20, 243, 70, 418, -35);
                    if (item.isRanged && item.width > 1)
                        return new Piece(weapons, new Rect(1370, 450, 365, 428), 57, 202, 220, 280, -23);
                    if (item.isRanged)
                        return new Piece(weapons, new Rect(1021, 445, 114, 433), 65, 245, 100, 403, -22);
                    float x = side * 91;
                    switch (skill)
                    {
                        case "skill.dagger": return new Piece(weapons, new Rect(1021, 28, 137, 381), x, 336, 46, 155, -side * 19, 0.79f);
                        case "skill.mace": return new Piece(weapons, new Rect(564, 0, 151, 427), x, 336, 80, 235, -side * 14, 0.81f);
                        case "skill.axe": return new Piece(weapons, new Rect(71, 445, 224, 437), x, 336, 122, 268, -side * 7, 0.78f, 0.64f);
                        case "skill.staff": return new Piece(weapons, new Rect(1491, 0, 129, 441), x, 336, 94, 482, -side * 9, 0.56f);
                        case "skill.spear": return new Piece(arsenal, new Rect(182, 0, 94, 885), x, 336, 55, 522, -side * 10, 0.56f);
                        default: return new Piece(weapons, new Rect(118, 2, 155, 425), x, 336, 84, item.twoHanded ? 351 : 297, -side * 14, 0.79f);
                    }
                default: return default;
            }
        }

        private static Rect UV(Rect r) => new Rect(r.x / 1774, 1 - r.yMax / 887, r.width / 1774, r.height / 887);

        private static Color Tint(Fangwood.Items.ItemInstance item)
        {
            if (item == null) return Color.white;
            var d = item.Definition;
            if (item.Broken) return new Color(0.76f, 0.35f, 0.33f);
            if (d.IsUnique && item.Identified) return new Color(1f, 0.87f, 0.6f);
            if (d.baseTier == 1) return new Color(0.86f, 0.76f, 0.67f);
            if (d.baseTier == 4) return new Color(0.76f, 0.89f, 1f);
            if (d.baseTier == 5) return new Color(1f, 0.83f, 0.53f);
            return Color.white;
        }

        public bool DrawIcon(RectTransform parent, Fangwood.Items.ItemInstance item, Vector2 size)
        {
            var part = Select(item.Definition);
            if (part.sheet == null || item.Definition.Icon != null) return false;
            var icon = new GameObject("Equipment icon", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            icon.transform.SetParent(parent, false);
            icon.raycastTarget = false;
            icon.texture = part.sheet;
            icon.uvRect = UV(part.source);
            icon.color = Tint(item);
            float aspect = Mathf.Clamp(part.source.width / part.source.height, 0.26f, 1.3f);
            float height = Mathf.Min(size.y - 5, (size.x - 5) / aspect);
            icon.rectTransform.sizeDelta = new Vector2(height * aspect, height);
            return true;
        }

        private sealed class Figure
        {
            private readonly PaperdollArt art;
            private readonly RectTransform stage;
            private readonly PartyMember member;
            private readonly float bodyX;

            internal Figure(PaperdollArt art, RectTransform stage, PartyMember member)
            {
                this.art = art;
                this.stage = stage;
                this.member = member;
                int index = PortraitArt.StarterIndex(member.Name);
                bodyX = 443.5f * Mathf.Max(0, index);
            }

            // Positions are relative to the centre line of the 388 x 610 alcove, measured down from its top.
            private void Layer(EquipSlot slot, Texture2D sheet, Rect source, float x, float y, float w, float h,
                float angle = 0, float pivot = 0.5f, float grip = 0.5f)
            {
                if (sheet == null) return;
                var item = member.EquippedItem(slot);
                var image = new GameObject(slot != EquipSlot.None ? "Worn " + slot : sheet == art.alcove ? "Alcove" : w == 267 ? "Hero" : "Grip",
                    typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                var rt = image.rectTransform;
                rt.SetParent(stage, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1);
                rt.pivot = new Vector2(grip, 1 - pivot);
                rt.sizeDelta = new Vector2(w, h);
                rt.anchoredPosition = new Vector2(x, -y);
                rt.localRotation = Quaternion.Euler(0, 0, angle);
                image.texture = sheet;
                image.uvRect = UV(source);
                image.raycastTarget = false;
                image.color = Tint(item);
            }

            private void Wear(EquipSlot slot, int side = -1)
            {
                var item = member.Equipped(slot);
                if (item == null) return;
                var part = art.Select(item, side);
                Layer(slot, part.sheet, part.source, part.x, part.y, part.width, part.height, part.angle, part.pivot, part.grip);
            }

            internal void Draw()
            {
                if (art.alcove != null)
                    Layer(EquipSlot.None, art.alcove, new Rect(0, 0, 1774, 887), 0, 305, 388, 610);
                Wear(EquipSlot.Cloak);
                Wear(EquipSlot.Ranged);
                var ranged = member.Equipped(EquipSlot.Ranged);
                if (ranged != null && ranged.width == 1 && ranged.skill?.Id == "skill.bow")
                    Layer(EquipSlot.Ranged, art.regalia, new Rect(1450, 443, 211, 440), -77, 186, 85, 210, 14);

                Layer(EquipSlot.None, art.heroes, new Rect(bodyX, 0, 443.5f, 887), 0, 307, 267, 534);
                if (member.Equipped(EquipSlot.Boots) != null)
                {
                    Layer(EquipSlot.Boots, art.regalia, new Rect(1373, 7, 174, 405), -59, 494, 84, 162);
                    Layer(EquipSlot.Boots, art.regalia, new Rect(1562, 7, 174, 405), 59, 494, 84, 162);
                }
                Wear(EquipSlot.Armor);
                Wear(EquipSlot.Amulet);
                Wear(EquipSlot.Helm);
                Weapon(EquipSlot.MainHand, -1);
                var off = member.Equipped(EquipSlot.OffHand);
                if (off != null && !off.IsShield) Weapon(EquipSlot.OffHand, 1);
                if (member.Equipped(EquipSlot.Gloves) != null)
                {
                    Layer(EquipSlot.Gloves, art.regalia, new Rect(927, 58, 177, 321), -87, 305, 57, 110, -12);
                    Layer(EquipSlot.Gloves, art.regalia, new Rect(1111, 58, 183, 321), 87, 305, 57, 110, 12);
                }
                if (off != null && off.IsShield) Wear(EquipSlot.OffHand);
                Wear(EquipSlot.Ring1);
                if (off != null && off.IsShield && member.Equipped(EquipSlot.Ring2) != null)
                    Layer(EquipSlot.Ring2, art.regalia, art.Select(member.Equipped(EquipSlot.Ring2)).source, -81, 343, 15, 13);
                else Wear(EquipSlot.Ring2, 1);
            }

            private void Weapon(EquipSlot slot, int side)
            {
                var item = member.Equipped(slot);
                if (item == null) return;
                Wear(slot, side);
                // Restore only the gripping fingers in front of the haft.
                float hand = side < 0 ? 73 : 373;
                Layer(EquipSlot.None, art.heroes, new Rect(bodyX + hand - 29, 462, 58, 57),
                    (hand - 221.75f) * 534 / 887, 335.3f, 34.92f, 34.32f);
            }
        }
    }
}
