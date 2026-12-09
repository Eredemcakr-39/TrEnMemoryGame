using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public class AchievementItemUI : MonoBehaviour
    {
        public Image iconImage;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI descriptionText;
        public TextMeshProUGUI progressText;
        public Slider progressBar;
        public TextMeshProUGUI rewardText;
        public Button claimButton;
        public TextMeshProUGUI claimButtonText;

        [SerializeField] private string achievementId;
        internal string AchievementId => achievementId;

        [Header("Status Colors")]
        [SerializeField] private Color availableCardColor = new Color32(19, 110, 116, 248);
        [SerializeField] private Sprite readyButtonSprite;
        [SerializeField] private Color readyButtonColor = new Color32(255, 211, 124, 255);
        [SerializeField] private Color readyLabelColor = new Color32(15, 53, 72, 255);
        [SerializeField] private Color claimedLabelColor = new Color32(137, 243, 218, 255);

        [SerializeField] internal Image cardBackground;
        [SerializeField] internal Image accent;
        [SerializeField] internal Image claimBackground;
        [SerializeField] internal RectTransform progressFill;
        [SerializeField] internal TextMeshProUGUI categoryText;
        internal AchievementData Data { get; private set; }

        private AchievementManager manager;
        private Color baseCardColor;
        private Color baseButtonColor;
        private Sprite baseButtonSprite;
        private Color baseLabelColor;

        public void Setup(AchievementData data, AchievementManager owner)
        {
            Data = data;
            manager = owner;
            if (cardBackground != null) baseCardColor = cardBackground.color;
            if (claimBackground != null)
            {
                baseButtonColor = claimBackground.color;
                baseButtonSprite = claimBackground.sprite;
            }
            if (claimButtonText != null) baseLabelColor = claimButtonText.color;

            if (titleText != null) titleText.text = data.title;
            if (descriptionText != null) descriptionText.text = data.description;
            if (rewardText != null) rewardText.text = data.rewardGold.ToString("N0", AchievementPanelView.Turkish) + " altın";
            if (categoryText != null) categoryText.text = AchievementPanelView.CategoryName(data.category);
            if (iconImage != null)
            {
                var sprite = data.icon != null ? data.icon : iconImage.sprite;
                if (sprite == null) sprite = manager.GetIcon(data);
                if (sprite != null) iconImage.sprite = sprite;
                iconImage.preserveAspect = true;
            }
            if (claimButton != null)
            {
                claimButton.onClick.RemoveListener(OnClaimClicked);
                claimButton.onClick.AddListener(OnClaimClicked);
            }

            UpdateUI();
        }

        public void UpdateUI()
        {
            if (Data == null) return;

            int progress = AchievementManager.GetProgress(Data);
            bool claimed = AchievementManager.IsClaimed(Data);
            bool ready = !claimed && progress >= Data.targetValue;
            if (claimed) progress = Data.targetValue;
            float fraction = (float)progress / Mathf.Max(Data.targetValue, 1);

            if (progressText != null)
                progressText.text = progress.ToString("N0", AchievementPanelView.Turkish) + " / " +
                    Data.targetValue.ToString("N0", AchievementPanelView.Turkish);
            if (progressBar != null)
            {
                progressBar.interactable = false;
                progressBar.value = fraction;
            }
            if (progressFill != null) progressFill.anchorMax = new Vector2(fraction, 1f);

            var stateColor = ready ? readyButtonColor : claimed ? claimedLabelColor : baseLabelColor;
            if (cardBackground != null) cardBackground.color = ready ? availableCardColor : baseCardColor;
            if (accent != null) accent.color = stateColor;
            if (claimBackground != null)
            {
                claimBackground.color = ready ? readyButtonColor : baseButtonColor;
                claimBackground.sprite = ready && readyButtonSprite != null ? readyButtonSprite : baseButtonSprite;
            }
            if (claimButton != null) claimButton.interactable = ready;
            if (claimButtonText != null)
            {
                claimButtonText.color = ready && claimBackground != null ? readyLabelColor : stateColor;
                claimButtonText.text = claimed ? "ALINDI" : ready ? "ÖDÜLÜ AL" : "DEVAM EDİYOR";
            }
        }

        private void OnClaimClicked()
        {
            if (Data == null || manager == null) return;

            manager.ClaimReward(Data);
            UpdateUI();
        }
    }
}

