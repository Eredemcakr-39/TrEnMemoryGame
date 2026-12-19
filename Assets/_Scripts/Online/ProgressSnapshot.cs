using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TrEnMemoryGame.Auth
{
    [Serializable]
    internal sealed class ProgressSnapshot
    {
        [Serializable]
        private struct Entry
        {
            public string key;
            public int number;
            public string text;
        }

        private static readonly string[] TextKeys =
        {
            "PlayerName", "PlayerAvatar", "PlayerDisplayIdV2", "WordPairLanguage", "WordPairSecondLanguage",
            "ActiveBoosterExpiryUtc", "ChestLastReceipt", DailyStreak.HistoryKey
        };

        private static readonly string[] NumberKeys = BuildNumberKeys();
        private static readonly string[] StringKeys = TextKeys.Concat(
            from mode in new[] { "Classic", "TimeAttack", "Competitive" }
            from slot in Enumerable.Range(0, 3)
            select $"Jokers_{mode}_{slot}").ToArray();

        [SerializeField] private int format = 1;
        [SerializeField] private Entry[] values;

        private static string[] BuildNumberKeys()
        {
            var keys = new List<string>
            {
                "TotalGold", "TotalPearls", "PlayerLevel", "PlayerExp", PlayerLevelRewards.ClaimedKey, "CompetitiveScore", "CompetitiveScore_12",
                "CompetitiveScore_16", "CompetitiveScore_20", "ActiveBooster", "PreparedBooster",
                "Joker_ExtraTime", "Joker_Memory", "Joker_Hint", "Joker_AI", "Joker_HalfOpen", "Joker_DoubleScore",
                "Joker_Risk", "Joker_Koruma", "Joker_Protect", "Joker_Protection", "Joker_Radar",
                "Ach_GamesPlayed", "Ach_TimeAttackWins", "Ach_CompetitiveWins", "Ach_FlawlessWins", "Ach_x5Combos",
                "Ach_FastThinker", "Ach_JokerBuys", "Ach_NoJokerWin", "Ach_CardMatches", "Ach_CategoryExplorer",
                "Ach_DaysPlayed", "Ach_LastPlayDay", "Ach_HighScores", "Ach_ClassicWins", "Ach_FullBoardWins", "Ach_GoldPeak",
                "Booster_OpeningRadar", DailyStreak.DayKey, DailyStreak.CountKey, DailyStreak.BestKey,
                DailyStreak.ClaimKey3, DailyStreak.ClaimKey5, DailyStreak.ClaimKey7
            };
            keys.AddRange(Enum.GetValues(typeof(BoosterKind)).Cast<BoosterKind>()
                .Where(kind => kind != BoosterKind.None).Select(BoosterInventory.InventoryKey));
            keys.AddRange(Enumerable.Range(1, 23).Select(index => $"Ach_{index}_Claimed"));
            keys.AddRange(keys.Where(key => key.StartsWith("Ach_", StringComparison.Ordinal) && !key.EndsWith("_Claimed", StringComparison.Ordinal))
                .Select(key => key + "_Claimed").ToArray());
            keys.Add("TotalGold_Claimed");
            keys.Add("CompetitiveScore_Claimed");
            keys.AddRange(WordDeckCatalog.Categories.Select(category => "Ach_PlayedCategory_" + category.Id));
            return keys.Distinct(StringComparer.Ordinal).OrderBy(key => key, StringComparer.Ordinal).ToArray();
        }

        internal bool HasProgress => values.Any(entry => entry.key != "PlayerDisplayIdV2");
        internal string Summary => $"Seviye {Number("PlayerLevel", 1)}  ·  {Number("PlayerExp", 0)} XP\n" +
            $"{Number("TotalGold", 100)} altın  ·  {Number("TotalPearls", 0)} inci  ·  {Number("Ach_GamesPlayed", 0)} oyun";

        private int Number(string key, int fallback)
        {
            foreach (Entry entry in values)
                if (entry.key == key) return entry.number;
            return fallback;
        }

        internal static ProgressSnapshot Read(string account)
        {
            var entries = new List<Entry>();
            foreach (string key in NumberKeys)
            {
                string stored = Scoped(account, key);
                if (PlayerPrefs.HasKey(stored))
                    entries.Add(new Entry { key = key, number = Mathf.Max(0, PlayerPrefs.GetInt(stored)) });
            }
            foreach (string key in StringKeys)
            {
                string stored = Scoped(account, key);
                if (PlayerPrefs.HasKey(stored))
                    entries.Add(new Entry { key = key, text = PlayerPrefs.GetString(stored) });
            }
            return new ProgressSnapshot { values = entries.OrderBy(entry => entry.key, StringComparer.Ordinal).ToArray() };
        }

        internal static bool TryParse(string json, out ProgressSnapshot snapshot)
        {
            snapshot = null;
            if (string.IsNullOrWhiteSpace(json) || json.Length > 65536) return false;
            try
            {
                var data = JsonUtility.FromJson<ProgressSnapshot>(json);
                if (data == null || data.format != 1 || data.values == null) return false;
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (Entry entry in data.values)
                {
                    if (entry.key == null || !seen.Add(entry.key)) return false;
                    if (StringKeys.Contains(entry.key))
                    {
                        if (entry.text == null || entry.text.Length > 8192) return false;
                    }
                    else if (!NumberKeys.Contains(entry.key) || entry.number < 0 ||
                        (entry.key == "PlayerLevel" || entry.key == PlayerLevelRewards.ClaimedKey) && entry.number > 100000 ||
                        entry.key == "PlayerExp" && entry.number > 100000000)
                        return false;
                }
                Array.Sort(data.values, (left, right) => string.CompareOrdinal(left.key, right.key));
                snapshot = data;
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        internal string ToJson() => JsonUtility.ToJson(this);

        internal void Install(string account)
        {
            foreach (string key in NumberKeys) PlayerPrefs.DeleteKey(Scoped(account, key));
            foreach (string key in StringKeys) PlayerPrefs.DeleteKey(Scoped(account, key));
            foreach (Entry entry in values)
            {
                string key = Scoped(account, entry.key);
                if (StringKeys.Contains(entry.key)) PlayerPrefs.SetString(key, entry.text);
                else PlayerPrefs.SetInt(key, entry.number);
            }
        }

        internal void Archive(string account) =>
            PlayerPrefs.SetString(Scoped(account, "ProgressBeforeCloudRestore"), ToJson());

        private static string Scoped(string account, string key) => AuthManager.GetAccountPrefKeyFromEmail(account, key);
    }
}

