using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectMountain.Tests
{
    public sealed class WoodcuttingTests
    {
        [UnityTest]
        public IEnumerator AxeAndUndercutYieldGroundedLogsAndRespectBagSpace()
        {
            yield return SceneManager.LoadSceneAsync("ProjectMountain");
            yield return null;
            var game = Object.FindFirstObjectByType<MountainGame>();
            var balance = game.Balance;
            var forest = game.Forest;
            var trees = forest.Trees.ToArray();
            Assert.That(trees.Length, Is.EqualTo(120));
            for (int i = 0; i < balance.trees.Length; i++)
                Assert.That(trees.Count(t => (int)t.Kind == i), Is.EqualTo(balance.trees[i].count));
            Assert.That(trees.Where(t => t.Kind == TreeKind.OldGrowth).Min(t => t.Transform.position.y), Is.GreaterThan(20));
            for (int i = 0; i < trees.Length; i++)
            for (int j = i + 1; j < trees.Length; j++)
                Assert.That(Vector3.ProjectOnPlane(trees[i].Transform.position - trees[j].Transform.position, Vector3.up).magnitude, Is.GreaterThanOrEqualTo(3));

            var pine = trees.First(t => t.Kind == TreeKind.Pine);
            var trunk = pine.Transform.GetComponent<Collider>();
            var definition = balance.trees[(int)pine.Kind];
            for (int i = 1; i < definition.chops; i++)
            {
                Assert.That(forest.Chop(trunk), Is.True);
                Assert.That(forest.StandingCount, Is.EqualTo(120));
            }
            Assert.That(forest.Chop(trunk), Is.True);
            Assert.That(forest.StandingCount, Is.EqualTo(119));
            forest.Tick(balance.treeFallSeconds * .5f);
            Assert.That(forest.LogCount, Is.Zero);
            forest.Tick(balance.treeFallSeconds * .5f);
            Assert.That(forest.LogCount, Is.EqualTo(definition.logs));
            for (int i = 0; i < 30; i++) forest.Tick(.05f);
            foreach (var log in forest.Logs)
            {
                Assert.That(game.Terrain.FindSupport(log.Position + Vector3.up, out var support), Is.True);
                Assert.That(log.Position.y, Is.EqualTo(support.point.y + balance.logDiameter * .5f).Within(.04));
            }

            for (int i = 0; i < 4; i++) Assert.That(game.Inventory.TryStoreLog(TreeKind.Oak), Is.True);
            var pickup = forest.Logs.First();
            Assert.That(forest.PickUp(pickup.Collider, game.Inventory), Is.False);
            Assert.That(forest.LogCount, Is.EqualTo(definition.logs));
            Assert.That(game.Inventory.Sell(), Is.EqualTo(4 * balance.trees[(int)TreeKind.Oak].price));
            Assert.That(forest.PickUp(pickup.Collider, game.Inventory), Is.True);
            Assert.That(game.Inventory.Used, Is.EqualTo(.5));

            var oak = trees.First(t => t.Kind == TreeKind.Oak && t.Transform.position.y > 3);
            Vector3 dig = oak.Transform.position - Vector3.up * .45f;
            for (int i = 0; i < 2; i++) game.Terrain.Dig(dig, 1.6f, ToolKind.Drill, double.PositiveInfinity, out _);
            Assert.That(forest.TryGetTree(oak.Transform.GetComponent<Collider>(), out _), Is.False);
            forest.Tick(balance.treeFallSeconds);
            Assert.That(forest.LogCount, Is.GreaterThanOrEqualTo(definition.logs - 1 + balance.trees[(int)TreeKind.Oak].logs));
        }
    }
}
