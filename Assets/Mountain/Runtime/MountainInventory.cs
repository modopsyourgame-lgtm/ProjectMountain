using System;
using UnityEngine;

namespace ProjectMountain
{
    public enum ShopItem { Shovel, Drill, Axe, BagOne, BagTwo, RelicDetector, SoilDetector }

    public readonly struct ShopOffer
    {
        public readonly string Label;
        public readonly int Price;
        public ShopOffer(string label, int price) { Label = label; Price = price; }
    }
    public sealed class MountainInventory
    {
        private readonly GameBalance balance;
        private readonly bool[] bought = new bool[Enum.GetValues(typeof(ShopItem)).Length];
        private GroundVolume ground;
        private readonly int[] logs = new int[3];

        public MountainInventory(GameBalance balance)
        {
            this.balance = balance;
            Modifiers = new StatModifiers(balance);
        }

        public StatModifiers Modifiers { get; }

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
        public double Capacity => Modifiers.Bag(Owns(ShopItem.BagTwo) ? balance.bagUpgradeTwoCapacity :
            Owns(ShopItem.BagOne) ? balance.bagUpgradeOneCapacity : balance.bagCapacity);
        public double Free => Math.Max(0, Capacity - Used);
        public double Money { get; private set; }
        public double Earned { get; private set; }
        public ToolKind Selected { get; private set; }

        public bool Owns(ToolKind tool) => tool == ToolKind.Trowel || Owns((ShopItem)((int)tool - 1));
        public bool Owns(ShopItem item) => bought[(int)item];
        public bool PrerequisiteMet(ShopItem item) => item != ShopItem.BagTwo || Owns(ShopItem.BagOne);

        public ShopOffer Offer(ShopItem item) => item switch
        {
            ShopItem.BagOne => new ShopOffer($"자루 1단계 · {balance.bagUpgradeOneCapacity:0.#}m³", balance.bagUpgradeOnePrice),
            ShopItem.BagTwo => new ShopOffer($"자루 2단계 · {balance.bagUpgradeTwoCapacity:0.#}m³", balance.bagUpgradeTwoPrice),
            ShopItem.RelicDetector => new ShopOffer("유물 탐지기", balance.relicDetectorPrice),
            ShopItem.SoilDetector => new ShopOffer("흙 탐지기", balance.soilDetectorPrice),
            _ => new ShopOffer(balance.tools[(int)item + 1].label, balance.tools[(int)item + 1].price)
        };

        public bool CanBuy(ShopItem item) => !Owns(item) && PrerequisiteMet(item) && Money >= Offer(item).Price;

        public bool Buy(ShopItem item)
        {
            if (!CanBuy(item)) return false;
            Money -= Offer(item).Price;
            bought[(int)item] = true;
            return true;
        }

        internal void GiveDebugMoney() => Money += balance.debugMoney;
        internal void GrantDebugItems() => Array.Fill(bought, true);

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
            value = Modifiers.Sale(value);
            Money += value;
            Earned += value;
            return value;
        }
    }
}
