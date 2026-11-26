using System;
using TMPro;
using UnityEngine;

namespace ProjectMountain
{
    internal sealed partial class PrototypeHud
    {
        private RectTransform codexModal;
        private TextMeshProUGUI codexCount;
        private TextMeshProUGUI[] codexNames, codexDescriptions;
        private GameBalance codexBalance;

        public void BuildCodex(GameBalance balance, Action close)
        {
            codexBalance = balance;
            codexModal = Modal("CodexWindow", "유물 도감", new Vector2(530, 465), out var pane);
            codexCount = Text("FoundCount", pane, TopRight, new Vector2(-20, -18), new Vector2(148, 32), 20, Gold,
                TextAlignmentOptions.MidlineRight);
            int count = balance.relics.Length;
            codexNames = new TextMeshProUGUI[count];
            codexDescriptions = new TextMeshProUGUI[count];
            for (int i = 0; i < count; i++)
            {
                var row = Block($"Relic{i}", pane, TopLeft, new Vector2(20, -66 - i * 65), new Vector2(490, 57),
                    new Color32(42, 55, 43, 255));
                codexNames[i] = Text("Name", row, TopLeft, new Vector2(13, -4), new Vector2(464, 26), 18, Paper);
                codexDescriptions[i] = Text("Effect", row, TopLeft, new Vector2(13, -29), new Vector2(464, 24), 15, Muted);
            }
            MakeButton("CloseCodex", pane, TopRight, new Vector2(-20, -411), new Vector2(126, 36), "닫기", close, out _);
        }

        public void ShowCodex(bool visible, StatModifiers stats)
        {
            codexModal.gameObject.SetActive(visible);
            if (!visible) return;
            codexCount.text = $"{stats.FoundCount} / {codexNames.Length}";
            for (int i = 0; i < codexNames.Length; i++)
            {
                GameBalance.Relic relic = codexBalance.relics[i];
                bool found = stats.Has((RelicKind)i);
                codexNames[i].text = found ? relic.label : "???";
                codexNames[i].color = found ? codexBalance.rarityTints[(int)relic.rarity] : Muted;
                codexDescriptions[i].text = found ? $"{codexBalance.rarityNames[(int)relic.rarity]}  ·  {relic.Effect}" : "";
            }
        }
    }
}
