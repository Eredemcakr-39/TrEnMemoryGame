using System;
using TrEnMemoryGame.Auth;
using TrEnMemoryGame.UI;
using UnityEngine;

internal static class PlayerLevelRewards
{
    internal const string ClaimedKey = "PlayerLevelRewardsClaimed";

    internal readonly struct Reward
    {
        internal readonly int Gold;
        internal readonly string ItemKey;
        internal readonly string ItemName;
        internal readonly int Quantity;

        internal Reward(int gold, string itemKey, string itemName, int quantity = 1)
        {
            Gold = gold;
            ItemKey = itemKey;
            ItemName = itemName;
            Quantity = quantity;
        }

        internal string ItemLabel => IsPearl ? $"+{Quantity}" : $"+{Quantity} {ItemName}";
        internal bool IsPearl => ItemKey == "TotalPearls";
    }

    internal static int NextUnclaimed => Math.Max(1, Math.Min(100000,
        PlayerPrefs.GetInt(AuthManager.GetAccountPrefKey(ClaimedKey), 1))) + 1;

    internal static Reward ForLevel(int level)
    {
        int gold = 50 + Mathf.Min(level, 100000) * 25;
        if (level % 10 == 0) return new Reward(gold, "TotalPearls", "inci", 2);
        if (level % 5 == 0)
            return new Reward(gold, BoosterInventory.InventoryKey(BoosterKind.ExperienceBook),
                BoosterInventory.GetProduct(BoosterKind.ExperienceBook).Name);
        if (level % 2 == 0) return new Reward(gold, "Joker_Memory", "Tümünü Aç");
        return new Reward(gold, "Joker_AI", "Yapay Zekâ Eşleşmesi");
    }

    internal static bool TryClaim(int level, out Reward reward)
    {
        reward = default;
        if (level != NextUnclaimed || level > PlayerProgress.Level || level > 100000) return false;

        reward = ForLevel(level);
        int balance = AddBalance("TotalGold", reward.Gold, 100);
        AddBalance(reward.ItemKey, reward.Quantity, 0);
        PlayerPrefs.SetInt(AuthManager.GetAccountPrefKey(ClaimedKey), level);
        AchievementManager.RecordGoldBalance(balance);
        PlayerPrefs.Save();
        return true;
    }

    private static int AddBalance(string key, int amount, int fallback)
    {
        string accountKey = AuthManager.GetAccountPrefKey(key);
        int current = Math.Max(0, PlayerPrefs.GetInt(accountKey, fallback));
        int updated = (int)Math.Min(int.MaxValue, (long)current + amount);
        PlayerPrefs.SetInt(accountKey, updated);
        return updated;
    }
}

