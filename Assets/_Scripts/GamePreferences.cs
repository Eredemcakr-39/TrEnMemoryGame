using TrEnMemoryGame.Auth;
using UnityEngine;

internal enum WordLanguage
{
    English,
    French,
    German,
    Spanish,
    Turkish
}

internal readonly struct WordLanguagePair
{
    internal static readonly WordLanguagePair Default = new WordLanguagePair(WordLanguage.English, WordLanguage.Turkish);

    internal readonly WordLanguage First;
    internal readonly WordLanguage Second;

    internal WordLanguagePair(WordLanguage first, WordLanguage second)
    {
        First = first;
        Second = second;
    }

    internal bool IsEnglishTurkish =>
        (First == WordLanguage.English && Second == WordLanguage.Turkish) ||
        (First == WordLanguage.Turkish && Second == WordLanguage.English);

    internal string Caption => $"{GamePreferences.Code(First)} – {GamePreferences.Code(Second)}";
}

internal static class GamePreferences
{
    private const string FirstLanguageKey = "WordPairLanguage";
    private const string SecondLanguageKey = "WordPairSecondLanguage";

    internal static WordLanguagePair LanguagePair
    {
        get
        {
            WordLanguage first = ReadLanguage(FirstLanguageKey, WordLanguage.English);
            WordLanguage second = ReadLanguage(SecondLanguageKey, WordLanguage.Turkish);
            if (first == second)
                second = first == WordLanguage.Turkish ? WordLanguage.English : WordLanguage.Turkish;
            return new WordLanguagePair(first, second);
        }
    }

    internal static void SaveLanguages(WordLanguagePair pair)
    {
        if (pair.First == pair.Second) return;
        PlayerPrefs.SetString(AuthManager.GetAccountPrefKey(FirstLanguageKey), Code(pair.First).ToLowerInvariant());
        PlayerPrefs.SetString(AuthManager.GetAccountPrefKey(SecondLanguageKey), Code(pair.Second).ToLowerInvariant());
        PlayerPrefs.Save();
    }

    private static WordLanguage ReadLanguage(string key, WordLanguage fallback)
    {
        switch (PlayerPrefs.GetString(AuthManager.GetAccountPrefKey(key)))
        {
            case "tr": return WordLanguage.Turkish;
            case "en": return WordLanguage.English;
            case "fr": return WordLanguage.French;
            case "de": return WordLanguage.German;
            case "es": return WordLanguage.Spanish;
            default: return fallback;
        }
    }

    internal static string Code(WordLanguage language)
    {
        switch (language)
        {
            case WordLanguage.Turkish: return "TR";
            case WordLanguage.French: return "FR";
            case WordLanguage.German: return "DE";
            case WordLanguage.Spanish: return "ES";
            default: return "EN";
        }
    }

    internal static string Name(WordLanguage language)
    {
        switch (language)
        {
            case WordLanguage.Turkish: return "TÜRKÇE";
            case WordLanguage.French: return "FRANSIZCA";
            case WordLanguage.German: return "ALMANCA";
            case WordLanguage.Spanish: return "İSPANYOLCA";
            default: return "İNGİLİZCE";
        }
    }
}
