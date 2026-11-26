using System;
using UnityEngine;

namespace ProjectMountain
{
    public enum GroundKind { Soil, Gravel, Rock, Granite }
    public enum ToolKind { Trowel, Shovel, Drill, Axe }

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
        public Vector3 spawnPosition = new(0, .1f, -44f);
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
