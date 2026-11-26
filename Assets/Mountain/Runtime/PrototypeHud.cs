using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectMountain
{
    internal sealed partial class PrototypeHud
    {
        private static readonly Color Paper = new Color32(242, 237, 222, 255);
        private static readonly Color Panel = new Color32(26, 36, 30, 237);
        private static readonly Color Sage = new Color32(158, 184, 119, 255);
        private static readonly Color Muted = new Color32(207, 213, 185, 255);
        private static readonly Color Gold = new Color32(250, 203, 121, 255);

        private readonly TMP_FontAsset font;
        private readonly TextMeshProUGUI progress, treeCount, wallet, bag, contents, tool, prompt, feedback;
        private readonly RectTransform crosshair, root;
        private const float MeterWidth = 209;
        private readonly RectTransform mountainFill, bagFill;

        public PrototypeHud(Transform owner, TMP_FontAsset font)
        {
            this.font = font;
            var obj = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            obj.SetActive(false);
            obj.transform.SetParent(owner, false);
            var canvas = obj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = obj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            root = (RectTransform)obj.transform;

            Vector2 topLeft = new(0, 1);
            RectTransform card = Block("MountainProgress", root, topLeft, new Vector2(26, -25), new Vector2(241, 239), Panel);
            progress = Text("RemainingMountain", card, topLeft, new Vector2(16, -12), new Vector2(209, 27), 19, Paper);
            progress.fontStyle = FontStyles.Bold;
            mountainFill = Bar("Mountain", card, topLeft, new Vector2(16, -46), MeterWidth, Sage);
            treeCount = Text("RemainingTrees", card, topLeft, new Vector2(16, -61), new Vector2(209, 23), 15, Muted);
            bag = Text("Bag", card, topLeft, new Vector2(16, -96), new Vector2(209, 23), 16, Paper);
            bagFill = Bar("Bag", card, topLeft, new Vector2(16, -125), MeterWidth, Gold);
            contents = Text("Materials", card, topLeft, new Vector2(16, -143), new Vector2(209, 83), 13, Muted);

            Vector2 topRight = new(1, 1);
            RectTransform balanceCard = Block("Wallet", root, topRight, new Vector2(-26, -25), new Vector2(166, 51), Panel);
            wallet = Text("Money", balanceCard, topRight, new Vector2(-15, -12), new Vector2(136, 27), 19, Gold, TextAlignmentOptions.Right);

            wallet.fontStyle = FontStyles.Bold;

            Vector2 bottom = new(.5f, 0);
            RectTransform toolCard = Block("Tool", root, bottom, new Vector2(0, 25), new Vector2(260, 47), Panel);
            tool = Text("Equipped", toolCard, new Vector2(.5f, .5f), Vector2.zero, new Vector2(240, 40), 18, Paper, TextAlignmentOptions.Center);
            var controls = Text("Controls", root, new Vector2(0, 0), new Vector2(26, 28), new Vector2(470, 30), 14, Paper);
            controls.text = "WASD 이동  ·  Shift 달리기  ·  Space 점프  ·  Tab 도감";
            controls.fontStyle = FontStyles.Bold;

            Vector2 center = new(.5f, .5f);
            crosshair = Rect("Crosshair", root, center, Vector2.zero, new Vector2(18, 18));
            Block("Vertical", crosshair, center, Vector2.zero, new Vector2(2, 15), Paper);
            Block("Horizontal", crosshair, center, Vector2.zero, new Vector2(15, 2), Paper);
            prompt = Text("Prompt", root, center, new Vector2(0, -37), new Vector2(395, 27), 17, Paper, TextAlignmentOptions.Center);
            feedback = Text("Feedback", root, center, new Vector2(0, -70), new Vector2(480, 31), 16, Gold, TextAlignmentOptions.Center);
            prompt.fontStyle = FontStyles.Bold;
            feedback.fontStyle = FontStyles.Bold;
            prompt.gameObject.AddComponent<Outline>().effectColor = Panel;
            feedback.gameObject.AddComponent<Outline>().effectColor = Panel;
            obj.SetActive(true);
        }

        public void Refresh(double mountainPercent, int trees, GameBalance balance, MountainInventory inventory)
        {
            progress.SetText("남은 산  {0:1}%", (float)mountainPercent);
            mountainFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, MeterWidth * (float)(mountainPercent * .01));
            treeCount.SetText("남은 나무  {0}", trees);
            wallet.SetText($"돈  {inventory.Money:0.##}");
            bag.SetText($"자루   {inventory.Used:0.0} / {inventory.Capacity:0.0}m³");
            bagFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, MeterWidth * (float)(inventory.Used / inventory.Capacity));
            var ground = inventory.Ground;
            contents.SetText($"흙  {ground.Soil:0.0}    자갈  {ground.Gravel:0.0}\n바위  {ground.Rock:0.0}    화강암  {ground.Granite:0.0}\n소나무 {inventory.Logs(TreeKind.Pine)}   참나무 {inventory.Logs(TreeKind.Oak)}   고목 {inventory.Logs(TreeKind.OldGrowth)}");
            tool.SetText($"[{(int)inventory.Selected + 1}]  {balance.tools[(int)inventory.Selected].label}");
        }

        public void Prompt(string target, string notice)
        {
            prompt.text = target;
            feedback.text = notice;
        }

        private RectTransform Bar(string name, Transform parent, Vector2 anchor, Vector2 position, float width, Color tint)
        {
            var back = Block(name, parent, anchor, position, new Vector2(width, 5), new Color32(80, 91, 73, 255));
            return Block("Fill", back, anchor, Vector2.zero, new Vector2(width, 5), tint);
        }

        private TextMeshProUGUI Text(string name, Transform parent, Vector2 anchor, Vector2 position,
            Vector2 size, float points, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft)
        {
            var rect = Rect(name, parent, anchor, position, size);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = points;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Block(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var rect = Rect(name, parent, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var result = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            result.SetParent(parent, false);
            result.anchorMin = result.anchorMax = result.pivot = anchor;
            result.anchoredPosition = position;
            result.sizeDelta = size;
            return result;
        }
    }
}
