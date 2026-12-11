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
        [SerializeField] private Button closeButton;
        [SerializeField] private Button[] filterButtons;
        [SerializeField] private RectTransform overviewFill;
        [SerializeField] private Sprite selectedTabSprite;
        [SerializeField] private Sprite inactiveTabSprite;
        [SerializeField] private RectTransform selectionGlow;
        [SerializeField] private Material selectedLabelMaterial;
        [SerializeField] private Color selectedLabelColor = new Color32(14, 59, 77, 255);
        [SerializeField] private Color inactiveLabelColor = new Color32(14, 59, 77, 255);
        [SerializeField] private string completionFormat = "{0} / {1} TAMAMLANDI";

        internal void Bind(Action<int> selectFilter, Action closePanel)
        {
            RestoreTabReferences();
            if (closeButton != null) closeButton.onClick.AddListener(() => closePanel());
            for (int i = 0; i < filterButtons.Length; i++)
            {
                int filter = i;
                if (filterButtons[i] != null)
                    filterButtons[i].onClick.AddListener(() => selectFilter(filter));
            }
        }

        internal void UpdateSummary(int completed, int total, int selectedFilter)
        {
            summary.text = string.Format(Turkish, completionFormat, completed, total);
            emptyMessage.gameObject.SetActive(total == 0);
            if (overviewFill != null)
            {
                float fraction = total > 0 ? (float)completed / total : 0f;
                overviewFill.anchorMax = new Vector2(fraction, overviewFill.anchorMax.y);
                overviewFill.gameObject.SetActive(fraction > 0f);
            }

            for (int i = 0; i < filterButtons.Length; i++)
            {
                var button = filterButtons[i];
                if (button == null) continue;

                bool selected = i == selectedFilter;
                if (selected && selectionGlow != null)
                {
                    var tab = (RectTransform)button.transform;
                    selectionGlow.anchorMin = tab.anchorMin;
                    selectionGlow.anchorMax = tab.anchorMax;
                    selectionGlow.offsetMin = tab.offsetMin - new Vector2(12f, 10f);
                    selectionGlow.offsetMax = tab.offsetMax + new Vector2(12f, 10f);
                }
                var sprite = selected ? selectedTabSprite : inactiveTabSprite;
                if (sprite != null && button.image != null) button.image.sprite = sprite;

                var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null)
                {
                    label.color = selected ? selectedLabelColor : inactiveLabelColor;
                    label.fontSharedMaterial = selected && selectedLabelMaterial != null
                        ? selectedLabelMaterial : label.font.material;
                }
            }

            LayoutRebuilder.MarkLayoutForRebuild(scroll.content);
        }

        private void RestoreTabReferences()
        {
            if (filterButtons.Length == 0 || filterButtons[0] == null) return;

            var first = filterButtons[0];
            if (selectedTabSprite == null) selectedTabSprite = first.image?.sprite;
            if (inactiveTabSprite == null && filterButtons.Length > 1 && filterButtons[1] != null)
                inactiveTabSprite = filterButtons[1].image?.sprite;
            if (selectionGlow == null) selectionGlow = first.transform.parent.Find("Selected Category Glow") as RectTransform;
        }

        internal void ScrollToTop()
        {
            scroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            var offset = scroll.content.anchoredPosition;
            scroll.content.anchoredPosition = new Vector2(offset.x, 0f);
        }

        internal static string GoldAmount(int gold) => string.Format(Turkish, "{0:N0} ALTIN", gold);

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

