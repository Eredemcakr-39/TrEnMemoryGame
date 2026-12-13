using TrEnMemoryGame.Auth;
using UnityEngine;

internal static class CompetitiveScores
{
    internal static int NormalizeCardCount(int count) => count == 16 || count == 20 ? count : 12;

    private static string ScoreKey(int cardCount) => "CompetitiveScore_" + NormalizeCardCount(cardCount);

    internal static int ReadBest(string account, int cardCount) =>
        PlayerPrefs.GetInt(AuthManager.GetAccountPrefKeyFromEmail(account, ScoreKey(cardCount)), 0);

    internal static int ReadLegacyBest() =>
        PlayerPrefs.GetInt(AuthManager.GetAccountPrefKey("CompetitiveScore"), 0);

    /// <summary>Aktif hesabın tüm kart sayılarındaki (ve eski kayıttaki) en yüksek rekabetçi skoru.</summary>
    internal static int ReadBestOverall()
    {
        int best = ReadLegacyBest();
        foreach (int count in new[] { 12, 16, 20 })
            best = Mathf.Max(best, PlayerPrefs.GetInt(AuthManager.GetAccountPrefKey(ScoreKey(count)), 0));
        return best;
    }

    internal static void Record(int cardCount, int score)
    {
        string key = AuthManager.GetAccountPrefKey(ScoreKey(cardCount));
        if (score <= PlayerPrefs.GetInt(key, 0)) return;
        PlayerPrefs.SetInt(key, score);
        PlayerPrefs.Save();
    }
}
