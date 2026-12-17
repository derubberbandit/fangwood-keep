using System.Collections.Generic;
using Fangwood.Data;
using UnityEngine;

namespace Fangwood.Items
{
    /// <summary>Shared icon fallback for world loot and the pack. A definition's custom sprite wins.</summary>
    public sealed class LootArt
    {
        // Loot.png reads left to right from the top. One pixel of breathing room is built into each tile.
        private enum Tile
        {
            Chest, Coins, Bag, Red, Blue, Dust, Sword,
            Dagger, Axe, Mace, Spear, Staff, Bow, Crossbow,
            Gun, Armor, Leather, Mail, Robe, Shield, Helm,
            Gloves, Boots, Amulet, Ring, Cloak, Book, Scroll
        }

        private readonly Texture2D atlas;
        private readonly Dictionary<Tile, Sprite> cache = new Dictionary<Tile, Sprite>();
        public LootArt(Texture2D atlas) => this.atlas = atlas;

        public Sprite ForPickup(WorldPickup pickup)
        {
            if (pickup.IsChest) return Get(Tile.Chest);
            var contents = pickup.Contents;
            if (contents.Count == 0) return Get(Tile.Coins);
            if (contents.Count > 1 || pickup.gold > 0) return Get(Tile.Bag);
            return ForItem(contents[0].Definition);
        }

        public Sprite ForItem(ItemDefinition item)
        {
            if (item == null) return null;
            if (item.Icon != null) return item.Icon;
            string skill = item.skill != null ? item.skill.Id : "";
            switch (item.type)
            {
                case ItemType.Weapon:
                    switch (skill)
                    {
                        case "skill.dagger": return Get(Tile.Dagger);
                        case "skill.axe": return Get(Tile.Axe);
                        case "skill.mace": return Get(Tile.Mace);
                        case "skill.spear": return Get(Tile.Spear);
                        case "skill.staff": return Get(Tile.Staff);
                        case "skill.firearms": return Get(Tile.Gun);
                        case "skill.bow": return Get(item.width > 1 ? Tile.Crossbow : Tile.Bow);
                        default: return Get(item.isRanged ? Tile.Bow : Tile.Sword);
                    }
                case ItemType.Armor:
                    if (skill == "skill.chain") return Get(Tile.Mail);
                    if (skill == "skill.leather") return Get(Tile.Leather);
                    return Get(skill == "" ? Tile.Robe : Tile.Armor);
                case ItemType.Potion: return Get(item.restoreHitPoints > 0 ? Tile.Red : Tile.Blue);
                case ItemType.Shield: return Get(Tile.Shield);
                case ItemType.Helm: return Get(Tile.Helm);
                case ItemType.Boots: return Get(Tile.Boots);
                case ItemType.Gloves: return Get(Tile.Gloves);
                case ItemType.Amulet: return Get(Tile.Amulet);
                case ItemType.Ring: return Get(Tile.Ring);
                case ItemType.Cloak: return Get(Tile.Cloak);
                case ItemType.Book: return Get(Tile.Book);
                case ItemType.Scroll: return Get(Tile.Scroll);
                default: return Get(item.Id == "item.grave_dust" ? Tile.Dust : Tile.Bag);
            }
        }

        private Sprite Get(Tile tile)
        {
            if (atlas == null || atlas.width != 224 || atlas.height != 128) return null;
            if (cache.TryGetValue(tile, out var sprite)) return sprite;
            int index = (int)tile;
            var rect = new Rect(index % 7 * 32, (3 - index / 7) * 32, 32, 32);
            sprite = Sprite.Create(atlas, rect, Vector2.one * 0.5f, 32, 0, SpriteMeshType.FullRect);
            sprite.name = tile.ToString();
            cache.Add(tile, sprite);
            return sprite;
        }

        public void Release()
        {
            foreach (var sprite in cache.Values) Object.Destroy(sprite);
            cache.Clear();
        }
    }
}
