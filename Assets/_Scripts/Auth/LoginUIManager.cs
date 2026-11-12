using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using TrEnMemoryGame.Auth;

namespace TrEnMemoryGame.UI
{
    public class LoginUIManager : MonoBehaviour
    {
        [Header("Paneller")]
        public GameObject loginCard;
        public GameObject registerCard;

        [Header("Giris Paneli Alanlari")]
        public TMP_InputField loginEmailInput;
        public TMP_InputField loginPasswordInput;
        public Button loginPasswordToggleBtn;
        public Image loginPasswordToggleIcon;
        public Button loginButton;
        public Button loginGoogleButton;
        public Button loginToRegisterBtn;
        public Button loginForgotPasswordBtn;
        public Button loginGuestBtn;
        public TextMeshProUGUI loginFeedbackText;

        [Header("Kayit Paneli Alanlari")]
        public TMP_InputField registerUsernameInput;
        public TMP_InputField registerEmailInput;
        public TMP_InputField registerPasswordInput;
        public Button registerPasswordToggleBtn;
        public Image registerPasswordToggleIcon;
        public TMP_InputField registerPasswordConfirmInput;
        public Button registerPasswordConfirmToggleBtn;
        public Image registerPasswordConfirmToggleIcon;
        public Button registerSubmitBtn;
        public Button registerGoogleButton;
        public Button registerToLoginBtn;
        public TextMeshProUGUI registerFeedbackText;

        [Header("Ikonlar & Gorseller")]
        public Sprite eyeOpenSprite;
        public Sprite eyeClosedSprite;

        [Header("Sahne Gecisi")]
        [Tooltip("Giris basarisinda gidilecek sahne adi.")]
        public string nextSceneName = "MenuScene";

        private bool _isLoginPasswordVisible = false;
        private bool _isRegPasswordVisible = false;
        private bool _isRegPasswordConfirmVisible = false;

        private static readonly Color ColorSuccess = new Color(0.12f, 0.70f, 0.35f);
        private static readonly Color ColorError   = new Color(0.91f, 0.30f, 0.24f);
        private static readonly Color ColorInfo    = new Color(0.15f, 0.50f, 0.85f);

        private void Awake()
        {
            // Giris paneli butonlari
            if (loginButton != null) loginButton.onClick.AddListener(OnLoginClicked);
            if (loginGoogleButton != null) loginGoogleButton.onClick.AddListener(OnGoogleClicked);
            if (loginToRegisterBtn != null) loginToRegisterBtn.onClick.AddListener(ShowRegisterPanel);
            if (loginForgotPasswordBtn != null) loginForgotPasswordBtn.onClick.AddListener(OnForgotPasswordClicked);
            if (loginGuestBtn != null) loginGuestBtn.onClick.AddListener(OnGuestClicked);
            if (loginPasswordToggleBtn != null) loginPasswordToggleBtn.onClick.AddListener(ToggleLoginPasswordVisibility);

            // Kayit paneli butonlari
            if (registerSubmitBtn != null) registerSubmitBtn.onClick.AddListener(OnRegisterSubmitClicked);
            if (registerGoogleButton != null) registerGoogleButton.onClick.AddListener(OnGoogleClicked);
            if (registerToLoginBtn != null) registerToLoginBtn.onClick.AddListener(ShowLoginPanel);
            if (registerPasswordToggleBtn != null) registerPasswordToggleBtn.onClick.AddListener(ToggleRegPasswordVisibility);
            if (registerPasswordConfirmToggleBtn != null) registerPasswordConfirmToggleBtn.onClick.AddListener(ToggleRegPasswordConfirmVisibility);

            ClearAllFeedback();
            ShowLoginPanel();
        }

        private void Start()
        {
            if (AuthManager.Instance != null && AuthManager.Instance.TryRestoreSession())
            {
                Debug.Log($"[LoginUIManager] Oturum geri yuklendi: {AuthManager.Instance.LoggedInEmail}");
                MainMenuUIManager.RequestLoadingScreen();
                LoadNextScene();
            }
        }

        // ---- Panel Gecisleri ----

        public void ShowLoginPanel()
        {
            if (loginCard != null) loginCard.SetActive(true);
            if (registerCard != null) registerCard.SetActive(false);
            if (registerFeedbackText != null) registerFeedbackText.text = string.Empty;
        }

        public void ShowRegisterPanel()
        {
            if (loginCard != null) loginCard.SetActive(false);
            if (registerCard != null) registerCard.SetActive(true);
            if (loginFeedbackText != null) loginFeedbackText.text = string.Empty;
        }

        // ---- Giris Olaylari ----

        private void OnLoginClicked()
        {
            var result = AuthManager.Instance.Login(
                loginEmailInput != null ? loginEmailInput.text : string.Empty,
                loginPasswordInput != null ? loginPasswordInput.text : string.Empty
            );

            ShowFeedback(loginFeedbackText, result);

            if (result.IsSuccess)
            {
                MainMenuUIManager.RequestLoadingScreen();
                Invoke(nameof(LoadNextScene), 0.5f);
            }
        }

        // ---- Kayit Olaylari ----

        private void OnRegisterSubmitClicked()
        {
            string username = registerUsernameInput != null ? registerUsernameInput.text : string.Empty;
            string email = registerEmailInput != null ? registerEmailInput.text : string.Empty;
            string pass = registerPasswordInput != null ? registerPasswordInput.text : string.Empty;
            string passConfirm = registerPasswordConfirmInput != null ? registerPasswordConfirmInput.text : string.Empty;

            var result = AuthManager.Instance.Register(username, email, pass, passConfirm);

            ShowFeedback(registerFeedbackText, result);

            if (result.IsSuccess)
            {
                // Giris alanina kaydolunan e-postayi onceden doldur
                if (loginEmailInput != null) loginEmailInput.text = email;
                if (loginPasswordInput != null) loginPasswordInput.text = string.Empty;

                // Kayit alanlarini temizle
                if (registerUsernameInput != null) registerUsernameInput.text = string.Empty;
                if (registerEmailInput != null) registerEmailInput.text = string.Empty;
                if (registerPasswordInput != null) registerPasswordInput.text = string.Empty;
                if (registerPasswordConfirmInput != null) registerPasswordConfirmInput.text = string.Empty;

                // 1.2 saniye sonra Giris paneline gec
                Invoke(nameof(SwitchToLoginAfterRegister), 1.2f);
            }
        }

        private void SwitchToLoginAfterRegister()
        {
            ShowLoginPanel();
            if (loginFeedbackText != null)
            {
                loginFeedbackText.text = "Kaydiniz tamamlandi, simdi giris yapabilirsiniz!";
                loginFeedbackText.color = ColorSuccess;
            }
        }

        // ---- Diger Buton Olaylari ----

        private void OnGoogleClicked()
        {
            var fb = (registerCard != null && registerCard.activeInHierarchy) ? registerFeedbackText : loginFeedbackText;
            if (fb != null)
            {
                fb.text = "Google ile giris yakinda eklenecektir.";
                fb.color = ColorInfo;
            }
        }

        private void OnForgotPasswordClicked()
        {
            if (loginFeedbackText != null)
            {
                loginFeedbackText.text = "Sifre sifirlama baglantisi icin e-postanizi girin.";
                loginFeedbackText.color = ColorInfo;
            }
        }

        private void OnGuestClicked()
        {
            var result = AuthManager.Instance.LoginAsGuest();
            ShowFeedback(loginFeedbackText, result);
            if (result.IsSuccess)
            {
                MainMenuUIManager.RequestLoadingScreen();
                Invoke(nameof(LoadNextScene), 0.5f);
            }
        }

        // ---- Sifre Gizleme / Gosterme ----

        private void ToggleLoginPasswordVisibility()
        {
            if (loginPasswordInput == null) return;
            _isLoginPasswordVisible = !_isLoginPasswordVisible;
            loginPasswordInput.contentType = _isLoginPasswordVisible ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
            loginPasswordInput.ForceLabelUpdate();
            UpdateIcon(loginPasswordToggleIcon, _isLoginPasswordVisible);
        }

        private void ToggleRegPasswordVisibility()
        {
            if (registerPasswordInput == null) return;
            _isRegPasswordVisible = !_isRegPasswordVisible;
            registerPasswordInput.contentType = _isRegPasswordVisible ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
            registerPasswordInput.ForceLabelUpdate();
            UpdateIcon(registerPasswordToggleIcon, _isRegPasswordVisible);
        }

        private void ToggleRegPasswordConfirmVisibility()
        {
            if (registerPasswordConfirmInput == null) return;
            _isRegPasswordConfirmVisible = !_isRegPasswordConfirmVisible;
            registerPasswordConfirmInput.contentType = _isRegPasswordConfirmVisible ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
            registerPasswordConfirmInput.ForceLabelUpdate();
            UpdateIcon(registerPasswordConfirmToggleIcon, _isRegPasswordConfirmVisible);
        }

        private void UpdateIcon(Image img, bool isVisible)
        {
            if (img == null) return;
            if (isVisible && eyeClosedSprite != null) img.sprite = eyeClosedSprite;
            else if (!isVisible && eyeOpenSprite != null) img.sprite = eyeOpenSprite;
        }

        // ---- Yardimci ----

        private void ShowFeedback(TextMeshProUGUI fb, AuthResult result)
        {
            if (fb == null) return;
            fb.text  = result.Message;
            fb.color = result.IsSuccess ? ColorSuccess : ColorError;
        }

        private void ClearAllFeedback()
        {
            if (loginFeedbackText != null) loginFeedbackText.text = string.Empty;
            if (registerFeedbackText != null) registerFeedbackText.text = string.Empty;
        }

        private void LoadNextScene()
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }
}