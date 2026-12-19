using TrEnMemoryGame.Auth;
using UnityEngine;

/// <summary>Hesaba özel seviye ve XP kaydı.</summary>
internal static class PlayerProgress
{
    private const string LevelKey = "PlayerLevel";
    private const string ExperienceKey = "PlayerExp";
    private const string LegacyMigratedKey = "PlayerProgressLegacyMigrated";

    // Only the visual transition is transient. XP is saved before leaving the game.
    private static string pendingAccount;
    private static int previousLevel;
    private static int previousXp;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearAnimation() => pendingAccount = null;

    internal static bool TakeAnimationStart(out int level, out int xp)
    {
        level = previousLevel;
        xp = previousXp;
        bool samePlayer = pendingAccount == AuthManager.GetAccountPrefKey(ExperienceKey);
        pendingAccount = null;
        return samePlayer;
    }

    internal static int Level
    {
        get { MigrateLegacy(); return Mathf.Max(1, PlayerPrefs.GetInt(AuthManager.GetAccountPrefKey(LevelKey), 1)); }
    }

    internal static int Experience
    {
        get { MigrateLegacy(); return Mathf.Max(0, PlayerPrefs.GetInt(AuthManager.GetAccountPrefKey(ExperienceKey), 0)); }
    }

    internal static int RequiredFor(int level) => Mathf.Max(1, level) * 100;

    /// <summary>XP ekler, gerekirse seviye atlatır ve kaydeder.</summary>
    internal static void AddExperience(int amount)
    {
        int level = Level;
        int experience = Experience;
        pendingAccount = AuthManager.GetAccountPrefKey(ExperienceKey);
        previousLevel = level;
        previousXp = experience;
        experience += Mathf.Max(0, amount);
        int needed = RequiredFor(level);
        while (experience >= needed)
        {
            experience -= needed;
            level++;
            needed = RequiredFor(level);
        }

        PlayerPrefs.SetInt(AuthManager.GetAccountPrefKey(LevelKey), level);
        PlayerPrefs.SetInt(AuthManager.GetAccountPrefKey(ExperienceKey), experience);
        PlayerPrefs.Save();
    }

    // Eski sürümler seviye/XP'yi tüm hesaplar için ortak tutuyordu.
    // Bu ilerleme bir kez, güncellemeden sonra oyuna giren ilk hesaba aktarılır.
    private static void MigrateLegacy()
    {
        if (PlayerPrefs.GetInt(LegacyMigratedKey, 0) == 1) return;
        string levelKey = AuthManager.GetAccountPrefKey(LevelKey);
        if (levelKey == LevelKey) return; // Henüz hesap yok; global anahtar zaten kullanılacak.

        PlayerPrefs.SetInt(LegacyMigratedKey, 1);
        if (PlayerPrefs.HasKey(LevelKey) && !PlayerPrefs.HasKey(levelKey))
        {
            PlayerPrefs.SetInt(levelKey, PlayerPrefs.GetInt(LevelKey, 1));
            PlayerPrefs.SetInt(AuthManager.GetAccountPrefKey(ExperienceKey), PlayerPrefs.GetInt(ExperienceKey, 0));
        }
        PlayerPrefs.Save();
    }
}
