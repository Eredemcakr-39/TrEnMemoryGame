using System;
using System.Collections.Generic;
using TrEnMemoryGame.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public enum AchievementCategory { Play, Mastery, Collection }

    [Serializable]
    public class AchievementData
    {
        public string id;
        public string title;
        public string description;
        public int targetValue;
        public int rewardGold;
        public string prefsKey;
        public Sprite icon;
        public AchievementCategory category;
        public string iconId;
    }

    public class AchievementManager : MonoBehaviour
    {
        public List<AchievementData> achievements = new List<AchievementData>();
        public Transform contentTransform;
        [SerializeField] private AchievementPanelView view;

        private readonly List<AchievementItemUI> items = new List<AchievementItemUI>();
        private AchievementIconCatalog iconCatalog;
        private int currentFilter;
        private bool bound;

        private void OnEnable() => RefreshUI();

        internal Sprite GetIcon(AchievementData data)
        {
            if (data.icon != null) return data.icon;
            LoadIconCatalog();
            return iconCatalog != null ? iconCatalog.GetIcon(string.IsNullOrEmpty(data.iconId) ? data.id : data.iconId) : null;
        }

        private void LoadIconCatalog()
        {
            if (iconCatalog == null) iconCatalog = Resources.Load<AchievementIconCatalog>("AchievementIconCatalog");
        }

        private void ClosePanel()
        {
            var menu = GetComponentInParent<MainMenuUIManager>();
            if (menu != null) menu.CloseAchievements();
            else gameObject.SetActive(false);
        }

        public void RefreshUI()
        {
            if (view == null || contentTransform == null) return;
            if (!bound)
            {
                view.Bind(SelectFilter, ClosePanel);
                foreach (var row in contentTransform.GetComponentsInChildren<AchievementItemUI>(true))
                {
                    var definition = achievements.Find(entry => entry != null && entry.id == row.AchievementId);
                    if (definition == null)
                    {
                        row.gameObject.SetActive(false);
                        continue;
                    }

                    row.Setup(definition, this);
                    items.Add(row);
                }
                bound = true;
            }

            UpdateVisibleItems();
        }

        private void SelectFilter(int filter)
        {
            currentFilter = filter;
            UpdateVisibleItems();
            view.ScrollToTop();
        }

        private void UpdateVisibleItems()
        {
            int completed = 0;
            int visible = 0;
            foreach (var item in items)
            {
                item.UpdateUI();
                bool show = currentFilter == 0 || currentFilter == (int)item.Data.category + 1;
                item.gameObject.SetActive(show);
                if (!show) continue;

                visible++;
                if (IsClaimed(item.Data) || GetProgress(item.Data) >= item.Data.targetValue)
                    completed++;
            }

            view.UpdateSummary(completed, visible, currentFilter);
        }

        internal static int GetProgress(AchievementData data)
        {
            int progress = PlayerPrefs.GetInt(AuthManager.GetAccountPrefKey(data.prefsKey), data.prefsKey == "TotalGold" ? 100 : 0);
            if (data.prefsKey == "TotalGold")
                progress = RecordGoldBalance(progress);
            if (data.prefsKey == "CompetitiveScore")
                progress = Mathf.Max(progress, CompetitiveScores.ReadBestOverall());
            if (data.id == "Ach_15")
                progress = Mathf.Max(progress, PlayerPrefs.GetInt(AuthManager.GetAccountPrefKey("Ach_HighScores"), 0));
            return Mathf.Clamp(progress, 0, data.targetValue);
        }

        internal static bool IsClaimed(AchievementData data)
        {
            if (PlayerPrefs.GetInt(AuthManager.GetAccountPrefKey(data.id + "_Claimed"), 0) == 1) return true;

            // Old shared flags cannot identify which tier was collected. Reserve each flag for the earliest tier.
            string legacyKey = data.prefsKey;
            switch (data.id)
            {
                case "Ach_15": legacyKey = "Ach_HighScores"; break;
                case "Ach_2": case "Ach_13": case "Ach_14":
                case "Ach_16": case "Ach_17": case "Ach_18": case "Ach_19": case "Ach_20":
                case "Ach_21": case "Ach_22": case "Ach_23":
                    return false;
            }

            return PlayerPrefs.GetInt(AuthManager.GetAccountPrefKey(legacyKey + "_Claimed"), 0) == 1;
        }

        public void ClaimReward(AchievementData data)
        {
            if (data == null || IsClaimed(data) || GetProgress(data) < data.targetValue) return;

            PlayerPrefs.SetInt(AuthManager.GetAccountPrefKey(data.id + "_Claimed"), 1);
            string goldKey = AuthManager.GetAccountPrefKey("TotalGold");
            int newBalance = PlayerPrefs.GetInt(goldKey, 100) + data.rewardGold;
            PlayerPrefs.SetInt(goldKey, newBalance);
            RecordGoldBalance(newBalance);
            PlayerPrefs.Save();

            var menu = GetComponentInParent<MainMenuUIManager>();
            if (menu != null) menu.ShowAchievementRewardFeedback();
            if (view != null) UpdateVisibleItems();
        }

        /// <summary>
        /// Altın bakiyesinin ulaştığı en yüksek değeri saklar; böylece altın harcamak
        /// altın başarımının ilerlemesini geri düşürmez. Kaydedilen zirveyi döndürür.
        /// </summary>
        internal static int RecordGoldBalance(int balance)
        {
            string key = AuthManager.GetAccountPrefKey("Ach_GoldPeak");
            int peak = PlayerPrefs.GetInt(key, 0);
            if (balance <= peak) return peak;
            PlayerPrefs.SetInt(key, balance);
            return balance;
        }

        public static void AddProgress(string prefsKey, int amount = 1)
        {
            Increment(prefsKey, amount);
            PlayerPrefs.Save();
        }

        private static void Increment(string prefsKey, int amount = 1)
        {
            string key = AuthManager.GetAccountPrefKey(prefsKey);
            PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) + amount);
        }

        internal static void RecordCompletedGame(string mode, string category, bool won, bool usedJoker, int mistakes)
        {
            Increment("Ach_GamesPlayed");
            if (won)
            {
                if (mistakes == 0) Increment("Ach_FlawlessWins");
                if (!usedJoker) Increment("Ach_NoJokerWin");
                if (mode == "TimeAttack") Increment("Ach_TimeAttackWins");
                if (mode == "Classic") Increment("Ach_ClassicWins");
            }

            if (WordDeckCatalog.CategoryIndex(category) >= 0)
            {
                string categoryKey = AuthManager.GetAccountPrefKey("Ach_PlayedCategory_" + category);
                if (!PlayerPrefs.HasKey(categoryKey))
                {
                    PlayerPrefs.SetInt(categoryKey, 1);
                    Increment("Ach_CategoryExplorer");
                }
            }

            string lastDayKey = AuthManager.GetAccountPrefKey("Ach_LastPlayDay");
            int today = (int)(DateTime.Today.Ticks / TimeSpan.TicksPerDay);
            if (today > PlayerPrefs.GetInt(lastDayKey, 0))
            {
                PlayerPrefs.SetInt(lastDayKey, today);
                Increment("Ach_DaysPlayed");
            }

            PlayerPrefs.Save();
        }

        internal static void RecordCompletedBoard(string mode, int cards, float seconds)
        {
            if (mode == "Competitive") Increment("Ach_CompetitiveWins");
            if (cards == 20) Increment("Ach_FullBoardWins");
            if (seconds >= 0f && seconds < 30f) Increment("Ach_FastThinker");
            PlayerPrefs.Save();
        }
    }
}

