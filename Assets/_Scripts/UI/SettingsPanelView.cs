using System.Globalization;
using DG.Tweening;
using TMPro;
using TrEnMemoryGame.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class SettingsPanelView : MonoBehaviour
    {
        private const string PlayerIdKey = "PlayerDisplayIdV2";
        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

        [Header("External References")]
        [SerializeField] private MainMenuUIManager menuManager;
        [SerializeField] private GamePreferencesView gamePreferencesView;
        [SerializeField] private Image sourceMenuAvatar;

        [Header("Profile Card")]
        [SerializeField] private Button profileCardButton;
        [SerializeField] private Image avatarPortrait;
        [SerializeField] private TextMeshProUGUI playerNameText;
        [SerializeField] private TextMeshProUGUI playerLevelText;
        [SerializeField] private RectTransform xpFillRect;
        [SerializeField] private TextMeshProUGUI playerIdText;

        [Header("Audio & Haptics")]
        [SerializeField] private BubbleToggleSwitch musicToggle;
        [SerializeField] private BubbleToggleSwitch sfxToggle;
        [SerializeField] private BubbleToggleSwitch vibrationToggle;

        [Header("Account & Social")]
        [SerializeField] private Button accountStatusButton;
        [SerializeField] private TextMeshProUGUI accountStatusLabel;
        [SerializeField] private GameObject accountStatusCheck;
        [SerializeField] private Button cloudSaveButton;
        [SerializeField] private Button reminderButton;
        [SerializeField] private Button useDeviceSaveButton;
        [SerializeField] private Button inviteFriendsButton;

        [Header("Language & Support")]
        [SerializeField] private TextMeshProUGUI languageValueText;
        [SerializeField] private Button changeLanguageButton;
        [SerializeField] private BubbleToggleSwitch notificationsToggle;
        [SerializeField] private Button supportHelpButton;
        [SerializeField] private Button termsPrivacyButton;

        [Header("Bottom")]
        [SerializeField] private Button gamePreferencesButton;
        [SerializeField] private TextMeshProUGUI versionFooterText;
        private static string VersionDisplay => "Sürüm v" + Application.version;

        [Header("In-Panel Feedback")]
        [SerializeField] private RectTransform toastContainer;
        [SerializeField] private CanvasGroup toastCanvasGroup;
        [SerializeField] private TextMeshProUGUI toastMessageText;

        [Header("In-Panel Info Modal")]
        [SerializeField] private GameObject infoModalOverlay;
        [SerializeField] private RectTransform infoModalCard;
        [SerializeField] private TextMeshProUGUI infoModalTitle;
        [SerializeField] private TextMeshProUGUI infoModalBody;
        [SerializeField] private Button infoModalPrimaryButton;
        [SerializeField] private TextMeshProUGUI infoModalPrimaryLabel;
        [SerializeField] private Button infoModalCloseButton;

        private System.Action currentPrimaryAction;
        private Tween toastSequence;
        private bool cloudBusy;
        private int cloudOperation;

        private void Awake()
        {
            if (profileCardButton != null) profileCardButton.onClick.AddListener(OpenProfile);
            if (musicToggle != null) musicToggle.OnValueChanged += HandleMusicChanged;
            if (sfxToggle != null) sfxToggle.OnValueChanged += HandleSfxChanged;
            if (vibrationToggle != null) vibrationToggle.OnValueChanged += HandleVibrationChanged;
            if (notificationsToggle != null) notificationsToggle.OnValueChanged += HandleNotificationsChanged;

            if (accountStatusButton != null) accountStatusButton.onClick.AddListener(OpenAccountModal);
            if (cloudSaveButton != null) cloudSaveButton.onClick.AddListener(HandleCloudSave);
            if (reminderButton != null) reminderButton.onClick.AddListener(ShowReminders);
            if (useDeviceSaveButton != null) useDeviceSaveButton.gameObject.SetActive(false);
            if (inviteFriendsButton != null) inviteFriendsButton.onClick.AddListener(HandleInviteFriends);

            if (changeLanguageButton != null) changeLanguageButton.onClick.AddListener(OpenLanguageModal);
            if (supportHelpButton != null) supportHelpButton.onClick.AddListener(OpenSupportModal);
            if (termsPrivacyButton != null) termsPrivacyButton.onClick.AddListener(OpenTermsModal);
            if (gamePreferencesButton != null) gamePreferencesButton.onClick.AddListener(OpenGamePreferences);

            if (infoModalCloseButton != null) infoModalCloseButton.onClick.AddListener(CloseInfoModal);
            if (infoModalPrimaryButton != null) infoModalPrimaryButton.onClick.AddListener(InvokeModalPrimaryAction);

            if (toastContainer != null) toastContainer.gameObject.SetActive(false);
            if (infoModalOverlay != null) infoModalOverlay.SetActive(false);
        }

        private void OnEnable()
        {
            GameFeedback.AudioSettingsChanged += RefreshToggles;
            CloseInfoModalImmediate();
            Refresh();
        }

        private void OnDisable()
        {
            GameFeedback.AudioSettingsChanged -= RefreshToggles;
            toastSequence?.Kill();
            if (toastContainer != null) toastContainer.gameObject.SetActive(false);
            CloseInfoModalImmediate();
        }

        public void Refresh()
        {
            RefreshProfile();
            RefreshToggles();
            RefreshAccountStatus();
            if (languageValueText != null) languageValueText.text = GamePreferences.LanguagePair.Caption;
            if (versionFooterText != null) versionFooterText.text = VersionDisplay;
            if (reminderButton != null)
            {
                reminderButton.gameObject.SetActive(PracticeReminders.Supported);
                SetButtonCaption(reminderButton, PracticeReminders.Enabled ? "HATIRLATICI AÇIK" : "PRATİK HATIRLATICISI");
            }
        }

        private void RefreshProfile()
        {
            string account = AuthManager.Instance != null && !string.IsNullOrEmpty(AuthManager.Instance.LoggedInEmail)
                ? AuthManager.Instance.LoggedInEmail
                : PlayerPrefs.GetString("LoggedInEmail", string.Empty);

            string fallback = string.IsNullOrEmpty(account)
                ? "MİSAFİR"
                : PlayGamesServices.IsPlayGamesAccount(account) ? "OYUNCU"
                : (account.Contains("@") ? account.Split('@')[0] : account);

            string savedName = PlayerPrefs.GetString(AuthManager.GetAccountPrefKey("PlayerName"), string.Empty);
            string displayName = string.IsNullOrWhiteSpace(savedName) ? fallback : savedName.Trim();

            if (playerNameText != null)
                playerNameText.text = displayName.ToUpper(Turkish);

            var progress = PlayerProfileView.ReadProgress();
            if (playerLevelText != null)
                playerLevelText.text = $"SEVİYE {progress.Level}";

            if (xpFillRect != null)
            {
                float ratio = progress.Ratio <= 0f ? 0.06f : Mathf.Clamp01(progress.Ratio);
                xpFillRect.anchorMax = new Vector2(ratio, 1f);
            }

            if (playerIdText != null)
                playerIdText.text = $"Oyuncu ID: #{GetOrCreatePlayerId()}";

            if (avatarPortrait != null && sourceMenuAvatar != null && sourceMenuAvatar.sprite != null)
                avatarPortrait.sprite = sourceMenuAvatar.sprite;
        }

        private void RefreshToggles()
        {
            if (musicToggle != null) musicToggle.SetValue(GameFeedback.MusicEnabled, animate: false);
            if (sfxToggle != null) sfxToggle.SetValue(GameFeedback.SoundEnabled, animate: false);
            if (vibrationToggle != null) vibrationToggle.SetValue(GameFeedback.VibrationEnabled, animate: false);
            if (notificationsToggle != null)
                notificationsToggle.SetValue(GameFeedback.ReducedMotion, animate: false);
        }

        private void RefreshAccountStatus()
        {
            string email = AuthManager.Instance != null && !string.IsNullOrEmpty(AuthManager.Instance.LoggedInEmail)
                ? AuthManager.Instance.LoggedInEmail
                : PlayerPrefs.GetString("LoggedInEmail", string.Empty);

            bool online = PlayGamesServices.IsPlayGamesAccount(email);
            if (accountStatusLabel != null)
                accountStatusLabel.text = online ? "Play Games" : email == PlayGamesServices.Guest ? "Misafir" : "Yerel profil";
            if (accountStatusCheck != null)
                accountStatusCheck.SetActive(PlayGamesServices.Connected);
            if (cloudSaveButton != null)
                SetButtonCaption(cloudSaveButton, online ? "BULUT KAYDI" :
                    PlayGamesServices.Available ? "PLAY GAMES’E BAĞLA" : "CİHAZA KAYDET");
        }

        private void HandleMusicChanged(bool enabled)
        {
            GameFeedback.MusicEnabled = enabled;
        }

        private void HandleSfxChanged(bool enabled)
        {
            GameFeedback.SoundEnabled = enabled;
            if (enabled) GameFeedback.Play(GameFeedback.Sound.Match);
        }

        private void HandleVibrationChanged(bool enabled)
        {
            GameFeedback.VibrationEnabled = enabled;
            if (enabled) GameFeedback.ButtonHaptic();
        }

        private void HandleNotificationsChanged(bool enabled)
        {
            GameFeedback.ReducedMotion = enabled;
            ShowToast(enabled ? "Hareket azaltıldı." : "Tam animasyonlar açıldı.");
        }

        private void OpenProfile()
        {
            menuManager?.ShowProfile();
        }

        private void HandleCloudSave()
        {
            if (PlayGamesServices.Available)
            {
                BeginCloudSync();
                return;
            }
            PlayerPrefs.Save();
            GameFeedback.Play(GameFeedback.Sound.Activate);
            ShowToast("İlerleme bu cihaza kaydedildi.");
        }

        private void BeginCloudSync()
        {
            if (cloudBusy) return;
            cloudBusy = true;
            int request = ++cloudOperation;
            ShowInfoModal("BULUT KAYDI", "Google Play Games ve kayıt durumu kontrol ediliyor…", null, null);
            PlayGamesServices.Sync(() => this != null && isActiveAndEnabled && cloudOperation == request && infoModalOverlay.activeInHierarchy,
                status =>
                {
                    cloudBusy = false;
                    ShowInfoModal("BULUT KAYDI", status, null, null);
                },
                choice =>
                {
                    cloudBusy = false;
                    ShowInfoModal("KAYIT SEÇİMİ", choice.Description, "BULUT KAYDINI KULLAN", choice.UseCloud);
                    if (useDeviceSaveButton != null)
                    {
                        useDeviceSaveButton.onClick.RemoveAllListeners();
                        useDeviceSaveButton.onClick.AddListener(() =>
                        {
                            useDeviceSaveButton.gameObject.SetActive(false);
                            cloudBusy = true;
                            choice.KeepDevice();
                        });
                        useDeviceSaveButton.gameObject.SetActive(true);
                    }
                },
                () => UnityEngine.SceneManagement.SceneManager.LoadScene("MenuScene"));
        }

        private void ShowReminders()
        {
            bool enabled = PracticeReminders.Enabled;
            ShowInfoModal("PRATİK HATIRLATICISI",
                enabled
                    ? "Bir sonraki pratik hatırlatıcısı telefonunun yerel saatine göre 19.00 civarında planlanır."
                    : "Oyunu kapattığında bir sonraki 19.00 için tek bir kelime pratiği hatırlatıcısı planlanır. Bildirim iznini açabilirsin.",
                enabled ? "HATIRLATICIYI KAPAT" : "HATIRLATICIYI AÇ",
                () => PracticeReminders.SetEnabled(!enabled, message =>
                {
                    if (this == null || !isActiveAndEnabled) return;
                    Refresh();
                    ShowInfoModal("PRATİK HATIRLATICISI", message, null, null);
                }));
        }

        private static void SetButtonCaption(Button button, string value)
        {
            var text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = value;
        }

        private void HandleInviteFriends()
        {
            const string text = "TrEn Hafıza Oyunu — Türkçe, İngilizce, Fransızca, Almanca ve İspanyolca kelime eşleştirme.";
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                if (activity != null)
                {
                    using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                    using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                    {
                        intent.Call<AndroidJavaObject>("setType", "text/plain").Dispose();
                        intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text).Dispose();
                        using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Oyunu paylaş"))
                            activity.Call("startActivity", chooser);
                    }
                    return;
                }
            }
#endif
            GUIUtility.systemCopyBuffer = text;
            ShowToast("Oyun bilgisi kopyalandı.");
        }

        private void OpenAccountModal()
        {
            string email = AuthManager.Instance != null && !string.IsNullOrEmpty(AuthManager.Instance.LoggedInEmail)
                ? AuthManager.Instance.LoggedInEmail
                : PlayerPrefs.GetString("LoggedInEmail", string.Empty);

            if (PlayGamesServices.Available && !PlayGamesServices.IsPlayGamesAccount(email))
            {
                ShowInfoModal("HESAP DURUMU", "Bu cihazdaki profilini Google Play Games hesabına bağlayabilirsin.",
                    "GOOGLE PLAY GAMES’E BAĞLA", BeginCloudSync);
                return;
            }
            if (PlayGamesServices.IsPlayGamesAccount(email))
            {
                ShowInfoModal("PLAY GAMES", "Bu Google Play Games profiline ait ilerleme cihazda saklanıyor.",
                    "MİSAFİRE DÖN", () =>
                    {
                        AuthManager.Instance.LoginAsGuest();
                        UnityEngine.SceneManagement.SceneManager.LoadScene("MenuScene");
                    });
                return;
            }
            string detail = email == "Misafir" ? "Misafir olarak oynuyorsun." : "Cihazdaki yerel profilinle oynuyorsun.";

            ShowInfoModal(
                "HESAP DURUMU",
                detail,
                "ÇIKIŞ YAP",
                () =>
                {
                    CloseInfoModalImmediate();
                    menuManager?.Logout();
                });
        }

        private void OpenLanguageModal()
        {
            ShowInfoModal(
                 "KELİME DİLLERİ",
                $"Aktif dil çifti: {GamePreferences.LanguagePair.Caption}\n\nİki eşleştirme dilini Oyun Tercihleri’nden seç.",
                "OYUN TERCİHLERİ",
                () =>
                {
                    CloseInfoModalImmediate();
                    OpenGamePreferences();
                });
        }

        private void OpenSupportModal()
        {
            ShowInfoModal(
                "DESTEK & YARDIM",
                 "Bir çifti tamamlamak için aynı anlama gelen iki kartı seç. İpucu kullanmak için önce bir kart aç.\n\nAdım adım görmek için eğitimi tekrar oynayabilirsin.",
                "EĞİTİMİ TEKRAR İZLE",
                () =>
                {
                    CloseInfoModalImmediate();
                    menuManager?.ReplayIntroDemo();
                });
        }

        private void OpenTermsModal()
        {
            ShowInfoModal(
                "KULLANIM & GİZLİLİK",
                 "İlerlemen cihazda tutulur. Bağladığın Play Games hesabında seçtiğin kayıt Google’ın Saved Games servisine yazılır. Pratik hatırlatıcısı cihazında planlanır.\n\n" + VersionDisplay,
                null,
                null);
        }

        private void OpenGamePreferences()
        {
            gamePreferencesView?.Open();
        }

        private void ShowInfoModal(string title, string body, string primaryText, System.Action primaryAction)
        {
            if (infoModalOverlay == null) return;
            if (useDeviceSaveButton != null) useDeviceSaveButton.gameObject.SetActive(false);
            if (infoModalTitle != null) infoModalTitle.text = title;
            if (infoModalBody != null) infoModalBody.text = body;

            currentPrimaryAction = primaryAction;
            bool hasPrimary = !string.IsNullOrEmpty(primaryText) && primaryAction != null;
            if (infoModalPrimaryButton != null)
            {
                infoModalPrimaryButton.gameObject.SetActive(hasPrimary);
                if (hasPrimary && infoModalPrimaryLabel != null)
                    infoModalPrimaryLabel.text = primaryText;
            }

            infoModalOverlay.SetActive(true);
            if (infoModalCard != null)
            {
                infoModalCard.DOKill();
                infoModalCard.localScale = Vector3.one * 0.92f;
                infoModalCard.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(infoModalOverlay);
            }
        }

        private void InvokeModalPrimaryAction()
        {
            var action = currentPrimaryAction;
            currentPrimaryAction = null;
            action?.Invoke();
        }

        private void CloseInfoModal()
        {
            if (infoModalOverlay == null || !infoModalOverlay.activeSelf) return;
            cloudOperation++;
            cloudBusy = false;
            currentPrimaryAction = null;
            if (infoModalCard != null)
            {
                infoModalCard.DOKill();
                infoModalCard.DOScale(0.92f, 0.14f).SetEase(Ease.InQuad).SetUpdate(true)
                    .OnComplete(() => infoModalOverlay.SetActive(false));
            }
            else
            {
                infoModalOverlay.SetActive(false);
            }
        }

        private void CloseInfoModalImmediate()
        {
            cloudOperation++;
            cloudBusy = false;
            currentPrimaryAction = null;
            if (infoModalCard != null) infoModalCard.DOKill();
            if (infoModalOverlay != null) infoModalOverlay.SetActive(false);
        }

        private void ShowToast(string message)
        {
            if (toastContainer == null || toastMessageText == null) return;
            toastSequence?.Kill();
            toastMessageText.text = message;
            toastContainer.gameObject.SetActive(true);
            if (toastCanvasGroup != null) toastCanvasGroup.alpha = 0f;
            toastContainer.localScale = Vector3.one * 0.94f;

            var seq = DOTween.Sequence().SetUpdate(true).SetLink(toastContainer.gameObject);
            if (toastCanvasGroup != null) seq.Append(toastCanvasGroup.DOFade(1f, 0.18f));
            seq.Join(toastContainer.DOScale(1f, 0.2f).SetEase(Ease.OutBack));
            seq.AppendInterval(1.8f);
            if (toastCanvasGroup != null) seq.Append(toastCanvasGroup.DOFade(0f, 0.25f));
            seq.OnComplete(() => toastContainer.gameObject.SetActive(false));
            toastSequence = seq;
        }

        private static string GetOrCreatePlayerId()
        {
            string key = AuthManager.GetAccountPrefKey(PlayerIdKey);
            string existing = PlayerPrefs.GetString(key, string.Empty);
            if (!string.IsNullOrEmpty(existing)) return existing;

            string formatted = System.Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
            PlayerPrefs.SetString(key, formatted);
            PlayerPrefs.Save();
            return formatted;
        }
    }
}
