using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TrEnMemoryGame.UI
{
    public class JokerStoreItem : MonoBehaviour
    {
        public string jokerName;
        public string prefsKey;
        public int price;

        private Button button;

        private void Start()
        {
            button = GetComponent<Button>();
            if (button == null) button = gameObject.AddComponent<Button>();

            button.onClick.AddListener(OnPurchaseClicked);
        }

        private void OnPurchaseClicked()
        {
            int currentGold = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), 100);

            if (currentGold >= price)
            {
                // Deduct gold
                currentGold -= price;
                PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), currentGold);
                
                // Add Joker to inventory using the correct game key
                string keyToUse = string.IsNullOrEmpty(prefsKey) ? "Joker_" + jokerName : prefsKey;
                int currentJokerCount = PlayerPrefs.GetInt(keyToUse, 0);
                PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(keyToUse), currentJokerCount + 1);
                
                // Track achievement progress
                AchievementManager.AddProgress("Ach_JokersBought");
                
                PlayerPrefs.Save();

                // Play success sound/effect (optional)
                Debug.Log($"Purchased {jokerName} for {price}. Remaining Gold: {currentGold}");

                // Update UI
                MainMenuUIManager uiMgr = FindObjectOfType<MainMenuUIManager>();
                if (uiMgr != null)
                {
                    uiMgr.UpdateUserBar();
                }
            }
            else
            {
                // Not enough gold
                Debug.Log("Not enough gold to purchase " + jokerName);
                // Could shake the UI or show a toast message here
            }
        }
    }
}
