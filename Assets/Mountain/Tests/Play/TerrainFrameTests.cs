using System.Collections;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectMountain.Tests
{
    public sealed class TerrainFrameTests
    {
        [UnityTest]
        public IEnumerator DrillRebuildsSurfaceAndCollider()
        {
            yield return SceneManager.LoadSceneAsync("ProjectMountain");
            yield return null;
            var terrain = Object.FindFirstObjectByType<MountainTerrain>();
            Assert.That(terrain.MeshCount, Is.GreaterThan(3));
            var ray = new Ray(new Vector3(0, 2, -55), Vector3.forward);
            Assert.That(Physics.Raycast(ray, out var before, 35), Is.True);
            Assert.That(terrain.Owns(before.collider), Is.True);
            var timer = Stopwatch.StartNew();
            var result = terrain.Dig(before.point, terrain.Balance.tools[(int)ToolKind.Drill].radius,
                ToolKind.Drill, double.PositiveInfinity, out var removed);
            double digMs = timer.Elapsed.TotalMilliseconds;
            yield return null;
            TestContext.WriteLine($"Drill: {digMs:F2} ms CPU, {Time.unscaledDeltaTime * 1000:F2} ms frame");
            Assert.That(result, Is.EqualTo(DigResult.Removed));
            Assert.That(removed.Total, Is.GreaterThan(0));
            Assert.That(Physics.Raycast(ray, out var after, 35), Is.True);
            Assert.That(after.distance, Is.GreaterThan(before.distance + .2f));
        }
    }
}
