using System;
using System.Collections.Generic;
using UnityEngine;

internal static class WordDeckCatalog
{
    private static readonly string[] Levels = { "A1", "A2", "B1", "B2", "C1" };
    private static readonly string[] Categories = { "Karisik", "Hayvanlar", "Yiyecekler", "Bitkiler" };

    public static List<LevelData.WordPair> Load(string category, string level)
    {
        if (Array.IndexOf(Levels, level) < 0) level = "A1";
        if (Array.IndexOf(Categories, category) < 0) category = "Karisik";

        var pairs = new List<LevelData.WordPair>();
        var turkish = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var english = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string categoryName in Categories)
        {
            if (category != "Karisik" && categoryName != category) continue;

            TextAsset asset = Resources.Load<TextAsset>("Categories/" + categoryName);
            if (asset == null) continue;

            GameManager.CategoryDataList data;
            try
            {
                data = JsonUtility.FromJson<GameManager.CategoryDataList>(asset.text);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning($"Kelime destesinin biçimi geçersiz: {categoryName}");
                continue;
            }
            if (data?.wordPairs == null) continue;

            foreach (var pair in data.wordPairs)
            {
                if (pair == null || string.IsNullOrWhiteSpace(pair.turkishWord) ||
                    string.IsNullOrWhiteSpace(pair.englishWord)) continue;
                if ((string.IsNullOrEmpty(pair.level) ? "A1" : pair.level) != level) continue;
                string turkishWord = pair.turkishWord.Trim();
                string englishWord = pair.englishWord.Trim();
                if (turkish.Contains(turkishWord) || english.Contains(englishWord)) continue;
                turkish.Add(turkishWord);
                english.Add(englishWord);
                pair.turkishWord = turkishWord;
                pair.englishWord = englishWord;
                pairs.Add(pair);
            }
        }
        return pairs;
    }
}
