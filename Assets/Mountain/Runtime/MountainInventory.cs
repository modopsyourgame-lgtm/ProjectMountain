using System;
using UnityEngine;

namespace ProjectMountain
{
    public sealed class MountainInventory
    {
        private readonly GameBalance balance;
        private readonly bool[] owned = { true, false, false, false };
        private GroundVolume ground;
        private readonly int[] logs = new int[3];

        public MountainInventory(GameBalance balance) => this.balance = balance;

        public GroundVolume Ground => ground;
        public double Used => ground.Total + LogCount * balance.logVolume;
        public int LogCount => logs[0] + logs[1] + logs[2];
        public int Logs(TreeKind kind) => logs[(int)kind];

        public bool TryStoreLog(TreeKind kind)
        {
            if (Free < balance.logVolume) return false;
            logs[(int)kind]++;
            return true;
        }
        public double Capacity => balance.bagCapacity;
        public double Free => Math.Max(0, Capacity - Used);
        public double Money { get; private set; }
        public double Earned { get; private set; }
        public ToolKind Selected { get; private set; }

        public bool Owns(ToolKind tool) => owned[(int)tool];

        public bool Select(ToolKind tool)
        {
            if (!Owns(tool)) return false;
            Selected = tool;
            return true;
        }

        public DigResult Dig(MountainTerrain terrain, Vector3 point, float radius, out GroundVolume removed)
        {
            var result = terrain.Dig(point, radius, Selected, Free, out removed);
            if (result == DigResult.Removed)
                for (var kind = GroundKind.Soil; kind <= GroundKind.Granite; kind++)
                    ground.Add(kind, removed[kind]);
            return result;
        }

        public double Sell()
        {
            double value = 0;
            for (var kind = GroundKind.Soil; kind <= GroundKind.Granite; kind++)
                value += ground[kind] * balance.ground[(int)kind].price;
            for (int kind = 0; kind < logs.Length; kind++) value += logs[kind] * balance.trees[kind].price;
            Array.Clear(logs, 0, logs.Length);
            ground = default;
            Money += value;
            Earned += value;
            return value;
        }
    }
}
