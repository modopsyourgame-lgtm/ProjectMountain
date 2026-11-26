using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjectMountain
{
    public sealed class RelicWorld : IDisposable
    {
        public sealed class Relic
        {
            public RelicKind Kind { get; internal set; }
            public Vector3 Position { get; internal set; }
            public Collider Collider { get; internal set; }
            public bool IsExposed { get; internal set; }
            public bool IsCollected { get; internal set; }
        }

        private readonly MountainTerrain terrain;
        private readonly Material[] materials;
        private readonly Relic[] relics;

        public int Seed { get; }
        public IReadOnlyList<Relic> Relics => relics;

        public RelicWorld(Transform owner, MountainTerrain terrain, Shader shader, int seed)
        {
            this.terrain = terrain;
            Seed = seed;
            GameBalance balance = terrain.Balance;
            Vector3[] positions = RelicPlacement.Generate(terrain.Field, balance, seed);
            materials = new Material[balance.rarityTints.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                Color tint = balance.rarityTints[i];
                var material = new Material(shader) { name = balance.rarityNames[i], color = tint };
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", tint * balance.relicEmission);
                materials[i] = material;
            }

            relics = new Relic[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                GameBalance.Relic definition = balance.relics[i];
                var obj = WorldMeshes.Primitive(definition.label, PrimitiveType.Sphere, owner, materials[(int)definition.rarity]);
                obj.transform.position = positions[i];
                obj.transform.localScale = Vector3.one * balance.relicDiameter;
                obj.SetActive(false);
                relics[i] = new Relic { Kind = (RelicKind)i, Position = positions[i], Collider = obj.GetComponent<Collider>() };
            }
            terrain.Excavated += CheckNearby;
        }

        public bool TryGet(Collider collider, out Relic relic)
        {
            foreach (Relic candidate in relics)
            {
                if (candidate.Collider != collider || !candidate.IsExposed || candidate.IsCollected) continue;
                relic = candidate;
                return true;
            }
            relic = null;
            return false;
        }

        public bool Collect(Collider collider, StatModifiers modifiers)
        {
            if (!TryGet(collider, out var relic) || !modifiers.Collect(relic.Kind)) return false;
            relic.IsCollected = true;
            relic.Collider.gameObject.SetActive(false);
            return true;
        }

        public float NearestDistance(Vector3 origin)
        {
            float squared = float.PositiveInfinity;
            foreach (Relic relic in relics)
                if (!relic.IsCollected) squared = Mathf.Min(squared, (relic.Position - origin).sqrMagnitude);
            return Mathf.Sqrt(squared);
        }

        private void CheckNearby(Vector3 point, float radius)
        {
            float reach = radius + terrain.Balance.relicDiameter * .5f + MountainField.SampleSpacing;
            foreach (Relic relic in relics)
                if ((relic.Position - point).sqrMagnitude <= reach * reach) Refresh(relic);
        }

        public void RefreshExposure()
        {
            foreach (Relic relic in relics) Refresh(relic);
        }

        private void Refresh(Relic relic)
        {
            if (relic.IsCollected || relic.IsExposed) return;
            if (RelicPlacement.Buried(terrain.Field, relic.Position, terrain.Balance.relicDiameter * .5f)) return;
            relic.IsExposed = true;
            relic.Collider.gameObject.SetActive(true);
        }

        public void Dispose()
        {
            if (terrain != null) terrain.Excavated -= CheckNearby;
            foreach (var material in materials) Object.Destroy(material);
        }
    }
}
