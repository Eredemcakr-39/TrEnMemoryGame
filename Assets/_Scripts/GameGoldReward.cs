using System.Collections.Generic;
using TrEnMemoryGame.Auth;
using UnityEngine;

internal static class GameGoldReward
{
    private static readonly Dictionary<string, int> pendingGoldStarts = new Dictionary<string, int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPendingGold() => pendingGoldStarts.Clear();

    internal static int Award(int matches, bool won, bool doubled = false, int bonus = 0)
    {
        if (matches <= 0) return 0;

        int reward = ((won ? 5 : 3) + Mathf.Min(matches, 20)) * (doubled ? 2 : 1) + bonus;
        string key = AuthManager.GetAccountPrefKey("TotalGold");
        int previousBalance = PlayerPrefs.GetInt(key, 100);
        if (!pendingGoldStarts.ContainsKey(key)) pendingGoldStarts.Add(key, previousBalance);

        PlayerPrefs.SetInt(key, previousBalance + reward);
        TrEnMemoryGame.UI.AchievementManager.RecordGoldBalance(previousBalance + reward);
        PlayerPrefs.Save();
        return reward;
    }

    internal static bool TakeAnimationStart(out int balance)
    {
        string key = AuthManager.GetAccountPrefKey("TotalGold");
        if (!pendingGoldStarts.TryGetValue(key, out balance)) return false;
        pendingGoldStarts.Remove(key);
        return true;
    }
}
