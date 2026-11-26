using System;
using UnityEngine;

namespace ProjectMountain
{
    public static class RelicPlacement
    {
        public static Vector3[] Generate(MountainField field, GameBalance balance, int seed)
        {
            var random = new System.Random(seed);
            var positions = new Vector3[balance.relics.Length];
            float spacingSquared = balance.relicSpacing * balance.relicSpacing;
            for (int relic = 0; relic < positions.Length; relic++)
            {
                RelicRarity rarity = balance.relics[relic].rarity;
                float min = rarity switch
                {
                    RelicRarity.Common => balance.commonInnerBoundary,
                    RelicRarity.Rare => balance.legendaryOuterBoundary,
                    _ => 0
                };
                float max = rarity switch
                {
                    RelicRarity.Common => 1,
                    RelicRarity.Rare => balance.commonInnerBoundary,
                    _ => balance.legendaryOuterBoundary
                };

                bool placed = false;
                for (int attempt = 0; attempt < balance.relicPlacementAttempts; attempt++)
                {
                    float y = Mathf.Lerp(balance.relicBurialClearance, balance.height - balance.relicBurialClearance, (float)random.NextDouble());
                    float localRadius = balance.radius * (1 - y / balance.height);
                    float radial = Mathf.Lerp(min, max, (float)random.NextDouble()) * localRadius;
                    float angle = (float)random.NextDouble() * Mathf.PI * 2;
                    Vector3 p = new(Mathf.Cos(angle) * radial, y, Mathf.Sin(angle) * radial);
                    bool close = false;
                    for (int previous = 0; previous < relic && !close; previous++)
                        close = (p - positions[previous]).sqrMagnitude < spacingSquared;
                    if (close || !Buried(field, p, balance.relicBurialClearance))
                        continue;
                    positions[relic] = p;
                    placed = true;
                    break;
                }
                if (!placed) throw new InvalidOperationException($"Unable to place {balance.relics[relic].label} inside the mountain. Check GameBalance.");
            }
            return positions;
        }

        public static bool Buried(MountainField field, Vector3 position, float radius)
        {
            if (!field.IsSolid(position)) return false;
            for (int z = -1; z <= 1; z++)
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                var direction = new Vector3(x, y, z);
                if (!field.IsSolid(position + direction.normalized * radius)) return false;
            }
            return true;
        }
    }
}
