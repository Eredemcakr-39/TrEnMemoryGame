using TrEnMemoryGame.Auth;
using UnityEngine;

internal static class PearlWallet
{
    internal const int CompetitiveEntryCost = 1;
    private const string BalanceKey = "TotalPearls";

    internal static int Balance => ReadBalance(AuthManager.GetAccountPrefKey(BalanceKey));
    internal static bool CanEnterCompetitive => Balance >= CompetitiveEntryCost;

    internal static bool TryBuy(int quantity, int goldPrice)
    {
        if (quantity <= 0 || goldPrice <= 0) return false;

        string goldKey = AuthManager.GetAccountPrefKey("TotalGold");
        string pearlKey = AuthManager.GetAccountPrefKey(BalanceKey);
        int gold = PlayerPrefs.GetInt(goldKey, 100);
        int pearls = ReadBalance(pearlKey);
        if (gold < goldPrice || pearls > int.MaxValue - quantity) return false;

        PlayerPrefs.SetInt(goldKey, gold - goldPrice);
        PlayerPrefs.SetInt(pearlKey, pearls + quantity);
        PlayerPrefs.Save();
        return true;
    }

    internal static bool TrySpendCompetitiveEntry()
    {
        string key = AuthManager.GetAccountPrefKey(BalanceKey);
        int balance = ReadBalance(key);
        if (balance < CompetitiveEntryCost) return false;

        PlayerPrefs.SetInt(key, balance - CompetitiveEntryCost);
        PlayerPrefs.Save();
        return true;
    }

    private static int ReadBalance(string key) => Mathf.Max(0, PlayerPrefs.GetInt(key, 0));
}
