using Fangwood.Data;
using Fangwood.Monsters;
using Fangwood.UI;
using Fangwood.World;
using UnityEditor;
using UnityEngine;

namespace Fangwood.Editor
{
    internal static class TestRoomShop
    {
        internal static void Build(GameObject systems, Transform level, GameDatabase database)
        {
            var shop = systems.AddComponent<ShopUI>();
            shop.portrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Torren.png");
            shop.trading = database.Get<SkillDefinition>("skill.trading");
            shop.stock = new[]
            {
                database.Get<ItemDefinition>("item.redroot_tonic"),
                database.Get<ItemDefinition>("item.mossglass_draught"),
                database.Get<ItemDefinition>("item.ashwood_buckler"),
                database.Get<ItemDefinition>("item.leather_armor"),
                database.Get<ItemDefinition>("item.longsword"),
                database.Get<ItemDefinition>("item.shortbow"),
                database.Get<ItemDefinition>("item.chain_mail")
            };
            var keeper = new GameObject("Torren");
            keeper.transform.SetParent(level, false);
            keeper.transform.localPosition = new Vector3(7.25f, 0, -6.6f);
            var col = keeper.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = Vector3.up * 0.9f;
            col.size = new Vector3(1.1f, 1.8f, 0.52f);
            keeper.AddComponent<Quartermaster>().shop = shop;
            var portrait = new GameObject("Smith", typeof(SpriteRenderer), typeof(BillboardSprite));
            portrait.transform.SetParent(keeper.transform, false);
            portrait.GetComponent<SpriteRenderer>().sprite = shop.portrait;
        }
    }
}
