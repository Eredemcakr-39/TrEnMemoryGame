using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class GameSummaryView : MonoBehaviour
    {
        private sealed class WordRow
        {
            public RectTransform root;
            public TextMeshProUGUI first;
            public TextMeshProUGUI second;
        }

        private readonly List<WordRow> wordRows = new List<WordRow>();
        private TextMeshProUGUI pairCount;
        private TextMeshProUGUI experienceValue;
        private TextMeshProUGUI experienceLabel;
        private TextMeshProUGUI goldValue;
        private TextMeshProUGUI goldLabel;
        private TextMeshProUGUI scoreValue;
        private TextMeshProUGUI reviewTitle;
        private TextMeshProUGUI firstHeading;
        private TextMeshProUGUI secondHeading;
        private GameObject scoreBar;
        private GameObject emptyReview;
        private RectTransform wordsPanel;
        private ScrollRect review;
        private RectTransform wordTemplate;

        private void Bind()
        {
            if (review != null) return;

            pairCount = Label(transform, "Rewards/Pairs/Value");
            experienceValue = Label(transform, "Rewards/Experience/Value");
            experienceLabel = Label(transform, "Rewards/Experience/Label");
            goldValue = Label(transform, "Rewards/Gold/Value");
            goldLabel = Label(transform, "Rewards/Gold/Label");
            scoreBar = transform.Find("Score").gameObject;
            scoreValue = Label(scoreBar.transform, "Value");
            wordsPanel = (RectTransform)transform.Find("Words");
            reviewTitle = Label(wordsPanel, "Heading");
            firstHeading = Label(wordsPanel, "Column Headings/Turkish");
            secondHeading = Label(wordsPanel, "Column Headings/English");
            emptyReview = transform.Find("Words/Empty").gameObject;
            review = transform.Find("Words/Scroll").GetComponent<ScrollRect>();
            wordTemplate = (RectTransform)review.content.Find("Word Row Template");
        }

        public void Show(int matches, int experience, int gold, int? score, IReadOnlyList<LevelData.WordPair> playedPairs,
            bool doubledExperience = false, bool doubledGold = false, bool masteryBonus = false, bool bonusGold = false,
            bool comboExperience = false, bool comboGold = false)
        {
            var languages = new WordLanguagePair(WordLanguage.Turkish, WordLanguage.English);
            Show(matches, experience, gold, score, playedPairs, languages, null, doubledExperience, doubledGold,
                masteryBonus, bonusGold, comboExperience, comboGold);
        }

        internal void Show(int matches, int experience, int gold, int? score, IReadOnlyList<LevelData.WordPair> playedPairs,
            WordLanguagePair languages, TMP_FontAsset wordFont, bool doubledExperience = false, bool doubledGold = false, bool masteryBonus = false, bool bonusGold = false,
            bool comboExperience = false, bool comboGold = false, int boards = 0, bool newRecord = false, int streakGold = 0)
        {
            Bind();
            pairCount.text = matches.ToString();
            experienceValue.text = $"+{experience}";
            experienceLabel.text = RewardLabel("XP", doubledExperience, masteryBonus, comboExperience);
            goldValue.text = gold.ToString();
            goldLabel.text = streakGold > 0 ? $"SERİ +{streakGold}" : doubledGold ? "2×" : comboGold ? "KOMBO" : bonusGold ? "BONUS" : "";
            scoreBar.SetActive(score.HasValue);
            wordsPanel.anchorMax = new Vector2(1f, score.HasValue ? .661f : .749f);
            if (score.HasValue)
            {
                scoreValue.text = score.Value.ToString("N0", AchievementPanelView.Turkish);
                var caption = scoreBar.transform.Find("Label")?.GetComponent<TMP_Text>();
                if (caption != null) caption.text = newRecord ? "YENİ REKOR" : "SKOR";
            }

            int count = playedPairs?.Count ?? 0;
            reviewTitle.text = score.HasValue
                ? $"{boards} TAHTA  ·  {count} KELİME ÇİFTİ"
                : $"OYUNDAKİ KELİMELER  ·  {count}";
            firstHeading.text = GamePreferences.Name(languages.First);
            secondHeading.text = GamePreferences.Name(languages.Second);
            emptyReview.SetActive(count == 0);
            for (int index = 0; index < count; index++)
            {
                if (index == wordRows.Count) wordRows.Add(CreateRow(index));

                var row = wordRows[index];
                row.first.text = WordDeckCatalog.Translate(playedPairs[index], languages.First);
                row.second.text = WordDeckCatalog.Translate(playedPairs[index], languages.Second);
                if (wordFont != null)
                {
                    row.first.font = wordFont;
                    row.second.font = wordFont;
                }
                row.root.gameObject.SetActive(true);
            }

            for (int index = count; index < wordRows.Count; index++)
                wordRows[index].root.gameObject.SetActive(false);

            review.StopMovement();
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(review.content);
            review.verticalNormalizedPosition = 1f;
        }

        private WordRow CreateRow(int index)
        {
            var rect = Instantiate(wordTemplate, review.content, false);
            rect.name = $"Word Pair {index + 1}";
            if (index % 2 == 1) rect.GetComponent<Image>().color = new Color32(235, 252, 253, 242);
            return new WordRow { root = rect, first = Label(rect, "Turkish"), second = Label(rect, "English") };
        }

        private static string RewardLabel(string name, bool doubled, bool bonus, bool combo)
        {
            if (doubled) return name + " · 2x";
            if (combo) return name + " · KOMBO";
            return bonus ? name + " · BONUS" : name;
        }

        private static TextMeshProUGUI Label(Transform root, string path) => root.Find(path).GetComponent<TextMeshProUGUI>();
    }
}