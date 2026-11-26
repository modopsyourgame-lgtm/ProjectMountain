using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ProjectMountain.Tests
{
    public sealed class RelicTests
    {
        private GameBalance balance;

        [SetUp] public void SetUp() => balance = ScriptableObject.CreateInstance<GameBalance>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(balance);

        [Test]
        public void SeedsRarityBurialAndSpacing()
        {
            var field = new MountainField(balance);
            var first = RelicPlacement.Generate(field, balance, 9385);
            CollectionAssert.AreEqual(first, RelicPlacement.Generate(field, balance, 9385));
            Assert.That(first.Zip(RelicPlacement.Generate(field, balance, 9386), (a, b) => a != b).All(x => x), Is.True);
            foreach (int seed in Enumerable.Range(0, 24))
            {
                var points = RelicPlacement.Generate(field, balance, seed);
                Assert.That(points.Length, Is.EqualTo(5));
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 p = points[i];
                    Assert.That(RelicPlacement.Buried(field, p, balance.relicBurialClearance), Is.True);
                    float radial = new Vector2(p.x, p.z).magnitude / (balance.radius * (1 - p.y / balance.height));
                    switch (balance.relics[i].rarity)
                    {
                        case RelicRarity.Common:
                            Assert.That(radial, Is.InRange(.5f, 1));
                            break;
                        case RelicRarity.Rare:
                            Assert.That(radial, Is.InRange(.25f, .5f));
                            break;
                        case RelicRarity.Legendary:
                            Assert.That(radial, Is.InRange(0, .25f));
                            break;
                    }
                    for (int j = 0; j < i; j++)
                        Assert.That(Vector3.Distance(p, points[j]), Is.GreaterThanOrEqualTo(5));
                }
            }
        }

        [Test]
        public void RelicEffectsMultiplyOnce()
        {
            var inventory = new MountainInventory(balance);
            var stats = inventory.Modifiers;
            Assert.That(stats.Collect(RelicKind.Gloves), Is.True);
            Assert.That(Mathf.Pow(stats.DigRadius(1.6f) / 1.6f, 3), Is.EqualTo(1.2f).Within(.0001f));
            Assert.That(stats.Collect(RelicKind.GiantHand), Is.True);
            Assert.That(stats.Radius, Is.EqualTo(1.3f));
            Assert.That(stats.DigRadius(1.6f), Is.EqualTo(1.6f * 1.3f * Mathf.Pow(1.2f, 1f / 3)).Within(.0001f));
            Assert.That(stats.Collect(RelicKind.Boots), Is.True);
            Assert.That(stats.Speed, Is.EqualTo(1.15f));
            Assert.That(stats.Collect(RelicKind.Pouch), Is.True);
            Assert.That(inventory.Capacity, Is.EqualTo(3));
            Assert.That(stats.Collect(RelicKind.Coin), Is.True);
            Assert.That(stats.Collect(RelicKind.Coin), Is.False);
            Assert.That(inventory.TryStoreLog(TreeKind.OldGrowth), Is.True);
            Assert.That(inventory.Sell(), Is.EqualTo(75));
            Assert.That(inventory.Modifiers.FoundCount, Is.EqualTo(5));
        }
    }
}
