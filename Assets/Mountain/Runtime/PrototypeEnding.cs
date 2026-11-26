using System;
using TMPro;
using UnityEngine;

namespace ProjectMountain
{
    internal sealed partial class PrototypeHud
    {
        private RectTransform endingModal;
        private TextMeshProUGUI endingStats;

        public void BuildEnding(Action restart)
        {
            endingModal = Modal("EndingWindow", "산을 모두 치웠습니다", new Vector2(483, 278), out var pane);
            endingStats = Text("Stats", pane, TopLeft, new Vector2(23, -74), new Vector2(437, 111), 20, Muted);
            MakeButton("Restart", pane, TopRight, new Vector2(-20, -211), new Vector2(145, 43), "새 게임", restart, out _);
        }

        public void ShowEnding(double seconds, int found, int total, double earned)
        {
            var time = TimeSpan.FromSeconds(seconds);
            string duration = $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}";
            endingStats.text = $"플레이 시간  {duration}\n찾은 유물  {found} / {total}\n번 돈 합계  {earned:N2}";
            crosshair.gameObject.SetActive(false);
            endingModal.SetAsLastSibling();
            endingModal.gameObject.SetActive(true);
        }
    }
}
