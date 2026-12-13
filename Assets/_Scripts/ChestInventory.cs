using System;
using TrEnMemoryGame.Auth;
using UnityEngine;

public static class ChestInventory
{
    private const string LastReceiptKey = "ChestLastReceipt";

    [Serializable]
    public sealed class Receipt
    {
        public string chest;
        public int rarity;
        public int chance;
        public string[] rewards;
    }

    public static int Balance => PlayerPrefs.GetInt(AuthManager.GetAccountPrefKey("TotalGold"), 100);

    public static bool TryOpen(ChestCatalog.Definition chest, out Receipt receipt, out int balanceAfterCharge)
    {
        string goldKey = AuthManager.GetAccountPrefKey("TotalGold");
        int balance = PlayerPrefs.GetInt(goldKey, 100);
        receipt = null;
        balanceAfterCharge = balance;
        if (balance < chest.Price) return false;

        int rarity = chest.Pick(UnityEngine.Random.Range(0, 100));
        var outcome = chest.Outcomes[rarity];
        balanceAfterCharge = balance - chest.Price;
        receipt = new Receipt
        {
            chest = chest.Id,
            rarity = rarity,
            chance = outcome.Probability,
            rewards = outcome.Describe()
        };

        // The animation is presentation only. Closing it cannot discard or grant the prize twice.
        PlayerPrefs.SetInt(goldKey, AddClamped(balanceAfterCharge, outcome.Gold));
        TrEnMemoryGame.UI.AchievementManager.RecordGoldBalance(PlayerPrefs.GetInt(goldKey));
        foreach (var item in outcome.Items)
        {
            string key = AuthManager.GetAccountPrefKey(item.StockKey);
            PlayerPrefs.SetInt(key, AddClamped(PlayerPrefs.GetInt(key), item.Quantity));
        }
        PlayerPrefs.SetString(AuthManager.GetAccountPrefKey(LastReceiptKey), JsonUtility.ToJson(receipt));
        PlayerPrefs.Save();
        return true;
    }

    public static Receipt ReadLastReceipt()
    {
        string saved = PlayerPrefs.GetString(AuthManager.GetAccountPrefKey(LastReceiptKey), "");
        if (string.IsNullOrEmpty(saved)) return null;
        try
        {
            Receipt receipt = JsonUtility.FromJson<Receipt>(saved);
            return receipt?.rewards != null && receipt.rewards.Length > 0 &&
                receipt.rarity >= 0 && receipt.rarity < ChestCatalog.RarityNames.Length ? receipt : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static int AddClamped(int value, int amount) => (int)Math.Min((long)value + amount, int.MaxValue);
}