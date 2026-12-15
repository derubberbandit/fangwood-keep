using System.Collections.Generic;
using Fangwood.Data;

namespace Fangwood.Items
{
    /// <summary>One carried item: what it is and where its top-left cell sits in an inventory grid.</summary>
    public class ItemInstance
    {
        public ItemDefinition Definition { get; }
        public int X { get; internal set; }
        public int Y { get; internal set; }

        public ItemInstance(ItemDefinition definition) { Definition = definition; }

        public int Width => Definition != null ? System.Math.Max(1, Definition.width) : 1;
        public int Height => Definition != null ? System.Math.Max(1, Definition.height) : 1;

        public bool Covers(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Height;
    }

    /// <summary>
    /// A character's backpack: a columns x rows grid where each item covers width x height cells and items never
    /// overlap. Plain C# so the placement rules are testable. Saving stores each item's id and cell.
    /// </summary>
    public class InventoryGrid
    {
        public const int DefaultColumns = 14;
        public const int DefaultRows = 9;

        public int Columns { get; }
        public int Rows { get; }

        private readonly List<ItemInstance> items = new List<ItemInstance>();
        public IReadOnlyList<ItemInstance> Items => items;

        public InventoryGrid(int columns = DefaultColumns, int rows = DefaultRows)
        {
            Columns = System.Math.Max(1, columns);
            Rows = System.Math.Max(1, rows);
        }

        /// <summary>Would an item of this size fit with its top-left at (x, y)? <paramref name="ignore"/> is treated as absent (moving it).</summary>
        public bool CanPlace(ItemDefinition definition, int x, int y, ItemInstance ignore = null)
        {
            if (definition == null) return false;
            int w = System.Math.Max(1, definition.width), h = System.Math.Max(1, definition.height);
            if (x < 0 || y < 0 || x + w > Columns || y + h > Rows) return false;
            foreach (var other in items)
            {
                if (other == ignore) continue;
                if (x < other.X + other.Width && x + w > other.X && y < other.Y + other.Height && y + h > other.Y)
                    return false;
            }
            return true;
        }

        /// <summary>Puts an item (new or already here) at (x, y). False and nothing changes if it doesn't fit.</summary>
        public bool TryPlace(ItemInstance item, int x, int y)
        {
            if (item == null || !CanPlace(item.Definition, x, y, item)) return false;
            item.X = x;
            item.Y = y;
            if (!items.Contains(item)) items.Add(item);
            return true;
        }

        /// <summary>First free spot scanning rows top to bottom, then columns left to right.</summary>
        public bool FindFirstFit(ItemDefinition definition, out int x, out int y)
        {
            for (y = 0; y < Rows; y++)
                for (x = 0; x < Columns; x++)
                    if (CanPlace(definition, x, y)) return true;
            x = y = -1;
            return false;
        }

        /// <summary>Adds an item at the first free spot. Null if there is no room.</summary>
        public ItemInstance TryAdd(ItemDefinition definition)
        {
            if (definition == null || !FindFirstFit(definition, out int x, out int y)) return null;
            var item = new ItemInstance(definition) { X = x, Y = y };
            items.Add(item);
            return item;
        }

        /// <summary>Adds an existing instance at the first free spot. False if there is no room.</summary>
        public bool TryAdd(ItemInstance item)
        {
            if (item == null || !FindFirstFit(item.Definition, out int x, out int y)) return false;
            return TryPlace(item, x, y);
        }

        public bool Remove(ItemInstance item) => item != null && items.Remove(item);

        public ItemInstance ItemAt(int x, int y)
        {
            foreach (var item in items)
                if (item.Covers(x, y)) return item;
            return null;
        }

        public bool Contains(ItemInstance item) => item != null && items.Contains(item);

        public void Clear() => items.Clear();
    }
}
