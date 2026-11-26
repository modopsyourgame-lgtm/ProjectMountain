using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectMountain.Tests
{
    public sealed class RelicWorldTests
    {
        [UnityTest]
        public IEnumerator DigRevealsAndCollectsRelicWithoutUsingBagCapacity()
        {
            yield return SceneManager.LoadSceneAsync("ProjectMountain");
            yield return null;
            var game = Object.FindFirstObjectByType<MountainGame>();
            Assert.That(game.Relics.Relics.All(relic => !relic.IsExposed && !relic.Collider.gameObject.activeInHierarchy), Is.True);
            var first = game.Relics.Relics[0];
            Assert.That(game.Relics.Collect(first.Collider, game.Inventory.Modifiers), Is.False);
            for (int i = 0; i < 2; i++)
                game.Terrain.Dig(first.Position, 1.6f, ToolKind.Drill, double.PositiveInfinity, out _);
            Assert.That(first.IsExposed, Is.True);
            Assert.That(game.Relics.NearestDistance(first.Position), Is.Zero);
            Assert.That(game.Relics.Collect(first.Collider, game.Inventory.Modifiers), Is.True);
            Assert.That(game.Relics.Collect(first.Collider, game.Inventory.Modifiers), Is.False);
            Assert.That(game.Relics.NearestDistance(first.Position), Is.GreaterThanOrEqualTo(5));
            Assert.That(game.Inventory.Used, Is.Zero);
            Assert.That(game.Inventory.Modifiers.FoundCount, Is.EqualTo(1));
        }
    }
}
