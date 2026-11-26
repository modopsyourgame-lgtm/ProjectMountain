using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjectMountain
{
    public static class RelicSignal
    {
        public static float? Strength(float distance, float range) =>
            range > 0 && distance <= range ? 1 - Mathf.Clamp01(distance / range) : null;

        public static float Interval(float strength, float slow, float fast) => Mathf.Lerp(slow, fast, strength);
    }

    internal sealed class Prospecting : IDisposable
    {
        private sealed class ChunkMarker
        {
            public TextMeshProUGUI label;
            public Vector3 position;
        }

        private readonly MountainTerrain terrain;
        private readonly Woodcutting forest;
        private readonly PrototypeHud hud;
        private readonly GameBalance balance;
        private readonly AudioSource source;
        private readonly AudioClip beep;
        private readonly Dictionary<Vector3Int, ChunkMarker> chunks = new();
        private readonly Dictionary<Transform, TextMeshProUGUI> resources = new();
        private readonly HashSet<Transform> current = new();
        private readonly List<Transform> expired = new();
        private readonly Color oreTint = new Color32(253, 218, 157, 255);
        private readonly Color woodTint = new Color32(194, 237, 152, 255);
        private bool soilActive;
        private TextMeshProUGUI[] debugRelicMarkers;
        private int revision = -1;
        private float lastBeep = float.NegativeInfinity;

        public Prospecting(GameObject owner, MountainTerrain terrain, Woodcutting forest, PrototypeHud hud)
        {
            this.terrain = terrain;
            this.forest = forest;
            this.hud = hud;
            balance = terrain.Balance;
            source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = balance.beepVolume;
            source.spatialBlend = 0;
            int size = Mathf.RoundToInt(balance.beepSampleRate * balance.beepToneSeconds);
            var samples = new float[size];
            for (int i = 0; i < size; i++)
            {
                float wave = Mathf.Sin(2 * Mathf.PI * balance.beepFrequency * i / balance.beepSampleRate);
                float envelope = Mathf.Sin(Mathf.PI * i / (size - 1));
                samples[i] = wave * envelope;
            }
            beep = AudioClip.Create("Relic detector beep", size, 1, balance.beepSampleRate, false);
            beep.SetData(samples, 0);
        }

        public void ToggleSoil()
        {
            soilActive = !soilActive;
            if (soilActive) return;
            foreach (var marker in chunks.Values) marker.label.gameObject.SetActive(false);
            foreach (var label in resources.Values) label.gameObject.SetActive(false);
        }

        public void Update(bool ownsRelicDetector, float distance)
        {
            float? strength = ownsRelicDetector ? RelicSignal.Strength(distance, balance.relicDetectorRange) : null;
            hud.SetSignal(strength);
            if (!strength.HasValue)
                lastBeep = float.NegativeInfinity;
            else if (Time.time - lastBeep >= RelicSignal.Interval(strength.Value, balance.beepSlowSeconds, balance.beepFastSeconds))
            {
                source.PlayOneShot(beep);
                lastBeep = Time.time;
            }
            if (soilActive) UpdateSoil();
        }

        private void UpdateSoil()
        {
            if (revision != terrain.Revision)
            {
                revision = terrain.Revision;
                Vector3Int size = terrain.Field.ChunkCount;
                for (int z = 0; z < size.z; z++)
                for (int y = 0; y < size.y; y++)
                for (int x = 0; x < size.x; x++)
                {
                    var chunk = new Vector3Int(x, y, z);
                    double volume = terrain.Field.ChunkVolume(chunk);
                    if (volume <= 0)
                    {
                        if (chunks.Remove(chunk, out var empty)) Object.Destroy(empty.label.gameObject);
                        continue;
                    }
                    if (!chunks.TryGetValue(chunk, out ChunkMarker marker))
                    {
                        marker = new ChunkMarker { label = hud.CreateMarker("SoilMarker", "", oreTint) };
                        chunks.Add(chunk, marker);
                    }
                    marker.label.text = $"◆ {volume:0.00}m³";
                    marker.position = terrain.Field.ChunkAnchor(chunk);
                }
            }

            foreach (var marker in chunks.Values) Place(marker.label, marker.position);
            current.Clear();
            foreach (var tree in forest.Trees)
                MarkResource(tree.Transform, tree.Transform.position + Vector3.up, "나무");
            foreach (var log in forest.Logs)
                MarkResource(log.Collider.transform, log.Position, "통나무");
            expired.Clear();
            foreach (var target in resources.Keys)
                if (!current.Contains(target)) expired.Add(target);
            foreach (var target in expired)
            {
                Object.Destroy(resources[target].gameObject);
                resources.Remove(target);
            }
        }

        private void MarkResource(Transform target, Vector3 position, string text)
        {
            current.Add(target);
            if (!resources.TryGetValue(target, out var marker))
            {
                marker = hud.CreateMarker("WoodMarker", text, woodTint);
                resources.Add(target, marker);
            }
            Place(marker, position);
        }

        private void Place(TextMeshProUGUI label, Vector3 world)
        {
            Vector3 p = terrain.View.WorldToViewportPoint(world);
            bool visible = p.z > 0 && p.x >= .01f && p.x <= .99f && p.y >= .01f && p.y <= .99f;
            label.gameObject.SetActive(visible);
            if (!visible) return;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(p.x, p.y);
            rect.anchoredPosition = Vector2.zero;
        }

        public void ToggleRelicMarkers(IReadOnlyList<RelicWorld.Relic> relics)
        {
            if (debugRelicMarkers != null)
            {
                foreach (var marker in debugRelicMarkers)
                {
                    marker.gameObject.SetActive(false);
                    Object.Destroy(marker.gameObject);
                }
                debugRelicMarkers = null;
                return;
            }

            debugRelicMarkers = new TextMeshProUGUI[relics.Count];
            for (int i = 0; i < relics.Count; i++)
            {
                var definition = balance.relics[(int)relics[i].Kind];
                debugRelicMarkers[i] = hud.CreateMarker("DebugRelicMarker", definition.label, balance.rarityTints[(int)definition.rarity]);
            }
            UpdateRelicMarkers(relics);
        }

        public void UpdateRelicMarkers(IReadOnlyList<RelicWorld.Relic> relics)
        {
            if (debugRelicMarkers == null) return;
            for (int i = 0; i < debugRelicMarkers.Length; i++) Place(debugRelicMarkers[i], relics[i].Position);
        }

        public void Dispose() => Object.Destroy(beep);
    }
}
