using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectMountain
{
    internal sealed partial class PrototypeHud
    {
        private static readonly Vector2 Center = new(.5f, .5f);
        private static readonly Vector2 TopLeft = new(0, 1);
        private static readonly Vector2 TopRight = new(1, 1);
        private static readonly Color ButtonTint = new Color32(63, 86, 58, 255);
        private readonly ShopItem[] items = (ShopItem[])Enum.GetValues(typeof(ShopItem));
        private Button[] buyButtons;
        private TextMeshProUGUI[] buyLabels;
        private MountainInventory shopInventory;
        private RectTransform shopModal, signal;
        private RectTransform signalFill;

        public void BuildShop(MountainInventory inventory, Action close)
        {
            shopInventory = inventory;
            buyButtons = new Button[items.Length];
            buyLabels = new TextMeshProUGUI[items.Length];
            shopModal = Modal("ShopWindow", "상점", new Vector2(510, 441), out var pane);
            for (int i = 0; i < items.Length; i++)
            {
                ShopItem item = items[i];
                ShopOffer offer = inventory.Offer(item);
                int y = -65 - i * 44;
                var row = Block($"Offer{item}", pane, TopLeft, new Vector2(20, y), new Vector2(470, 37), new Color32(42, 55, 43, 255));
                Text("Item", row, TopLeft, new Vector2(11, -4), new Vector2(240, 29), 17, Paper,
                    TextAlignmentOptions.MidlineLeft).text = offer.Label;
                Text("Price", row, TopRight, new Vector2(-145, -4), new Vector2(62, 29), 17, Gold,
                    TextAlignmentOptions.MidlineRight).text = offer.Price.ToString("N0");
                buyButtons[i] = MakeButton("Buy", row, TopRight, new Vector2(-4, -3), new Vector2(126, 31),
                    "구매", () => { inventory.Buy(item); UpdateShop(); }, out buyLabels[i]);
            }
            MakeButton("CloseShop", pane, TopRight, new Vector2(-20, -386), new Vector2(126, 36),
                "닫기", close, out _);
        }

        public void ShowShop(bool visible)
        {
            shopModal.gameObject.SetActive(visible);
            if (visible) UpdateShop();
        }

        private void UpdateShop()
        {
            for (int i = 0; i < items.Length; i++)
            {
                ShopItem item = items[i];
                bool canBuy = shopInventory.CanBuy(item);
                buyButtons[i].interactable = canBuy;
                buyLabels[i].text = shopInventory.Owns(item) ? "보유" :
                    !shopInventory.PrerequisiteMet(item) ? "1단계 필요" : canBuy ? "구매" : "잔액 부족";
            }
        }

        private RectTransform Modal(string name, string title, Vector2 size, out RectTransform pane)
        {
            var shade = Block(name, root, Center, Vector2.zero, Vector2.zero, new Color32(15, 25, 20, 166));
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.GetComponent<Image>().raycastTarget = true;
            pane = Block("Panel", shade, Center, Vector2.zero, size, Panel);
            Text("Heading", pane, TopLeft, new Vector2(21, -15), new Vector2(size.x - 42, 38), 27, Paper,
                TextAlignmentOptions.MidlineLeft).SetText(title);
            shade.gameObject.SetActive(false);
            return shade;
        }

        private Button MakeButton(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size,
            string caption, Action activate, out TextMeshProUGUI label)
        {
            var rect = Block(name, parent, anchor, position, size, ButtonTint);
            var graphic = rect.GetComponent<Image>();
            graphic.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            button.onClick.AddListener(() => activate());
            label = Text("Label", rect, Center, Vector2.zero, size, 15, Paper, TextAlignmentOptions.Center);
            label.text = caption;
            return button;
        }

        public void SetSignal(float? strength)
        {
            if (signal == null)
            {
                if (!strength.HasValue) return;
                signal = Block("RelicSignal", root, TopRight, new Vector2(-26, -88), new Vector2(166, 51), Panel);
                Text("Label", signal, TopRight, new Vector2(-12, -8), new Vector2(142, 22), 15, Paper,
                    TextAlignmentOptions.MidlineRight).text = "유물 신호";
                signalFill = Bar("Signal", signal, TopLeft, new Vector2(12, -35), 142, Gold);
            }
            signal.gameObject.SetActive(strength.HasValue);
            if (strength.HasValue) signalFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 142 * strength.Value);
        }

        public TextMeshProUGUI CreateMarker(string name, string text, Color tint)
        {
            var label = Text(name, root, Center, Vector2.zero, new Vector2(90, 28), 14, tint, TextAlignmentOptions.Center);
            label.text = text;
            label.rectTransform.SetAsFirstSibling();
            label.outlineWidth = .18f;
            label.outlineColor = Panel;
            return label;
        }
    }
}
