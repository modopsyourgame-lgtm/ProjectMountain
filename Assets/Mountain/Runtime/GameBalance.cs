using System;
using UnityEngine;

namespace ProjectMountain
{
    public enum GroundKind { Soil, Gravel, Rock, Granite }
    public enum ToolKind { Trowel, Shovel, Drill, Axe }
    public enum TreeKind { Pine, Oak, OldGrowth }
    public enum RelicKind { Gloves, Boots, Pouch, Coin, GiantHand }
    public enum RelicRarity { Common, Rare, Legendary }

    [CreateAssetMenu(menuName = "Project Mountain/Game Balance")]
    public sealed class GameBalance : ScriptableObject
    {
        [Serializable]
        public struct Ground
        {
            public string label;
            public Color32 tint;
            public int price;
            public ToolKind minimumTool;
            [Range(0, 1)] public float digMultiplier;
            [Range(0, 1)] public float share;

            public Ground(string label, Color32 tint, int price, ToolKind tool, float digMultiplier, float share)
            {
                this.label = label;
                this.tint = tint;
                this.price = price;
                minimumTool = tool;
                this.digMultiplier = digMultiplier;
                this.share = share;
            }
        }

        [Serializable]
        public struct Tool
        {
            public string label;
            public float radius, interval;
            public int price;

            public Tool(string label, float radius, float interval, int price)
            {
                this.label = label;
                this.radius = radius;
                this.interval = interval;
                this.price = price;
            }
        }

        [Header("Mountain")]
        [Min(1)] public int radius = 40;
        [Min(1)] public int height = 40;
        [Min(2)] public int chunkCells = 16;
        [Range(0, .1f)] public float noiseAmplitude = .1f;
        public float mountainNoiseFrequency = .085f;
        public float depositNoiseFrequency = .21f;
        public float grassDepth = 1f;
        public int mountainSeed = 20413;
        public float groundWidth = 192f;

        [Header("Ground material by ID")]
        public Ground[] ground =
        {
            new("흙", new Color32(140, 91, 57, 255), 5, ToolKind.Trowel, 1f, .75f),
            new("자갈", new Color32(173, 155, 141, 255), 8, ToolKind.Shovel, 1f, .10f),
            new("바위", new Color32(117, 126, 127, 255), 20, ToolKind.Drill, 1f, .10f),
            new("화강암", new Color32(63, 70, 78, 255), 40, ToolKind.Drill, .5f, .05f)
        };
        public Color32 grassTint = new(98, 142, 71, 255);
        public Color32 groundTint = new(106, 137, 91, 255);
        public Color32 skyTint = new(178, 206, 219, 255);

        [Header("Player and trading")]
        public Vector3 spawnPosition = new(0, .1f, -49f);
        public float spawnYaw = -8f;
        public Vector3 salePosition = new(-3, .5f, -43f);
        public Vector3 saleSize = new(2, 1, 2);
        public Color32 saleTint = new(122, 126, 126, 255);
        public float interactionRange = 4;
        public float bagCapacity = 2;
        public float playerHeight = 1.75f;
        public float playerRadius = .31f;
        public float eyeHeight = 1.6f;
        public float walkSpeed = 4.5f;
        public float sprintMultiplier = 1.55f;
        public float jumpHeight = 1.15f;
        public float gravity = 21;
        public float slopeLimit = 62;
        public float stepHeight = .36f;
        public float mouseSensitivity = .105f;
        public float lookLimit = 88;
        public float feedbackSeconds = .8f;

        [Serializable]
        public struct Tree
        {
            public string label;
            public int count, chops, logs, price;
            public float height, trunkDiameter;
            public Color32 crownTint;

            public Tree(string label, int count, int chops, int logs, int price, float height, float trunkDiameter, Color32 crownTint)
            {
                this.label = label;
                this.count = count;
                this.chops = chops;
                this.logs = logs;
                this.price = price;
                this.height = height;
                this.trunkDiameter = trunkDiameter;
                this.crownTint = crownTint;
            }
        }

        [Header("Trees and timber")]
        public Tree[] trees =
        {
            new("소나무", 72, 5, 3, 10, 6, .44f, new Color32(56, 106, 69, 255)),
            new("참나무", 36, 8, 4, 20, 5, .55f, new Color32(89, 143, 69, 255)),
            new("고목", 12, 15, 6, 60, 8, .84f, new Color32(68, 110, 65, 255))
        };
        public int forestSeed = 34519;
        public int pineConeSides = 10;
        public int treePlacementAttempts = 50000;
        public float treeSpacing = 3;
        public float oldGrowthMinHeight = .5f;
        public float trunkHeightRatio = .55f;
        public float trunkEmbedDepth = .22f;
        public float crownHeightRatio = .66f;
        public float crownWidthRatio = .56f;
        public float stumpRadius = .5f;
        public float stumpDepth = .8f;
        public float treeFallSeconds = 1.5f;
        public float logLength = 1;
        public float logDiameter = .33f;
        public float logVolume = .5f;
        public float logSpacing = .42f;
        public Color32 woodTint = new(120, 78, 48, 255);

        [Header("Shop and detectors")]
        public Vector3 shopPosition = new(-5.5f, 1, -43);
        public Vector3 shopSize = new(2, 2, 2);
        public Color32 shopTint = new(78, 128, 175, 255);
        public float bagUpgradeOneCapacity = 4;
        public float bagUpgradeTwoCapacity = 8;
        public int bagUpgradeOnePrice = 100;
        public int bagUpgradeTwoPrice = 600;
        public int relicDetectorPrice = 500;
        public int soilDetectorPrice = 800;
        public float relicDetectorRange = 15;
        public float beepSlowSeconds = .95f;
        public float beepFastSeconds = .14f;
        public float beepToneSeconds = .065f;
        public int beepSampleRate = 22050;
        public float beepFrequency = 880;
        [Range(0, 1)] public float beepVolume = .16f;

        [Serializable]
        public struct Relic
        {
            public string label;
            public string stat;
            public RelicRarity rarity;
            public float multiplier;

            public Relic(string label, string stat, RelicRarity rarity, float multiplier)
            {
                this.label = label;
                this.stat = stat;
                this.rarity = rarity;
                this.multiplier = multiplier;
            }

            public string Effect => $"{stat} +{(multiplier - 1) * 100:0.#}%";
        }

        [Header("Relics")]
        public Relic[] relics =
        {
            new("부지런한 장갑", "굴착 부피", RelicRarity.Common, 1.2f),
            new("가벼운 장화", "이동 속도", RelicRarity.Common, 1.15f),
            new("끝없는 주머니", "자루 용량", RelicRarity.Rare, 1.5f),
            new("상인의 동전", "판매가", RelicRarity.Rare, 1.25f),
            new("거인의 손", "굴착 반지름", RelicRarity.Legendary, 1.3f)
        };
        public string[] rarityNames = { "일반", "희귀", "전설" };
        public Color32[] rarityTints =
        {
            new(244, 245, 230, 255), new(99, 165, 239, 255), new(255, 200, 95, 255)
        };
        public float relicDiameter = .4f;
        public float relicSpacing = 5;
        public float relicBurialClearance = .6f;
        public float commonInnerBoundary = .5f;
        public float legendaryOuterBoundary = .25f;
        public float relicEmission = .18f;
        public float relicNoticeSeconds = 3;
        public int relicPlacementAttempts = 25000;

        [Header("Ending and debug controls")]
        public float endingVolume = 1;
        public bool debugCheats = true;
        public int debugMoney = 10000;
        [Range(0, 1)] public float debugRemainingFraction = .01f;
        [Range(0, 1)] public float debugPatchDepth = .8f;

        [Header("Tools by ID")]
        public Tool[] tools =
        {
            new("모종삽", .6f, .4f, 0),
            new("삽", 1f, .5f, 150),
            new("드릴", 1.6f, .1f, 1500),
            new("도끼", 0f, .6f, 80)
        };
    }
}
