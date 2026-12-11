using System;
using System.Collections.Generic;
using UnityEngine;

internal static class WordDeckCatalog
{
    internal const string MixedCategory = "Karisik";
    internal static readonly string[] Levels = { "A1", "A2", "B1", "B2", "C1" };
    internal static readonly (string Id, string Name)[] Categories =
    {
        (MixedCategory, "Karışık"),
        ("Hayvanlar", "Hayvanlar"),
        ("Bitkiler", "Bitkiler"),
        ("Yiyecekler", "Yiyecekler"),
        ("EvEsyalari", "Ev ve Eşyalar"),
        ("Ulasim", "Ulaşım"),
        ("Meslekler", "Meslekler"),
        ("Spor", "Spor"),
        ("DogaVeHava", "Doğa ve Hava")
    };

    internal static int CategoryIndex(string id) => Array.FindIndex(Categories, category => category.Id == id);
    internal static string NormalizeCategory(string id) => CategoryIndex(id) >= 0 ? id : MixedCategory;

    internal static List<LevelData.WordPair> Load(string category, string level, WordLanguagePair languages)
    {
        if (Array.IndexOf(Levels, level) < 0) level = Levels[0];
        category = NormalizeCategory(category);

        var pairs = new List<LevelData.WordPair>();
        var displayedWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var candidate in Categories)
        {
            if (category != MixedCategory && candidate.Id != category) continue;

            TextAsset asset = Resources.Load<TextAsset>("Categories/" + candidate.Id);
            if (asset == null) continue;

            GameManager.CategoryDataList deck;
            try
            {
                deck = JsonUtility.FromJson<GameManager.CategoryDataList>(asset.text);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning($"Kelime destesinin biçimi geçersiz: {candidate.Id}");
                continue;
            }
            if (deck?.wordPairs == null) continue;

            foreach (var pair in deck.wordPairs)
            {
                if (pair == null) continue;
                if ((string.IsNullOrEmpty(pair.level) ? Levels[0] : pair.level) != level) continue;

                string first = Translate(pair, languages.First);
                string second = Translate(pair, languages.Second);
                if (first.Length == 0 || second.Length == 0 || displayedWords.Contains(first) || displayedWords.Contains(second))
                    continue;

                displayedWords.Add(first);
                displayedWords.Add(second);
                pairs.Add(pair);
            }
        }
        return pairs;
    }

    internal static string Translate(LevelData.WordPair pair, WordLanguage language)
    {
        string value;
        switch (language)
        {
            case WordLanguage.Turkish: value = pair.turkishWord; break;
            case WordLanguage.French: value = pair.frenchWord; break;
            case WordLanguage.German: value = pair.germanWord; break;
            case WordLanguage.Spanish: value = pair.spanishWord; break;
            default: value = pair.englishWord; break;
        }
        return value?.Trim() ?? string.Empty;
    }
}
