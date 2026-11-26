using NUnit.Framework;
using UnityEngine;

namespace ProjectMountain.Tests
{
    public sealed class ShopTests
    {
        [Test]
        public void PricesDuplicateBuysAndBagOrder()
        {
            var balance = ScriptableObject.CreateInstance<GameBalance>();
            try
            {
                var inventory = new MountainInventory(balance);
                Assert.That(inventory.Buy(ShopItem.Shovel), Is.False);
                for (int i = 0; i < 4; i++)
                {
                    for (int j = 0; j < 4; j++) Assert.That(inventory.TryStoreLog(TreeKind.OldGrowth), Is.True);
                    inventory.Sell();
                }
                Assert.That(inventory.Buy(ShopItem.BagTwo), Is.False);
                Assert.That(inventory.Money, Is.EqualTo(960));
                Assert.That(inventory.Buy(ShopItem.BagOne), Is.True);
                Assert.That(inventory.Capacity, Is.EqualTo(4));
                Assert.That(inventory.Buy(ShopItem.BagOne), Is.False);
                Assert.That(inventory.Buy(ShopItem.BagTwo), Is.True);
                Assert.That(inventory.Capacity, Is.EqualTo(8));
                Assert.That(inventory.Buy(ShopItem.Shovel), Is.True);
                Assert.That(inventory.Select(ToolKind.Shovel), Is.True);
                Assert.That(inventory.Money, Is.EqualTo(110));
            }
            finally
            {
                Object.DestroyImmediate(balance);
            }
        }

        [Test]
        public void DetectorStrengthFollowsDistanceWithACloserFasterBeep()
        {
            Assert.That(RelicSignal.Strength(15.01f, 15), Is.Null);
            Assert.That(RelicSignal.Strength(15, 15), Is.Zero);
            Assert.That(RelicSignal.Strength(7.5f, 15), Is.EqualTo(.5));
            Assert.That(RelicSignal.Strength(0, 15), Is.EqualTo(1));
            Assert.That(RelicSignal.Interval(1, .95f, .14f), Is.LessThan(RelicSignal.Interval(0, .95f, .14f)));
        }
    }
}
