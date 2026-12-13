using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections.Generic;

namespace TrEnMemoryGame.UI
{
    [System.Serializable]
    public class NavTab
    {
        public Button tabButton;
        public RectTransform containerToAnimate;
        public Image icon;
    }

    public class BottomNavigationBar : MonoBehaviour
    {
        [Header("Tab Settings")]
        public List<NavTab> tabs = new List<NavTab>();
        public int startingTabIndex = 0;

        [Header("Animation Settings")]
        public float animationDuration = 0.3f;
        public float scaleUpAmount = 1.2f;
        public float moveUpAmount = 20f;

        [Header("UI Manager")]
        public MainMenuUIManager uiManager;

        [Header("Color Settings")]
        public Color activeColor = Color.white;
        public Color inactiveColor = new Color(0.6f, 0.6f, 0.6f, 1f);

        private int currentActiveIndex = -1;
        private Dictionary<int, float> originalYPositions = new Dictionary<int, float>();
        private float lastBarWidth = -1f;
        private HorizontalLayoutGroup layoutGroup;

        private void Start()
        {
            if (tabs == null || tabs.Count == 0) return;

            for (int i = 0; i < tabs.Count; i++)
            {
                int index = i; 
                if (tabs[i].tabButton != null)
                {
                    tabs[i].tabButton.onClick.AddListener(() => OnTabClicked(index));
                }
                
                if (tabs[i].containerToAnimate == null && tabs[i].tabButton != null)
                {
                    tabs[i].containerToAnimate = tabs[i].tabButton.GetComponent<RectTransform>();
                }

                if (tabs[i].containerToAnimate != null)
                {
                    originalYPositions[index] = tabs[i].containerToAnimate.anchoredPosition.y;
                }
            }

            // Hook up UI Manager functions dynamically at runtime
            if (uiManager != null && tabs.Count >= 5)
            {
                tabs[0].tabButton.onClick.AddListener(() => uiManager.ShowMainMenu());
                tabs[1].tabButton.onClick.AddListener(() => uiManager.ShowStore());
                tabs[2].tabButton.onClick.AddListener(() => uiManager.ShowLeaderboard());
                tabs[3].tabButton.onClick.AddListener(() => uiManager.ShowAchievements());
                tabs[4].tabButton.onClick.AddListener(() => uiManager.ShowSettings());
            }

            ResetAllTabsInstant();
            OnTabClicked(startingTabIndex);
            UpdateHorizontalPadding();
        }

        private void LateUpdate() => UpdateHorizontalPadding();

        private void UpdateHorizontalPadding()
        {
            if (!(transform is RectTransform rt)) return;
            float width = rt.rect.width;
            if (width <= 0f || Mathf.Approximately(width, lastBarWidth)) return;

            lastBarWidth = width;
            if (layoutGroup == null) layoutGroup = GetComponent<HorizontalLayoutGroup>();
            if (layoutGroup == null) return;

            int pad = Mathf.RoundToInt(Mathf.Max(0f, (width - 1080f) * 0.5f));
            if (layoutGroup.padding.left != pad || layoutGroup.padding.right != pad)
            {
                layoutGroup.padding.left = pad;
                layoutGroup.padding.right = pad;
                LayoutRebuilder.MarkLayoutForRebuild(rt);
            }
        }

        public void OnTabClicked(int index)
        {
            if (currentActiveIndex == index) return;

            int previousIndex = currentActiveIndex;
            currentActiveIndex = index;

            // Deactivate previous
            if (previousIndex >= 0 && previousIndex < tabs.Count)
            {
                if (originalYPositions.ContainsKey(previousIndex))
                {
                    AnimateTab(tabs[previousIndex], originalYPositions[previousIndex], 1f, inactiveColor);
                }
            }

            // Activate new
            if (index >= 0 && index < tabs.Count)
            {
                if (originalYPositions.ContainsKey(index))
                {
                    float targetY = originalYPositions[index] + moveUpAmount;
                    AnimateTab(tabs[index], targetY, scaleUpAmount, activeColor);
                }
            }
        }

        private void AnimateTab(NavTab tab, float targetY, float targetScale, Color targetColor)
        {
            if (tab.containerToAnimate != null)
            {
                tab.containerToAnimate.DOKill();
                tab.containerToAnimate.DOAnchorPosY(targetY, animationDuration).SetEase(Ease.OutBack)
                    .SetLink(tab.containerToAnimate.gameObject);
                tab.containerToAnimate.DOScale(Vector3.one * targetScale, animationDuration).SetEase(Ease.OutBack)
                    .SetLink(tab.containerToAnimate.gameObject);
            }

            if (tab.icon != null)
            {
                tab.icon.DOKill();
                tab.icon.DOColor(targetColor, animationDuration).SetLink(tab.icon.gameObject);
            }
        }

        private void ResetAllTabsInstant()
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                if (tabs[i].containerToAnimate != null && originalYPositions.ContainsKey(i))
                {
                    tabs[i].containerToAnimate.localScale = Vector3.one;
                    tabs[i].containerToAnimate.anchoredPosition = new Vector2(
                        tabs[i].containerToAnimate.anchoredPosition.x, 
                        originalYPositions[i]
                    );
                }
                
                if (tabs[i].icon != null) tabs[i].icon.color = inactiveColor;
            }
        }
    }
}
