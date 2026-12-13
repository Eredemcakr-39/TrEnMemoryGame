using System.Globalization;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class GamePauseView : MonoBehaviour
    {
        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

        public Button pauseButton;

        [SerializeField] private TextMeshProUGUI modeLabel;
        [SerializeField] private TextMeshProUGUI firstMetricLabel;
        [SerializeField] private TextMeshProUGUI firstMetricValue;
        [SerializeField] private TextMeshProUGUI secondMetricLabel;
        [SerializeField] private TextMeshProUGUI secondMetricValue;
        [SerializeField] private TextMeshProUGUI restartLabel;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private TMP_Text menuLabel;
        private Action pendingAction;
        private string rules;
        private string restartCaption;
        private bool isCompetitive;
        [SerializeField] private GameObject audioControls;
        [SerializeField] private GameObject helpPanel;
        [SerializeField] private TextMeshProUGUI helpText;
        [SerializeField] private TextMeshProUGUI helpButtonLabel;
        [SerializeField] private BubbleToggleSwitch musicToggle;
        [SerializeField] private BubbleToggleSwitch effectsToggle;
        [SerializeField] private BubbleToggleSwitch vibrationToggle;
        [SerializeField] private TextMeshProUGUI musicState;
        [SerializeField] private TextMeshProUGUI effectsState;
        [SerializeField] private TextMeshProUGUI vibrationState;

        private void Awake()
        {
            if (musicToggle != null) musicToggle.OnValueChanged += SetMusic;
            if (effectsToggle != null) effectsToggle.OnValueChanged += SetEffects;
            if (vibrationToggle != null) vibrationToggle.OnValueChanged += SetVibration;
            if (restartButton != null) restartButton.onClick.AddListener(RequestRestart);
            if (menuButton != null) menuButton.onClick.AddListener(RequestMenu);
        }

        private void OnDestroy()
        {
            if (musicToggle != null) musicToggle.OnValueChanged -= SetMusic;
            if (effectsToggle != null) effectsToggle.OnValueChanged -= SetEffects;
            if (vibrationToggle != null) vibrationToggle.OnValueChanged -= SetVibration;
        }

        private void OnEnable()
        {
            GameFeedback.AudioSettingsChanged += RefreshAudio;
            RefreshAudio();
        }

        private void OnDisable() => GameFeedback.AudioSettingsChanged -= RefreshAudio;

        private void RefreshAudio()
        {
            SyncToggle(musicToggle, musicState, GameFeedback.MusicEnabled);
            SyncToggle(effectsToggle, effectsState, GameFeedback.SoundEnabled);
            SyncToggle(vibrationToggle, vibrationState, GameFeedback.VibrationEnabled);
        }

        internal void Show(string mode, int score, int matched, int total, int mistakes, float seconds)
        {
            bool competitive = isCompetitive = mode == "Competitive";
            bool timed = mode == "TimeAttack" || competitive;
            string modeName = competitive ? "REKABETÇİ" : timed ? "ZAMANA KARŞI" : "KLASİK";
            modeLabel.text = $"{modeName} • SEVİYE {PlayerProgress.Level}";
            firstMetricLabel.text = competitive ? "Mevcut skor" : "Eşleşen çift";
            secondMetricLabel.text = timed ? "Kalan süre" : "Hata";
            firstMetricValue.text = competitive ? score.ToString("N0", Turkish) : $"{matched} / {total}";
            int remaining = Mathf.Max(0, Mathf.CeilToInt(seconds));
            secondMetricValue.text = timed ? FormatTime(remaining) : mistakes.ToString(Turkish);

            restartCaption = !competitive ? "TEKRAR OYNA" : PearlWallet.CanEnterCompetitive
                ? $"TEKRAR OYNA · {PearlWallet.CompetitiveEntryCost} İNCİ"
                : "İNCİ AL";

            if (competitive)
                rules = "Doğru çiftler puan kazandırır. x sayısı seri uzunluğunu, + sayı ek puanı gösterir. Bir tahta bitince yenisi gelir.";
            else if (timed)
                rules = "Aynı anlama gelen kartları süre dolmadan eşleştir. x sayısı seri uzunluğunu gösterir. Duraklatınca sayaç durur.";
            else
                rules = "Aynı anlama gelen kartları eşleştir. x sayısı seri uzunluğunu gösterir. Tüm çiftleri bulunca oyun tamamlanır.";

            ClearConfirmation();
            SetHelpVisible(false);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void ToggleHelp()
        {
            bool visible = !helpPanel.activeSelf;
            ClearConfirmation();
            SetHelpVisible(visible);
        }

        public void Hide() => gameObject.SetActive(false);

        private void RequestRestart()
        {
            var game = GameManager.Instance;
            if (game == null) return;
            string detail = PearlWallet.CanEnterCompetitive
                ? "Bu tur kapanacak. Yeni tur 1 inci harcar."
                : "Bu tur kapanacak. İnci teklifleri açılacak.";
            Confirm(game.RestartGame, detail, restartLabel);
        }

        private void RequestMenu()
        {
            var game = GameManager.Instance;
            if (game != null) Confirm(game.ReturnToMainMenu, "Ana menüye dönersen devam eden rekabetçi tur kapanır.", menuLabel);
        }

        private void Confirm(Action action, string detail, TMP_Text label)
        {
            if (!isCompetitive || pendingAction == action)
            {
                action();
                return;
            }

            ClearConfirmation();
            pendingAction = action;
            helpText.text = detail;
            if (label != null) label.text = "ONAYLA";
            SetHelpVisible(true);
        }

        private void ClearConfirmation()
        {
            pendingAction = null;
            helpText.text = rules;
            restartLabel.text = restartCaption;
            if (menuLabel != null) menuLabel.text = "ANA MENÜ";
        }

        private void SetHelpVisible(bool visible)
        {
            helpPanel.SetActive(visible);
            audioControls.SetActive(!visible);
            helpButtonLabel.text = visible ? "GERİ" : "NASIL OYNANIR?";
        }

        private static string FormatTime(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

        private void SetMusic(bool enabled)
        {
            GameFeedback.MusicEnabled = enabled;
            UpdateToggleLabel(musicState, enabled);
        }

        private void SetEffects(bool enabled)
        {
            GameFeedback.SoundEnabled = enabled;
            UpdateToggleLabel(effectsState, enabled);
            if (enabled) GameFeedback.Play(GameFeedback.Sound.Match);
        }

        private void SetVibration(bool enabled)
        {
            GameFeedback.VibrationEnabled = enabled;
            UpdateToggleLabel(vibrationState, enabled);
            if (enabled) GameFeedback.ButtonHaptic();
        }

        private static void SyncToggle(BubbleToggleSwitch toggle, TextMeshProUGUI label, bool enabled)
        {
            if (toggle != null) toggle.SetValue(enabled, animate: false);
            UpdateToggleLabel(label, enabled);
        }

        private static void UpdateToggleLabel(TextMeshProUGUI label, bool enabled)
        {
            if (label == null) return;
            label.text = enabled ? "AÇIK" : "KAPALI";
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(enabled ? .025f : .317f, .10f);
            rect.anchorMax = new Vector2(enabled ? .683f : .975f, .90f);
        }
    }
}
