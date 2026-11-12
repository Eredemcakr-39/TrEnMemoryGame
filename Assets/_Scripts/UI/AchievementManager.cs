using System.Collections.Generic;
using UnityEngine;

namespace TrEnMemoryGame.UI
{
    [System.Serializable]
    public class AchievementData
    {
        public string id; // Unique ID (e.g. Ach_FirstStep)
        public string title;
        public string description;
        public int targetValue;
        public int rewardGold;
        public string prefsKey; // PlayerPrefs key to track progress
        public Sprite icon;
    }

    public class AchievementManager : MonoBehaviour
    {
        public List<AchievementData> achievements = new List<AchievementData>();
        
        [Header("UI References")]
        public Transform contentTransform; // Where to spawn items
        public GameObject achievementItemPrefab; // The row prefab
        
        private List<AchievementItemUI> spawnedItems = new List<AchievementItemUI>();

        private void Awake()
        {
            // Initialize basic achievements if the list is empty
            if (achievements.Count == 0)
            {
                InitializeDefaultAchievements();
            }
        }

        private void OnEnable()
        {
            RefreshUI();
        }

        public void InitializeDefaultAchievements()
        {
            achievements.Clear();
            
            var list = new (string id, string title, string desc, int target, int gold, string key)[] {
                ("Ach_1", "Ä°lk AdÄ±m", "Ä°lk oyununu tamamla.", 1, 50, "Ach_GamesPlayed"),
                ("Ach_2", "HafÄ±za UstasÄ±", "Toplam 10 oyun oyna.", 10, 500, "Ach_GamesPlayed"),
                ("Ach_3", "Zamanla YarÄ±ÅŸ", "Zamana KarÅŸÄ± modunda 5 oyun kazan.", 5, 300, "Ach_TimeAttackWins"),
                ("Ach_4", "RekabetÃ§i Ruh", "RekabetÃ§i modda 3 galibiyet al.", 3, 400, "Ach_CompetitiveWins"),
                ("Ach_5", "Kusursuz Beyin", "HiÃ§ hata yapmadan seviye tamamla.", 1, 250, "Ach_FlawlessWins"),
                ("Ach_6", "Kombo CanavarÄ±", "PeÅŸ peÅŸe 5 doÄŸru eÅŸleÅŸtirme yap.", 5, 200, "Ach_x5Combos"),
                ("Ach_7", "HÄ±zlÄ± DÃ¼ÅŸÃ¼nÃ¼r", "30 saniye altÄ±nda seviye bitir.", 1, 150, "Ach_FastThinker"),
                ("Ach_8", "Zengin Korsan", "Toplam 1000 AltÄ±n biriktir.", 1000, 300, "TotalGold"),
                ("Ach_9", "Joker BaÄŸÄ±mlÄ±sÄ±", "MaÄŸazadan 5 joker satÄ±n al.", 5, 200, "Ach_JokerBuys"),
                ("Ach_10", "TasarrufÃ§u", "Joker kullanmadan oyun kazan.", 1, 100, "Ach_NoJokerWin"),
                ("Ach_11", "Kart AvcÄ±sÄ±", "30 Ã§ift kart eÅŸleÅŸtir.", 30, 150, "Ach_CardMatches"),
                ("Ach_12", "Kategori Gezgini", "3 farklÄ± kategoride oyna.", 3, 180, "Ach_CategoryExplorer"),
                ("Ach_13", "Usta Koleksiyoncu", "100 kart eÅŸleÅŸtirmesine ulaÅŸ.", 100, 600, "Ach_CardMatches"),
                ("Ach_14", "GÃ¼nlÃ¼k Oyuncu", "Oyun oturumu gerÃ§ekleÅŸtir.", 1, 100, "Ach_GamesPlayed"),
                ("Ach_15", "Efsanevi Bellek", "Toplam 2000 skora ulaÅŸ.", 2000, 1000, "Ach_HighScores")
            };

            foreach (var item in list)
            {
                var ach = new AchievementData();
                ach.id = item.id;
                ach.title = item.title;
                ach.description = item.desc;
                ach.targetValue = item.target;
                ach.rewardGold = item.gold;
                ach.prefsKey = item.key;
                achievements.Add(ach);
            }
        }

        public void RefreshUI()
        {
            InitializeDefaultAchievements();

            if (contentTransform == null || achievementItemPrefab == null) return;

            // Clear old items (except the prefab!)
            List<GameObject> toDestroy = new List<GameObject>();
            foreach (Transform child in contentTransform)
            {
                if (child.gameObject != achievementItemPrefab)
                {
                    toDestroy.Add(child.gameObject);
                }
            }
            foreach (var go in toDestroy)
            {
                if (!Application.isPlaying) DestroyImmediate(go);
                else Destroy(go);
            }
            spawnedItems.Clear();

            // Spawn new ones
            foreach (var ach in achievements)
            {
                GameObject go = Instantiate(achievementItemPrefab, contentTransform);
                go.SetActive(true); // <--- Make sure the instance is visible!
                
                AchievementItemUI uiItem = go.GetComponent<AchievementItemUI>();
                if (uiItem != null)
                {
                    uiItem.Setup(ach, this);
                    spawnedItems.Add(uiItem);
                }
            }
        }

        public void ClaimReward(AchievementData data)
        {
            bool isClaimed = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(data.prefsKey + "_Claimed"), 0) == 1;
            int currentVal = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(data.prefsKey), 0);

            if (!isClaimed && currentVal >= data.targetValue)
            {
                // Mark as claimed
                PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(data.prefsKey + "_Claimed"), 1);
                
                // Give reward
                int totalGold = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), 100);
                PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), totalGold + data.rewardGold);
                PlayerPrefs.Save();

                // Update Top User Bar
                MainMenuUIManager uiMgr = FindObjectOfType<MainMenuUIManager>();
                if (uiMgr != null)
                {
                    uiMgr.UpdateUserBar();
                }

                Debug.Log($"Achievement Claimed: {data.title}! Reward: {data.rewardGold} Gold.");
            }
        }

        // Global static methods to easily increment progress from anywhere in the game
        public static void AddProgress(string prefsKey, int amount = 1)
        {
            string key = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(prefsKey);
            int current = PlayerPrefs.GetInt(key, 0);
            PlayerPrefs.SetInt(key, current + amount);
            PlayerPrefs.Save();
        }
    }
}
