using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectMountain.Tests
{
    public sealed class ManualLoopTests
    {
        [UnityTest]
        public IEnumerator DigIsAtomicWhenTheBagCannotFitItsWholeYield()
        {
            yield return SceneManager.LoadSceneAsync("ProjectMountain");
            yield return null;

            var game = Object.FindFirstObjectByType<MountainGame>();
            var inventory = game.Inventory;
            Assert.That(inventory.Select(ToolKind.Drill), Is.False);
            var field = game.Terrain.Field;
            var balance = game.Balance;
            Vector3 deposit = new(0.5f, 1.5f, -15.5f);
            for (int z = -26; z < -5 && inventory.Free > 0; z++)
            for (int x = -6; x <= 6; x++)
            {
                var candidate = new Vector3(x + .5f, 1.5f, z + .5f);
                if (field.MaterialAt(candidate) != GroundKind.Soil) continue;
                var result = inventory.Dig(game.Terrain, candidate, .46f, out _);
                if (result == DigResult.Removed) deposit = candidate;
                if (inventory.Used == balance.bagCapacity) break;
            }
            Assert.That(inventory.Used, Is.EqualTo(balance.bagCapacity));
            double before = field.Remaining.Total;
            Assert.That(inventory.Dig(game.Terrain, deposit, 1.6f, out var blocked),
                Is.EqualTo(DigResult.BagFull));
            Assert.That(blocked.Total, Is.Zero);
            Assert.That(field.Remaining.Total, Is.EqualTo(before));
            Assert.That(inventory.Sell(), Is.EqualTo(balance.bagCapacity * balance.ground[0].price));
            Assert.That(inventory.Used, Is.Zero);
            Assert.That(inventory.Money, Is.EqualTo(inventory.Earned));
        }
    }
}
