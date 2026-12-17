using Fangwood.Data;
using UnityEditor;

namespace Fangwood.Editor
{
    internal static class UniqueTreasures
    {
        private const string Root = "Assets/Data/Items/";

        internal static ItemDefinition[] Create()
        {
            var lantern = TestRoomBuilder.LoadOrCreate<ItemDefinition>(Root + "Lanternheart.asset", "Lanternheart", i =>
            {
                Configure(i, ItemType.Amulet, 6000, UniqueKind.Artifact, false);
                i.fixedEnchantments.Add(Roll("Wellspring", 25));
                i.fixedEnchantments.Add(Roll("Welling", 1));
            }, "A flame flickers inside the amber each time the bell tolls.");
            var boots = TestRoomBuilder.LoadOrCreate<ItemDefinition>(Root + "Stride of the Long Road.asset", "Stride of the Long Road", i =>
            {
                Configure(i, ItemType.Boots, 7500, UniqueKind.Artifact, true);
                i.fixedEnchantments.Add(Roll("Deeproot", 15));
            }, "The soles still bear the dust of a kingdom lost beneath the sea.");
            var crown = TestRoomBuilder.LoadOrCreate<ItemDefinition>(Root + "Crown of the Drowned King.asset", "Crown of the Drowned King", i =>
            {
                Configure(i, ItemType.Helm, 12000, UniqueKind.Relic, true);
                i.fixedEnchantments.Add(Roll("Lamplight", 30));
                i.fixedEnchantments.Add(Roll("Hearthsong", 30));
                i.luckPenalty = 20;
                i.blocksHealingPotions = true;
            }, "Every cup tastes of salt.");
            return new[] { lantern, boots, crown };
        }

        internal static void BindLantern(MonsterDefinition monster)
        {
            var lantern = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Root + "Lanternheart.asset");
            if (lantern == null) lantern = Create()[0];
            if (!monster.loot.Exists(d => d.item == lantern))
                monster.loot.Add(new LootDrop { item = lantern, chancePercent = 100 });
        }

        private static void Configure(ItemDefinition i, ItemType type, int value, UniqueKind kind, bool random)
        {
            i.type = type;
            i.value = value;
            i.uniqueKind = kind;
            i.randomUnique = random;
            i.enchantable = false;
            i.width = i.height = type == ItemType.Amulet ? 1 : 2;
        }

        private static EnchantmentRoll Roll(string name, int amount)
        {
            var effect = AssetDatabase.LoadAssetAtPath<EnchantmentDefinition>($"Assets/Data/Enchantments/{name}.asset");
            if (effect == null) throw new System.InvalidOperationException($"Missing enchantment {name}");
            return new EnchantmentRoll(effect, amount);
        }
    }
}
