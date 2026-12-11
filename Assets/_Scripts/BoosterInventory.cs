using System;
using System.Globalization;
using TrEnMemoryGame.Auth;
using UnityEngine;

public enum BoosterKind
{
    None = 0,
    ExperienceBook = 1,
    GoldPearl = 2,
    VictoryChest = 4,
    MatchPouch = 5,
    MasteryMedal = 6,
    OxygenTank = 7,
    CoralClock = 8,
    TidalShield = 9,
    OctopusInk = 10
}

public static class BoosterInventory
{
    public sealed class Product
    {
        internal Product(string name, int price, string effect)
        {
            Name = name;
            Price = price;
            Effect = effect;
        }

        public string Name { get; }
        public int Price { get; }
        public string Effect { get; }
    }

    private const int DurationSeconds = 600;
    private const string ActiveKey = "ActiveBooster";
    private const string ExpiryKey = "ActiveBoosterExpiryUtc";
    private static readonly Product[] products =
    {
        null,
        new Product("XP Kitabı", 45, "Oyun sonunda kazandığın XP’yi ikiye katlar."),
        new Product("Altın İncisi", 60, "Oyun sonunda kazandığın altını ikiye katlar."),
        null,
        new Product("Zafer Sandığı", 35, "Kazandığın her oyunda 6 ek altın verir. Klasik ve Zamana Karşı."),
        new Product("Eşleşme Kesesi", 40, "Oyun sonunda çift başına 1 ek altın verir. Oyun başına en fazla 12."),
        new Product("Ustalık Rozeti", 30, "Hatasız kazandığın her oyunda 60 ek XP verir. Klasik ve Zamana Karşı."),
        new Product("Oksijen Tüpü", 50, "Her Zamana Karşı oyununa 20 saniye ek süreyle başlatır."),
        new Product("Saat Mercanı", 40, "Zamana Karşı’da ilk 6 eşleşmenin her biri 2 saniye kazandırır."),
        new Product("Akıntı Kalkanı", 35, "İlk yanlış eşleşmede kartlar kapanana kadar kombo süresini durdurur. Klasik ve Zamana Karşı."),
        new Product("Ahtapot Mürekkebi", 35, "İlk iki yanlış eşleşmenin kartları 0,65 saniye daha açık kalır. Klasik ve Zamana Karşı.")
    };

    public static Product GetProduct(BoosterKind kind)
    {
        int index = (int)kind;
        return index >= 0 && index < products.Length ? products[index] : null;
    }

    private static string AccountKey(string key) => AuthManager.GetAccountPrefKey(key);
    internal static string InventoryKey(BoosterKind kind) => "Booster_" + kind;
    private static string StockKey(BoosterKind kind) => AccountKey(InventoryKey(kind));
    internal static int GetStock(BoosterKind kind) => Mathf.Max(0, PlayerPrefs.GetInt(StockKey(kind)));

    internal static BoosterKind GetActive(out int remainingSeconds)
    {
        remainingSeconds = 0;
        var kind = (BoosterKind)PlayerPrefs.GetInt(AccountKey(ActiveKey));
        if (GetProduct(kind) == null ||
            !long.TryParse(PlayerPrefs.GetString(AccountKey(ExpiryKey)), NumberStyles.None, CultureInfo.InvariantCulture, out long expiry))
            return BoosterKind.None;

        long remaining = expiry - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (remaining <= 0) return BoosterKind.None;
        remainingSeconds = (int)Math.Min(remaining, DurationSeconds);
        return kind;
    }

    internal static string FormatRemaining(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

    internal static bool SupportsMode(BoosterKind kind, string mode)
    {
        if (GetProduct(kind) == null) return false;
        switch (kind)
        {
            case BoosterKind.OxygenTank:
            case BoosterKind.CoralClock:
                return mode == "TimeAttack";
            case BoosterKind.VictoryChest:
            case BoosterKind.MasteryMedal:
            case BoosterKind.TidalShield:
            case BoosterKind.OctopusInk:
                return mode == "Classic" || mode == "TimeAttack";
            default:
                return mode == "Classic" || mode == "TimeAttack" || mode == "Competitive";
        }
    }

    internal static BoosterKind ActiveForGame(string mode)
    {
        BoosterKind active = GetActive(out _);
        return SupportsMode(active, mode) ? active : BoosterKind.None;
    }

    internal static bool TryBuy(BoosterKind kind)
    {
        Product product = GetProduct(kind);
        if (product == null) return false;
        string goldKey = AccountKey("TotalGold");
        int balance = PlayerPrefs.GetInt(goldKey, 100);
        int stock = GetStock(kind);
        if (balance < product.Price || stock == int.MaxValue) return false;

        PlayerPrefs.SetInt(goldKey, balance - product.Price);
        PlayerPrefs.SetInt(StockKey(kind), stock + 1);
        PlayerPrefs.Save();
        return true;
    }

    internal static bool TryActivate(BoosterKind kind)
    {
        if (GetProduct(kind) == null || GetActive(out _) != BoosterKind.None) return false;
        int stock = GetStock(kind);
        if (stock == 0) return false;

        long expiry = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + DurationSeconds;
        PlayerPrefs.SetInt(StockKey(kind), stock - 1);
        PlayerPrefs.SetInt(AccountKey(ActiveKey), (int)kind);
        PlayerPrefs.SetString(AccountKey(ExpiryKey), expiry.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
        return true;
    }

    internal static void RefundRetiredRadar()
    {
        string radarKey = AccountKey("Booster_OpeningRadar");
        string preparedKey = AccountKey("PreparedBooster");
        if (!PlayerPrefs.HasKey(radarKey) && !PlayerPrefs.HasKey(preparedKey)) return;

        int stock = Mathf.Max(0, PlayerPrefs.GetInt(radarKey));
        string goldKey = AccountKey("TotalGold");
        long balance = PlayerPrefs.GetInt(goldKey, 100) + (long)stock * 24;
        if (stock > 0) PlayerPrefs.SetInt(goldKey, (int)Math.Min(balance, int.MaxValue));
        PlayerPrefs.DeleteKey(radarKey);
        PlayerPrefs.DeleteKey(preparedKey);
        PlayerPrefs.Save();
    }
}