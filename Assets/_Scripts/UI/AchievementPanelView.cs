using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class AchievementPanelView : MonoBehaviour
    {
        internal static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

        [SerializeField] private ScrollRect scroll;
        [SerializeField] private TextMeshProUGUI summary;
        [SerializeField] private TextMeshProUGUI emptyMessage;
        [SerializeField] private RectTransform overviewFill;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button[] filterButtons;

        [Header("Filter Colors")]
        [SerializeField] private Color selectedColor = new Color32(141, 239, 226, 255);
        [SerializeField] private Color inactiveColor = new Color32(19, 100, 121, 255);
        [SerializeField] private Color selectedLabelColor = new Color32(15, 53, 72, 255);
        [SerializeField] private Color inactiveLabelColor = new Color32(235, 255, 252, 255);

        internal void Bind(Action<int> selectFilter, Action closePanel)
        {
            if (closeButton != null) closeButton.onClick.AddListener(() => closePanel());
            for (int i = 0; i < filterButtons.Length; i++)
            {
                int filter = i;
                if (filterButtons[i] != null)
                    filterButtons[i].onClick.AddListener(() => selectFilter(filter));
            }
        }

        internal void UpdateSummary(int completed, int total, int selectedFilter, bool hasItems)
        {
            summary.text = completed + " / " + total + " tamamlandı";
            overviewFill.anchorMax = new Vector2(total > 0 ? (float)completed / total : 0f, 1f);
            emptyMessage.gameObject.SetActive(!hasItems);

            for (int i = 0; i < filterButtons.Length; i++)
            {
                var button = filterButtons[i];
                if (button == null) continue;

                var background = button.targetGraphic;
                if (background != null) background.color = i == selectedFilter ? selectedColor : inactiveColor;
                var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null) label.color = i == selectedFilter ? selectedLabelColor : inactiveLabelColor;
            }

            LayoutRebuilder.MarkLayoutForRebuild(scroll.content);
        }

        internal void ScrollToTop()
        {
            scroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 1f;
        }

        internal static string CategoryName(AchievementCategory category)
        {
            switch (category)
            {
                case AchievementCategory.Mastery: return "USTALIK";
                case AchievementCategory.Collection: return "KOLEKSİYON";
                default: return "OYNANIŞ";
            }
        }
    }
}

