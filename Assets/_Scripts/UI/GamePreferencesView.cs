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

            public Button leftPreviousButton;
            public Button rightPreviousButton;

            public void Bind(UnityAction nextLeft, UnityAction previousLeft, UnityAction swap,
                UnityAction nextRight, UnityAction previousRight)
            {
                if (leftButton != null) leftButton.onClick.AddListener(nextLeft);
                if (leftPreviousButton != null) leftPreviousButton.onClick.AddListener(previousLeft);
                if (swapButton != null) swapButton.onClick.AddListener(swap);
                if (rightButton != null) rightButton.onClick.AddListener(nextRight);
                if (rightPreviousButton != null) rightPreviousButton.onClick.AddListener(previousRight);
            }
        }

        private static readonly WordLanguage[] LanguageOptions =
        {
            WordLanguage.Turkish, WordLanguage.English, WordLanguage.French, WordLanguage.German, WordLanguage.Spanish
        };

        [SerializeField] private Button openButton;
        [SerializeField] private GameObject overlay;
        [SerializeField] private RectTransform frame;
        [SerializeField] private Button dismissButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private PairSelector languages;
        [SerializeField] private TextMeshProUGUI languageBadge;
        private WordLanguage left;
        private WordLanguage right;

        private void Awake()
        {
            if (openButton != null) openButton.onClick.AddListener(Open);
            if (dismissButton != null) dismissButton.onClick.AddListener(Close);
            if (saveButton != null) saveButton.onClick.AddListener(Save);
            if (languages != null)
            {
                languages.Bind(
                    () => ChangeLanguage(true, 1),
                    () => ChangeLanguage(true, -1),
                    () => { (left, right) = (right, left); RefreshOptions(); },
                    () => ChangeLanguage(false, 1),
                    () => ChangeLanguage(false, -1));
            }
            Close();
            RefreshBadge();
        }

        public void Open()
        {
            var pair = GamePreferences.LanguagePair;
            left = pair.First;
            right = pair.Second;
            RefreshOptions();
            if (frame != null)
            {
                frame.DOKill();
                frame.localScale = Vector3.one * .94f;
            }
            if (overlay != null) overlay.SetActive(true);
            if (frame != null && overlay != null)
                frame.DOScale(1f, .2f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(overlay);
        }

        private void ChangeLanguage(bool changeLeft, int direction)
        {
            if (changeLeft) left = NextLanguage(left, right, direction);
            else right = NextLanguage(right, left, direction);
            RefreshOptions();
        }

        private static WordLanguage NextLanguage(WordLanguage current, WordLanguage other, int direction)
        {
            int count = LanguageOptions.Length;
            int index = (Array.IndexOf(LanguageOptions, current) + direction + count) % count;
            if (LanguageOptions[index] == other) index = (index + direction + count) % count;
            return LanguageOptions[index];
        }

        private void RefreshOptions()
        {
            if (languages?.leftValue != null) languages.leftValue.text = GamePreferences.Name(left);
            if (languages?.rightValue != null) languages.rightValue.text = GamePreferences.Name(right);
        }

        private void Save()
        {
            GamePreferences.SaveLanguages(new WordLanguagePair(left, right));
            RefreshBadge();
            Close();
        }

        internal void Close()
        {
            if (frame != null) frame.DOKill();
            if (overlay != null) overlay.SetActive(false);
        }

        private void RefreshBadge()
        {
            if (languageBadge != null) languageBadge.text = GamePreferences.LanguagePair.Caption;
        }
    }
}
