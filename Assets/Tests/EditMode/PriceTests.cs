using Fangwood.Data;
using Fangwood.Items;
using NUnit.Framework;
using UnityEngine;

namespace Fangwood.Tests
{
    public class PriceTests
    {
        [TestCase(0, 150, 30)]
        [TestCase(8, 134, 38)]
        [TestCase(25, 100, 55)]
        [TestCase(int.MaxValue, 100, 60)]
        public void TradingPowerRespectsCaps(int power, int buy, int sell)
        {
            var d = ScriptableObject.CreateInstance<ItemDefinition>();
            try
            {
                d.value = 100;
                var item = new ItemInstance(d);
                Assert.AreEqual(buy, TradeRules.BuyPrice(item, power));
                Assert.AreEqual(sell, TradeRules.SellPrice(item, power));
                item.Identified = false;
                Assert.AreEqual(25 * sell / 100, TradeRules.SellPrice(item, power));
                item.Identified = true;
                item.Broken = true;
                Assert.AreEqual(10 * sell / 100, TradeRules.SellPrice(item, power));
                Assert.AreEqual(20, TradeRules.RepairPrice(item));
            }
            finally { Object.DestroyImmediate(d); }
        }
    }
}
