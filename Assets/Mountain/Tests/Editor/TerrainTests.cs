using System;
using NUnit.Framework;
using UnityEngine;

namespace ProjectMountain.Tests
{
    public sealed class TerrainTests
    {
        private GameBalance balance;

        [SetUp] public void SetUp() => balance = ScriptableObject.CreateInstance<GameBalance>();
        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(balance);

        [Test]
        public void ConeVolumeAndMaterialShares()
        {
            var field = new MountainField(balance);
            double ideal = Math.PI * balance.radius * balance.radius * balance.height / 3;
            Assert.That(field.Initial.Total / ideal, Is.InRange(.85, 1.15));
            foreach (GroundKind kind in Enum.GetValues(typeof(GroundKind)))
                Assert.That(field.Initial[kind] / field.Initial.Total, Is.EqualTo(balance.ground[(int)kind].share).Within(.03));
            TestContext.WriteLine($"Initial {field.Initial.Total:F3} m³; soil {field.Initial.Soil / field.Initial.Total:P2}; gravel {field.Initial.Gravel / field.Initial.Total:P2}; rock {field.Initial.Rock / field.Initial.Total:P2}; granite {field.Initial.Granite / field.Initial.Total:P2}");
        }

        [Test]
        public void SameBrushIsIdempotentAndCountsMatchExactly()
        {
            var field = Uniform(GroundKind.Soil);
            var point = new Vector3(0, 0, 0);
            Assert.That(field.Dig(point, 1.6f, ToolKind.Drill, double.PositiveInfinity, out var first), Is.EqualTo(DigResult.Removed));
            Assert.That(first.Soil, Is.GreaterThan(0));
            Assert.That(field.Dig(point, 1.6f, ToolKind.Drill, double.PositiveInfinity, out var second), Is.EqualTo(DigResult.Empty));
            Assert.That(second.Total, Is.Zero);
            Assert.That(field.Initial.Total - field.Remaining.Total, Is.EqualTo(first.Total));
            Assert.That(100 - field.RemainingPercent, Is.EqualTo(100 * first.Total / field.Initial.Total).Within(1e-10));
            Assert.That(field.MaterialAt(Vector3.down), Is.Null);
            Assert.That(first.Soil, Is.EqualTo(9.5).Within(1.0));
        }

        [Test]
        public void HardMaterialIsPreservedAndGraniteRemovesHalf()
        {
            var rock = Uniform(GroundKind.Rock);
            var granite = Uniform(GroundKind.Granite);
            var point = new Vector3(.25f, 12.25f, .25f);
            Assert.That(rock.Dig(point, 1.6f, ToolKind.Trowel, 100, out var blocked), Is.EqualTo(DigResult.ToolRequired));
            Assert.That(blocked.Total, Is.Zero);
            Assert.That(rock.Remaining.Rock, Is.EqualTo(rock.Initial.Rock));
            rock.Dig(point, 1.6f, ToolKind.Drill, 100, out var rockDig);
            granite.Dig(point, 1.6f, ToolKind.Drill, 100, out var graniteDig);
            Assert.That(graniteDig.Granite, Is.EqualTo(rockDig.Rock / 2));
            granite.Dig(point, 1.6f, ToolKind.Drill, 100, out var finish);
            Assert.That(finish.Granite, Is.EqualTo(graniteDig.Granite));
        }

        private MountainField Uniform(GroundKind kind)
        {
            foreach (GroundKind entry in Enum.GetValues(typeof(GroundKind)))
                balance.ground[(int)entry].share = kind == entry ? 1 : 0;
            return new MountainField(balance);
        }
    }
}
