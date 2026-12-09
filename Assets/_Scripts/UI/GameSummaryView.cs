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
            public TextMeshProUGUI turkish;
            public TextMeshProUGUI english;
        }

        private readonly List<WordRow> wordRows = new List<WordRow>();
        private TextMeshProUGUI pairCount;
        private TextMeshProUGUI experienceValue;
        private TextMeshProUGUI experienceLabel;
        private TextMeshProUGUI goldValue;
        private TextMeshProUGUI goldLabel;
        private TextMeshProUGUI scoreValue;
        private TextMeshProUGUI reviewTitle;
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
            emptyReview = transform.Find("Words/Empty").gameObject;
            review = transform.Find("Words/Scroll").GetComponent<ScrollRect>();
            wordTemplate = (RectTransform)review.content.Find("Word Row Template");
        }

        public void Show(int matches, int experience, int gold, int? score, IReadOnlyList<LevelData.WordPair> playedPairs,
            bool doubledExperience = false, bool doubledGold = false, bool masteryBonus = false, bool bonusGold = false)
        {
            Bind();
            pairCount.text = matches.ToString();
            experienceValue.text = $"+{experience}";
            experienceLabel.text = RewardLabel("XP", doubledExperience, masteryBonus);
            goldValue.text = $"+{gold}";
            goldLabel.text = RewardLabel("ALTIN", doubledGold, bonusGold);
            scoreBar.SetActive(score.HasValue);
            wordsPanel.anchorMax = new Vector2(1f, score.HasValue ? .661f : .749f);
            if (score.HasValue) scoreValue.text = score.Value.ToString();

            int count = playedPairs?.Count ?? 0;
            reviewTitle.text = $"OYUNDAKİ KELİMELER  ·  {count}";
            emptyReview.SetActive(count == 0);
            for (int index = 0; index < count; index++)
            {
                if (index == wordRows.Count) wordRows.Add(CreateRow(index));

                var row = wordRows[index];
                row.turkish.text = playedPairs[index].turkishWord;
                row.english.text = playedPairs[index].englishWord;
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
            return new WordRow { root = rect, turkish = Label(rect, "Turkish"), english = Label(rect, "English") };
        }

        private static string RewardLabel(string name, bool doubled, bool bonus)
        {
            if (doubled) return name + " · 2x";
            return bonus ? name + " · BONUS" : name;
        }

        private static TextMeshProUGUI Label(Transform root, string path) => root.Find(path).GetComponent<TextMeshProUGUI>();
    }
}