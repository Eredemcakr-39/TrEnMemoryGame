using UnityEngine;
using UnityEngine.UI;
using TMPro;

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

        private AchievementData currentData;
        private AchievementManager manager;

        public void Setup(AchievementData data, AchievementManager mgr)
        {
            currentData = data;
            manager = mgr;
            
            if (titleText != null) titleText.text = data.title;
            if (descriptionText != null) descriptionText.text = data.description;
            if (rewardText != null) rewardText.text = data.rewardGold.ToString();
            
            // Icon assignment with fallback random icons for testing
            if (iconImage != null)
            {
                if (data.icon != null)
                {
                    iconImage.sprite = data.icon;
                }
                else
                {
                    string[] testIcons = {
                        "Assets/Sprites/icons/BaÅŸarÄ±mlarButon.png",
                        "Assets/Sprites/icons/AnaMenÃ¼Buton.png",
                        "Assets/Sprites/icons/LiderlikTablosuButon.png",
                        "Assets/Sprites/icons/MaÄŸazaButon.png",
                        "Assets/Sprites/icons/AyarlarButon.png"
                    };
                    int idx = Mathf.Abs(data.id.GetHashCode()) % testIcons.Length;
                    Sprite sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(testIcons[idx]);
                    if (sp != null)
                    {
                        iconImage.sprite = sp;
                        iconImage.preserveAspect = true;
                    }
                }
            }

            if (claimButton != null)
            {
                claimButton.onClick.RemoveAllListeners();
                claimButton.onClick.AddListener(OnClaimClicked);
            }
            
            UpdateUI();
        }

        public void UpdateUI()
        {
            if (currentData == null) return;

            string accountKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(currentData.prefsKey);
            string claimedKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(currentData.prefsKey + "_Claimed");
            int currentVal = PlayerPrefs.GetInt(accountKey, 0);
            int targetVal = currentData.targetValue;
            bool isClaimed = PlayerPrefs.GetInt(claimedKey, 0) == 1;

            if (currentVal > targetVal) currentVal = targetVal;

            if (progressText != null) progressText.text = $"{currentVal} / {targetVal}";
            if (progressBar != null)
            {
                progressBar.interactable = false;
                progressBar.value = targetVal > 0 ? ((float)currentVal / targetVal) : 0f;
            }

            if (claimButton != null)
            {
                if (isClaimed)
                {
                    claimButton.interactable = false;
                    if (claimButtonText != null) claimButtonText.text = "ALINDI";
                }
                else if (currentVal >= targetVal)
                {
                    claimButton.interactable = true;
                    if (claimButtonText != null) claimButtonText.text = "Ã–DÃœLÃœ AL\n<size=75%>" + currentData.rewardGold + " AltÄ±n</size>";
                }
                else
                {
                    claimButton.interactable = false;
                    if (claimButtonText != null) claimButtonText.text = "SÃœRÃœYOR\n<size=75%>" + currentData.rewardGold + " AltÄ±n</size>";
                }
            }
        }

        private void OnClaimClicked()
        {
            if (currentData != null && manager != null)
            {
                manager.ClaimReward(currentData);
                UpdateUI(); // Refresh state to ALINDI
            }
        }
    }
}
