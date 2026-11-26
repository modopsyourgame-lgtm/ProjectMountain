using System;
using System.Collections.Generic;
using UnityEngine;
using Vector3 = UnityEngine.Vector3;

namespace ProjectMountain
{
    public sealed class MountainField
    {
        public const float CellSize = 1f;

        // Each one-meter material cell carries eight density samples. Half a sample is
        // the smallest volume unit so the drill can remove exactly half in granite.
        internal const int SamplesPerCell = 2;
        internal const float SampleSpacing = CellSize / SamplesPerCell;
        private const double UnitVolume = SampleSpacing * SampleSpacing * SampleSpacing / 2;

        private struct Cell
        {
            public byte original, solid, half;
            public GroundKind kind;
        }

        private readonly struct Edit
        {
            public readonly Vector3Int cell;
            public readonly byte solid, half;
            public Edit(Vector3Int cell, byte solid, byte half)
            {
                this.cell = cell;
                this.solid = solid;
                this.half = half;
            }
        }

        private readonly Cell[] cells;
        private readonly float[] heights;
        private readonly int[] chunkUnits;
        private readonly List<Edit> edits = new();
        private readonly GameBalance balance;
        private GroundVolume remaining;

        public Vector3Int Size { get; }
        public Vector3Int ChunkCount { get; }
        public Vector3 Origin { get; }
        public int ChunkCells { get; }
        public GroundVolume Initial { get; }
        public GroundVolume Remaining => remaining;
        public double RemainingPercent => Initial.Total == 0 ? 0 : 100 * remaining.Total / Initial.Total;
        public HashSet<Vector3Int> DirtyChunks { get; } = new();

        public MountainField(GameBalance balance)
        {
            this.balance = balance;
            ChunkCells = balance.chunkCells;
            int width = balance.radius * 2 + 2;
            Size = new Vector3Int(width, Mathf.CeilToInt(balance.height * (1 + balance.noiseAmplitude)) + 1, width);
            Origin = new Vector3(-balance.radius - 1, 0, -balance.radius - 1);
            ChunkCount = new Vector3Int(
                (Size.x + ChunkCells - 1) / ChunkCells,
                (Size.y + ChunkCells - 1) / ChunkCells,
                (Size.z + ChunkCells - 1) / ChunkCells);
            cells = new Cell[Size.x * Size.y * Size.z];
            int fineWidth = Size.x * SamplesPerCell;
            heights = new float[fineWidth * fineWidth];
            chunkUnits = new int[ChunkCount.x * ChunkCount.y * ChunkCount.z];

            for (int z = 0; z < fineWidth; z++)
            for (int x = 0; x < fineWidth; x++)
            {
                Vector3 p = SamplePosition(new Vector3Int(x, 0, z));
                heights[x + fineWidth * z] = SurfaceHeight(p.x, p.z);
            }

            var candidates = new List<Vector3Int>();
            for (int z = 0; z < Size.z; z++)
            for (int x = 0; x < Size.x; x++)
            for (int y = 0; y < Size.y; y++)
            {
                var p = new Vector3Int(x, y, z);
                int mask = 0;
                for (int bit = 0; bit < 8; bit++)
                {
                    Vector3Int sample = p * SamplesPerCell + BitOffset(bit);
                    if ((sample.y + .5f) * SampleSpacing <= heights[sample.x + fineWidth * sample.z])
                        mask |= 1 << bit;
                }
                if (mask == 0) break;
                cells[Index(p)].original = cells[Index(p)].solid = (byte)mask;
                candidates.Add(p);
                chunkUnits[ChunkIndex(ChunkOf(p))] += Units(mask, 0);
            }

            int initialUnits = 0;
            foreach (int count in chunkUnits) initialUnits += count;
            AssignMaterial(candidates, GroundKind.Granite, initialUnits, .15f);
            AssignMaterial(candidates, GroundKind.Rock, initialUnits, .48f);
            AssignMaterial(candidates, GroundKind.Gravel, initialUnits, .82f);
            foreach (Vector3Int p in candidates)
            {
                Cell c = cells[Index(p)];
                remaining.Add(c.kind, Units(c.solid, c.half) * UnitVolume);
            }
            Initial = remaining;
        }

        private void AssignMaterial(List<Vector3Int> candidates, GroundKind kind, int initialUnits, float radialCenter)
        {
            var scores = new List<(Vector3Int cell, float score)>(candidates.Count);
            foreach (Vector3Int p in candidates)
            {
                if (cells[Index(p)].kind != GroundKind.Soil) continue;
                Vector3 w = Origin + (Vector3)p + Vector3.one * .5f;
                float localRadius = Mathf.Max(1, balance.radius * (1 - w.y / balance.height));
                float radial = new Vector2(w.x, w.z).magnitude / localRadius;
                float seed = (balance.mountainSeed % 997) * .37f + (int)kind * 13.57f;
                Vector3 n = w * balance.depositNoiseFrequency;
                float noise = (Mathf.PerlinNoise(n.x + seed, n.y) + Mathf.PerlinNoise(n.z, n.y + seed)
                    + Mathf.PerlinNoise(n.x, n.z + seed)) / 3;
                float score = noise - .42f * Mathf.Abs(radial - radialCenter);
                scores.Add((p, score));
            }
            scores.Sort((a, b) =>
            {
                int order = b.score.CompareTo(a.score);
                return order != 0 ? order : Index(a.cell).CompareTo(Index(b.cell));
            });

            int budget = Mathf.RoundToInt(initialUnits * balance.ground[(int)kind].share);
            foreach (var candidate in scores)
            {
                if (budget <= 0) break;
                ref Cell c = ref cells[Index(candidate.cell)];
                c.kind = kind;
                budget -= Units(c.solid, 0);
            }
        }

        public float SurfaceHeight(float x, float z)
        {
            float radial = new Vector2(x, z).magnitude / balance.radius;
            if (radial >= 1) return 0;
            float seed = (balance.mountainSeed % 997) * .37f;
            float n = Mathf.Clamp01(Mathf.PerlinNoise(x * balance.mountainNoiseFrequency + seed,
                z * balance.mountainNoiseFrequency + seed)) * 2 - 1;
            return Mathf.Max(0, balance.height * (1 - radial +
                n * balance.noiseAmplitude * Mathf.Min(1, (1 - radial) * 4)));
        }

        public double ChunkVolume(Vector3Int chunk) =>
            InBounds(chunk, ChunkCount) ? chunkUnits[ChunkIndex(chunk)] * UnitVolume : 0;

        public Vector3 ChunkAnchor(Vector3Int chunk)
        {
            Vector3Int first = chunk * ChunkCells;
            Vector3Int last = Vector3Int.Min(Size, first + Vector3Int.one * ChunkCells);
            Vector3 sum = Vector3.zero;
            int count = 0;
            for (int z = first.z; z < last.z; z++)
            for (int y = first.y; y < last.y; y++)
            for (int x = first.x; x < last.x; x++)
            {
                var p = new Vector3Int(x, y, z);
                if (cells[Index(p)].solid == 0) continue;
                sum += (Vector3)p + Vector3.one * .5f;
                count++;
            }
            return count > 0 ? Origin + sum / count : Origin + (Vector3)first;
        }

        public bool IsSolid(Vector3 point) => DensityAt(Vector3Int.FloorToInt((point - Origin) / SampleSpacing)) > 0;

        public GroundKind? MaterialAt(Vector3 point)
        {
            Vector3Int p = Vector3Int.FloorToInt((point - Origin) / SampleSpacing);
            return DensityAt(p) > 0 ? SampleKind(p) : null;
        }

        public bool CanDig(GroundKind kind, ToolKind tool) =>
            tool != ToolKind.Axe && tool >= balance.ground[(int)kind].minimumTool;

        public DigResult Dig(Vector3 center, float radius, ToolKind tool, double bagSpace, out GroundVolume removed)
        {
            removed = default;
            if (radius <= 0 || tool == ToolKind.Axe) return DigResult.Empty;
            Vector3 relative = center - Origin;
            Vector3Int boundsMin = Vector3Int.Max(Vector3Int.zero, Vector3Int.FloorToInt(relative - Vector3.one * radius));
            Vector3Int boundsMax = Vector3Int.Min(Size - Vector3Int.one, Vector3Int.FloorToInt(relative + Vector3.one * radius));
            float radiusSquared = radius * radius;
            bool blocked = false;
            edits.Clear();
            for (int z = boundsMin.z; z <= boundsMax.z; z++)
            for (int y = boundsMin.y; y <= boundsMax.y; y++)
            for (int x = boundsMin.x; x <= boundsMax.x; x++)
            {
                var p = new Vector3Int(x, y, z);
                Cell c = cells[Index(p)];
                if (c.solid == 0) continue;
                int hit = 0;
                for (int bit = 0; bit < 8; bit++)
                {
                    if ((c.original & (1 << bit)) == 0) continue;
                    Vector3 position = SamplePosition(p * SamplesPerCell + BitOffset(bit));
                    if ((position - center).sqrMagnitude <= radiusSquared) hit |= 1 << bit;
                }
                if ((hit & c.solid) == 0) continue;
                if (!CanDig(c.kind, tool))
                {
                    blocked = true;
                    continue;
                }

                int allowance = Mathf.RoundToInt(Units(hit, 0) * balance.ground[(int)c.kind].digMultiplier);
                int solid = c.solid;
                int half = c.half;
                int units = 0;
                for (int bits = hit & solid; bits != 0 && allowance > 0; bits &= bits - 1)
                {
                    int bit = bits & -bits;
                    int amount = Math.Min(allowance, (half & bit) != 0 ? 1 : 2);
                    if (amount == 1 && (half & bit) == 0)
                        half |= bit;
                    else
                    {
                        solid &= ~bit;
                        half &= ~bit;
                    }
                    units += amount;
                    allowance -= amount;
                }
                if (units == 0) continue;
                edits.Add(new Edit(p, (byte)solid, (byte)half));
                removed.Add(c.kind, units * UnitVolume);
            }

            if (removed.Total == 0) return blocked ? DigResult.ToolRequired : DigResult.Empty;
            if (removed.Total > bagSpace)
            {
                removed = default;
                return DigResult.BagFull;
            }
            foreach (Edit edit in edits) Apply(edit);
            return DigResult.Removed;
        }

        internal void KeepDebugPatch(float fraction)
        {
            int budget = (int)Math.Round(remaining.Total * fraction / UnitVolume);
            var active = new List<(Vector3Int cell, float score)>();
            var anchor = new Vector3(0, 0, -balance.radius * balance.debugPatchDepth);
            for (int z = 0; z < Size.z; z++)
            for (int y = 0; y < Size.y; y++)
            for (int x = 0; x < Size.x; x++)
            {
                var cell = new Vector3Int(x, y, z);
                if (cells[Index(cell)].solid == 0) continue;
                Vector3 delta = Origin + (Vector3)cell + Vector3.one * .5f - anchor;
                delta.y *= 2;
                active.Add((cell, delta.sqrMagnitude));
            }

            active.Sort((a, b) =>
            {
                int order = a.score.CompareTo(b.score);
                return order != 0 ? order : Index(a.cell).CompareTo(Index(b.cell));
            });

            foreach (var part in active)
            {
                Cell cell = cells[Index(part.cell)];
                int units = Units(cell.solid, cell.half);
                if (units <= budget)
                {
                    budget -= units;
                    continue;
                }

                int solid = 0, half = 0;
                for (int bits = cell.solid; bits != 0 && budget > 0; bits &= bits - 1)
                {
                    int bit = bits & -bits;
                    int count = Math.Min(budget, (cell.half & bit) != 0 ? 1 : 2);
                    solid |= bit;
                    if (count == 1) half |= bit;
                    budget -= count;
                }
                Apply(new Edit(part.cell, (byte)solid, (byte)half));
            }
        }

        private void Apply(Edit edit)
        {
            ref Cell c = ref cells[Index(edit.cell)];
            int removedUnits = Units(c.solid, c.half) - Units(edit.solid, edit.half);
            remaining.Add(c.kind, -removedUnits * UnitVolume);
            chunkUnits[ChunkIndex(ChunkOf(edit.cell))] -= removedUnits;
            int changed = c.solid ^ edit.solid | c.half ^ edit.half;
            for (; changed != 0; changed &= changed - 1)
                MarkSampleDirty(edit.cell * SamplesPerCell + BitOffset(LowestBit(changed)));
            c.solid = edit.solid;
            c.half = edit.half;
        }

        private void MarkSampleDirty(Vector3Int p)
        {
            int width = ChunkCells * SamplesPerCell;
            Vector3Int last = ChunkCount - Vector3Int.one;
            Vector3Int min = Vector3Int.Max(Vector3Int.zero, Divide(p - Vector3Int.one, width));
            Vector3Int max = Vector3Int.Min(last, Divide(p + Vector3Int.one, width));
            for (int z = min.z; z <= max.z; z++)
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
                DirtyChunks.Add(new Vector3Int(x, y, z));
        }

        internal Vector3 SamplePosition(Vector3Int p) => Origin + ((Vector3)p + Vector3.one * .5f) * SampleSpacing;

        internal float DensityAt(Vector3Int p)
        {
            if (p.x < 0 || p.y < 0 || p.z < 0 || p.x >= Size.x * 2 || p.y >= Size.y * 2 || p.z >= Size.z * 2)
                return -SampleSpacing * .5f;
            Cell c = cells[Index(Divide(p, SamplesPerCell))];
            int bit = 1 << ((p.x & 1) | ((p.y & 1) << 1) | ((p.z & 1) << 2));
            if ((c.half & bit) != 0) return SampleSpacing * .125f;
            if ((c.original & bit) != 0 && (c.solid & bit) == 0) return -SampleSpacing * .5f;
            float original = heights[p.x + Size.x * SamplesPerCell * p.z] - (p.y + .5f) * SampleSpacing;
            if (p.y == 0 && (c.solid & bit) != 0) return SampleSpacing * .5f;
            return (c.solid & bit) != 0
                ? Mathf.Clamp(original, .001f, SampleSpacing)
                : Mathf.Clamp(original, -SampleSpacing, -.001f);
        }

        internal GroundKind SampleKind(Vector3Int p) => cells[Index(Divide(p, SamplesPerCell))].kind;

        internal Color32 SurfaceColor(GroundKind kind, Vector3 p)
        {
            float depth = (SurfaceHeight(p.x, p.z) - p.y) / Mathf.Sqrt(1 + Mathf.Pow((float)balance.height / balance.radius, 2));
            return kind == GroundKind.Soil && depth <= balance.grassDepth
                ? balance.grassTint
                : balance.ground[(int)kind].tint;
        }

        private static Vector3Int BitOffset(int bit) => new(bit & 1, (bit >> 1) & 1, (bit >> 2) & 1);
        private static Vector3Int Divide(Vector3Int p, int divisor) => new(p.x / divisor, p.y / divisor, p.z / divisor);
        private static int LowestBit(int bits)
        {
            int bit = 0;
            while ((bits & (1 << bit)) == 0) bit++;
            return bit;
        }

        private static int PopCount(int bits)
        {
            bits -= (bits >> 1) & 0x55;
            bits = (bits & 0x33) + ((bits >> 2) & 0x33);
            return (bits + (bits >> 4)) & 0x0f;
        }

        private static int Units(int solid, int half) => 2 * PopCount(solid) - PopCount(half);
        private int Index(Vector3Int p) => p.x + Size.x * (p.y + Size.y * p.z);
        private int ChunkIndex(Vector3Int p) => p.x + ChunkCount.x * (p.y + ChunkCount.y * p.z);
        private Vector3Int ChunkOf(Vector3Int p) => Divide(p, ChunkCells);
        private static bool InBounds(Vector3Int p, Vector3Int size) =>
            p.x >= 0 && p.y >= 0 && p.z >= 0 && p.x < size.x && p.y < size.y && p.z < size.z;
    }
}
