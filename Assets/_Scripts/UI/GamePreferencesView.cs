using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class GamePreferencesView : MonoBehaviour
    {
        [Serializable]
        private sealed class PairSelector
        {
            public Button leftButton;
            public Button swapButton;
            public Button rightButton;
            public TextMeshProUGUI leftValue;
            public TextMeshProUGUI rightValue;

            public void Bind(UnityAction changeLeft, UnityAction swap, UnityAction changeRight)
            {
                leftButton.onClick.AddListener(changeLeft);
                swapButton.onClick.AddListener(swap);
                rightButton.onClick.AddListener(changeRight);
            }
        }

        private static readonly WordLanguage[] LanguageOptions =
        {
            WordLanguage.Turkish, WordLanguage.English, WordLanguage.French, WordLanguage.German, WordLanguage.Spanish
        };
        private static readonly string[] FormatOptions = { "KELİME", "SES", "GÖRSEL" };

        [SerializeField] private Button openButton;
        [SerializeField] private GameObject overlay;
        [SerializeField] private RectTransform frame;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private PairSelector languages;
        [SerializeField] private PairSelector formats;
        [SerializeField] private TextMeshProUGUI languageBadge;
        [SerializeField] private TextMeshProUGUI availability;
        private WordLanguage left;
        private WordLanguage right;
        private int leftFormat;
        private int rightFormat;

        private bool CanSave => leftFormat == 0 && rightFormat == 0;

        private void Awake()
        {
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            saveButton.onClick.AddListener(Save);
            languages.Bind(
                () => { left = NextLanguage(left, right); RefreshOptions(); },
                () => { (left, right) = (right, left); RefreshOptions(); },
                () => { right = NextLanguage(right, left); RefreshOptions(); });
            formats.Bind(
                () => { leftFormat = (leftFormat + 1) % FormatOptions.Length; RefreshOptions(); },
                () => { (leftFormat, rightFormat) = (rightFormat, leftFormat); RefreshOptions(); },
                () => { rightFormat = (rightFormat + 1) % FormatOptions.Length; RefreshOptions(); });
            Close();
            RefreshBadge();
        }

        public void Open()
        {
            var pair = GamePreferences.LanguagePair;
            left = pair.First;
            right = pair.Second;
            leftFormat = rightFormat = 0;
            RefreshOptions();
            frame.DOKill();
            frame.localScale = Vector3.one * .94f;
            overlay.SetActive(true);
            frame.DOScale(1f, .2f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(overlay);
        }

        private static WordLanguage NextLanguage(WordLanguage current, WordLanguage other)
        {
            int index = (Array.IndexOf(LanguageOptions, current) + 1) % LanguageOptions.Length;
            if (LanguageOptions[index] == other) index = (index + 1) % LanguageOptions.Length;
            return LanguageOptions[index];
        }

        private void RefreshOptions()
        {
            languages.leftValue.text = GamePreferences.Name(left);
            languages.rightValue.text = GamePreferences.Name(right);
            formats.leftValue.text = FormatOptions[leftFormat];
            formats.rightValue.text = FormatOptions[rightFormat];
            saveButton.interactable = CanSave;
            availability.gameObject.SetActive(!CanSave);
        }

        private void Save()
        {
            if (!CanSave) return;
            GamePreferences.SaveLanguages(new WordLanguagePair(left, right));
            RefreshBadge();
            Close();
        }

        internal void Close()
        {
            frame.DOKill();
            overlay.SetActive(false);
        }

        private void RefreshBadge() => languageBadge.text = GamePreferences.LanguagePair.Caption;
    }
}
