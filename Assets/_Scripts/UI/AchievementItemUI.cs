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
        [SerializeField] private RectTransform progressFill;
        [SerializeField] private TextMeshProUGUI categoryText;
        [SerializeField] private TextMeshProUGUI claimAmountText;
        [SerializeField] private GameObject pendingReward;
        [SerializeField] private GameObject claimedStamp;
        [SerializeField] private GameObject readyOutline;

        internal string AchievementId => achievementId;
        internal AchievementData Data { get; private set; }

        private AchievementManager manager;
        private string rewardAmount;

        public void Setup(AchievementData data, AchievementManager owner)
        {
            Data = data;
            manager = owner;
            RestoreRewardReferences();
            rewardAmount = AchievementPanelView.GoldAmount(data.rewardGold);

            if (titleText != null) titleText.text = data.title;
            if (descriptionText != null) descriptionText.text = data.description;
            if (categoryText != null) categoryText.text = AchievementPanelView.CategoryName(data.category);
            if (iconImage != null)
            {
                var sprite = data.icon != null ? data.icon : iconImage.sprite;
                if (sprite == null) sprite = manager.GetIcon(data);
                if (sprite != null) iconImage.sprite = sprite;
                iconImage.preserveAspect = true;
            }

            if (claimAmountText != null) claimAmountText.text = rewardAmount;
            else if (claimButtonText != null) claimButtonText.text = "ÖDÜLÜ AL\n" + rewardAmount;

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

            bool claimed = AchievementManager.IsClaimed(Data);
            int progress = claimed ? Data.targetValue : AchievementManager.GetProgress(Data);
            bool ready = !claimed && progress >= Data.targetValue;
            float fraction = (float)progress / Mathf.Max(Data.targetValue, 1);

            if (progressText != null)
                progressText.text = progress.ToString("N0", AchievementPanelView.Turkish) + " / " +
                    Data.targetValue.ToString("N0", AchievementPanelView.Turkish);
            if (progressBar != null)
            {
                progressBar.interactable = false;
                progressBar.value = fraction;
            }
            if (progressFill != null)
            {
                progressFill.anchorMax = new Vector2(fraction, progressFill.anchorMax.y);
                progressFill.gameObject.SetActive(fraction > 0f);
            }

            bool showsStamp = claimed && claimedStamp != null;
            if (pendingReward != null) pendingReward.SetActive(!ready && !showsStamp);
            if (rewardText != null)
            {
                rewardText.text = claimed ? "ALINDI" : rewardAmount;
                rewardText.gameObject.SetActive(!ready && !showsStamp);
            }

            if (claimedStamp != null) claimedStamp.SetActive(showsStamp);
            if (readyOutline != null) readyOutline.SetActive(ready);
            if (claimButton != null)
            {
                claimButton.interactable = ready;
                claimButton.gameObject.SetActive(ready);
            }
        }

        private void RestoreRewardReferences()
        {
            if (pendingReward == null) pendingReward = transform.Find("Pending Reward")?.gameObject;
            if (claimedStamp == null) claimedStamp = transform.Find("Claimed Stamp")?.gameObject;
            if (readyOutline == null) readyOutline = transform.Find("Ready Gold Border")?.gameObject;
            if (claimAmountText == null && claimButton != null)
                claimAmountText = claimButton.transform.Find("Claim Amount")?.GetComponent<TextMeshProUGUI>();
        }

        private void OnClaimClicked()
        {
            if (Data == null || manager == null) return;
            manager.ClaimReward(Data);
        }
    }
}

