using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectMountain.Tests
{
    public sealed class EndingTests
    {
        [UnityTest]
        public IEnumerator CheatPatchCanBeExcavatedAndRestartClearsProgress()
        {
            yield return SceneManager.LoadSceneAsync("ProjectMountain");
            yield return null;
            var game = Object.FindFirstObjectByType<MountainGame>();
            var field = game.Terrain.Field;
            Vector3[] originalRelics = game.Relics.Relics.Select(r => r.Position).ToArray();
            bool enabled = game.Balance.debugCheats;
            game.Balance.debugCheats = false;
            Assert.That(game.UseCheat(DebugCheat.Money), Is.False);
            game.Balance.debugCheats = enabled;
            Assert.That(game.UseCheat(DebugCheat.Money), Is.True);
            Assert.That(game.Inventory.Money, Is.EqualTo(10000));
            Assert.That(game.UseCheat(DebugCheat.AllItems), Is.True);
            Assert.That(game.Inventory.Owns(ShopItem.SoilDetector), Is.True);
            Assert.That(game.Inventory.Select(ToolKind.Drill), Is.True);
            Assert.That(game.Inventory.Capacity, Is.EqualTo(8));
            Assert.That(game.UseCheat(DebugCheat.RelicPositions), Is.True);
            Assert.That(game.GetComponentsInChildren<Transform>(true).Count(t => t.name == "DebugRelicMarker"), Is.EqualTo(5));
            Assert.That(game.UseCheat(DebugCheat.ClearMountain), Is.True);
            Assert.That(field.RemainingPercent, Is.EqualTo(1).Within(.001));
            Assert.That(game.Forest.TreeCount, Is.Zero);
            Assert.That(game.Forest.LogCount, Is.Zero);
            Assert.That(game.Relics.Relics.Count(r => !r.IsCollected), Is.EqualTo(5));
            CollectionAssert.AreEqual(originalRelics, game.Relics.Relics.Select(r => r.Position));

            // Clean the patch using the same surface ray and atomic dig-and-bag path as play.
            game.Inventory.Modifiers.Collect(RelicKind.Pouch);
            for (int pass = 0; pass < 12 && field.Remaining.Total >= game.Balance.endingVolume; pass++)
            {
                double before = field.Remaining.Total;
                for (float x = -20; x <= 20; x += .5f)
                for (float z = -44; z <= -13; z += .5f)
                {
                    if (!game.Terrain.FindSupport(new Vector3(x, 12, z), out var hit) || !game.Terrain.Owns(hit.collider)) continue;
                    Assert.That(hit.point.y, Is.LessThan(game.Balance.interactionRange + game.Balance.eyeHeight));
                    if (game.TryDigAt(hit, out _) == DigResult.BagFull)
                    {
                        game.Inventory.Sell();
                        game.TryDigAt(hit, out _);
                    }
                }
                if (field.Remaining.Total == before) break;
            }
            Assert.That(field.Remaining.Total, Is.LessThan(game.Balance.endingVolume), "Unreachable terrain in the F7 patch.");
            yield return null;
            Assert.That(game.Ended, Is.True);
            Assert.That(game.UseCheat(DebugCheat.Money), Is.False);
            Assert.That(GameObject.Find("EndingWindow").activeInHierarchy, Is.True);

            game.Restart();
            for (int frames = 0; frames < 120 && game != null; frames++) yield return null;
            Assert.That(game == null, Is.True);
            yield return null;
            var fresh = Object.FindFirstObjectByType<MountainGame>();
            Assert.That(fresh.Ended, Is.False);
            Assert.That(fresh.Inventory.Money, Is.Zero);
            Assert.That(fresh.Inventory.Modifiers.FoundCount, Is.Zero);
            Assert.That(fresh.Forest.StandingCount, Is.EqualTo(120));
            Assert.That(fresh.Terrain.Field.RemainingPercent, Is.EqualTo(100));
        }
    }
}
