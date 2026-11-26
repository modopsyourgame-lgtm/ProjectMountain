using System.Collections;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace ProjectMountain.Tests
{
    public sealed class DrillPerformanceTests
    {
        [UnityTest]
        public IEnumerator DrillCadenceForTenSeconds()
        {
            yield return SceneManager.LoadSceneAsync("ProjectMountain");
            yield return null;
            var game = Object.FindFirstObjectByType<MountainGame>();
            var terrain = game.Terrain;
            var drill = game.Balance.tools[(int)ToolKind.Drill];
            var view = terrain.View;
            RenderTexture target = null;
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                target = new RenderTexture(1280, 720, 24);
                view.targetTexture = target;
            }
            for (int i = 0; i < 5; i++) yield return null;
            var elapsed = Stopwatch.StartNew();
            double nextStroke = 0;
            int frames = 0, strokes = 0, changed = 0;
            double frameSamples = 0, maxFrame = 0, cpuSamples = 0, maxCpu = 0;
            while (elapsed.Elapsed.TotalSeconds < 10)
            {
                double now = elapsed.Elapsed.TotalSeconds;
                if (now >= nextStroke)
                {
                    nextStroke += drill.interval;
                    int sample = strokes++;
                    float x = -26f + sample % 21 * 2.5f;
                    float z = -25f + sample / 21 * 2.75f;
                    if (terrain.FindSupport(new Vector3(x, 70, z), out var hit) && terrain.Owns(hit.collider))
                    {
                        long start = Stopwatch.GetTimestamp();
                        if (terrain.Dig(hit.point, drill.radius, ToolKind.Drill, double.PositiveInfinity, out _) == DigResult.Removed)
                        {
                            changed++;
                            double cpu = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
                            cpuSamples += cpu;
                            maxCpu = System.Math.Max(maxCpu, cpu);
                        }
                    }
                }
                yield return null;
                double ms = Time.unscaledDeltaTime * 1000;
                frameSamples += ms;
                maxFrame = System.Math.Max(maxFrame, ms);
                frames++;
            }

            if (target != null)
            {
                view.targetTexture = null;
                Object.Destroy(target);
            }
            Assert.That(strokes, Is.GreaterThanOrEqualTo(95));
            Assert.That(changed, Is.GreaterThanOrEqualTo(90));
            TestContext.WriteLine($"Drill 10s ({SystemInfo.graphicsDeviceType}): {strokes} scheduled, {changed} changed; {frames} frames; frame average {frameSamples / frames:F2} ms, max {maxFrame:F2} ms; dig CPU average {cpuSamples / changed:F2} ms, max {maxCpu:F2} ms.");
        }
    }
}
