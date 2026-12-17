using System;
using Fangwood.Data;
using Fangwood.Party;

namespace Fangwood.Items
{
    /// <summary>Prices use integer hundredths. Round the buyer's cost up and the seller's proceeds down.</summary>
    public static class TradeRules
    {
        public const string TradingId = "skill.trading";
        public const int LessonCost = 25;

        public static int BuyPrice(ItemInstance item, int power)
        {
            if (item?.Definition != null && item.Definition.IsUnique) return 0;
            long percent = 150 - 2 * Math.Min(25, Math.Max(0, power));
            return (int)Math.Min(int.MaxValue, (ItemRules.Value(item) * percent + 99) / 100);
        }

        public static int SellPrice(ItemInstance item, int power)
        {
            if (item?.Definition != null && item.Definition.IsUnique) return ItemRules.KnownValue(item) / 2;
            long percent = 30 + Math.Min(30, Math.Max(0, power));
            return (int)(ItemRules.KnownValue(item) * percent / 100);
        }

        public static int IdentifyPrice(ItemInstance item) => 5 * ItemRules.ItemLevel(item);
        public static int RepairPrice(ItemInstance item) => Math.Max(1, (int)((ItemRules.Value(item) + 4L) / 5));

        public static int Power(PartyManager party) => Math.Min(30, party.BestSkillPower(TradingId, out _));

        public static bool Buy(PartyManager party, PartyMember buyer, ItemDefinition definition)
        {
            if (definition == null || !party.OwnsMember(buyer)) return false;
            var item = new ItemInstance(definition);
            int price = BuyPrice(item, Power(party));
            if (price <= 0 || price > party.Gold || !buyer.Inventory.TryAdd(item)) return false;
            return party.TrySpendGold(price);
        }

        public static bool Sell(PartyManager party, PartyMember seller, ItemInstance item)
        {
            if (item == null || !party.OwnsMember(seller) || !seller.Inventory.Contains(item)) return false;
            int price = SellPrice(item, Power(party));
            if (price <= 0 || price > int.MaxValue - party.Gold) return false;
            seller.Inventory.Remove(item);
            party.AddGold(price);
            return true;
        }

        public static bool Service(PartyManager party, PartyMember owner, ItemInstance item, bool repair)
        {
            if (item == null || !party.OwnsMember(owner) || (!owner.Inventory.Contains(item) && !owner.IsEquipped(item))) return false;
            if (repair ? !item.Broken : item.Identified) return false;
            int price = repair ? RepairPrice(item) : IdentifyPrice(item);
            if (price > party.Gold) return false;
            if (repair) item.Broken = false;
            else item.Identified = true;
            if (owner.IsEquipped(item)) owner.EquipmentChanged();
            return party.TrySpendGold(price);
        }

        public static bool LearnTrading(PartyManager party, PartyMember student, SkillDefinition skill)
        {
            if (skill == null || skill.Id != TradingId || !party.OwnsMember(student) || student.IsDead ||
                party.Gold < LessonCost || !student.LearnSkill(skill)) return false;
            return party.TrySpendGold(LessonCost);
        }
    }
}
