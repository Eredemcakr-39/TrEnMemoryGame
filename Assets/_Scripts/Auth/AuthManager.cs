using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TrEnMemoryGame.Auth
{
    /// <summary>
    /// Restores the local player identity and scopes saved progress to that profile.
    /// </summary>
    public class AuthManager : MonoBehaviour
    {
        public static AuthManager Instance { get; private set; }

        private string _usersFilePath;

        public string LoggedInEmail { get; private set; }

        // ---- Ic Veri Modeli ----

        [Serializable]
        private class UserData
        {
            public string email = null;
            #if UNITY_EDITOR
            public string username;
            public string passwordHash; // Base64 ile encode edilmis
            #endif

        }

        [Serializable]
        private class UserDatabase
        {
            public List<UserData> users = new List<UserData>();
        }

        // ---- Unity Yasam Dongusu ----

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (Instance != null) return;
            new GameObject(nameof(AuthManager)).AddComponent<AuthManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            _usersFilePath = Path.Combine(Application.persistentDataPath, "users.json");
            TryRestoreSession();
        }

        // ---- Public API ----

        #if UNITY_EDITOR
        /// <summary>Yeni kullanici kaydi olusturur.</summary>
        public AuthResult Register(string username, string email, string password, string passwordConfirm)
        {
            if (string.IsNullOrWhiteSpace(username) || username.Trim().Length < 3)
                return AuthResult.Fail("Kullanici adi en az 3 karakter olmalidir.");

            if (!IsValidEmail(email))
                return AuthResult.Fail("Gecerli bir e-posta adresi girin.");

            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
                return AuthResult.Fail("Sifre en az 6 karakter olmalidir.");

            if (password != passwordConfirm)
                return AuthResult.Fail("Girdiginiz sifreler birbiriyle eslesmiyor.");

            var db = LoadDatabase();

            if (UserExists(db, email))
                return AuthResult.Fail("Bu e-posta adresi zaten kayitli.");

            if (db.users.Exists(u => !string.IsNullOrEmpty(u.username) && u.username.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase)))
                return AuthResult.Fail("Bu kullanici adi zaten alinmis.");

            db.users.Add(new UserData
            {
                username = username.Trim(),
                email = email.ToLower().Trim(),
                passwordHash = Encode(password)
            });

            // PlayerName'i bu hesaba kaydet
            string ep = email.ToLower().Trim() + "_";
            PlayerPrefs.SetString(ep + "PlayerName", username.Trim());
            PlayerPrefs.Save();

            SaveDatabase(db);
            Debug.Log($"[AuthManager] Yeni kullanici kaydedildi: {username} ({email})");
            return AuthResult.Success("Kayit basarili! Giris yapabilirsiniz.");
        }

        public AuthResult Register(string email, string password)
        {
            string defaultUsername = email.Contains("@") ? email.Split('@')[0] : email;
            return Register(defaultUsername, email, password, password);
        }

        /// <summary>Kullanici girisini dogrular (E-posta veya kullanici adi ile).</summary>
        public AuthResult Login(string identifier, string password)
        {
            if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(password))
                return AuthResult.Fail("E-posta/kullanici adi ve sifre bos birakilamaz.");

            var db = LoadDatabase();
            string search = identifier.ToLower().Trim();
            var user = db.users.Find(u => (u.email != null && u.email == search) || (u.username != null && u.username.ToLower() == search));

            if (user == null)
                return AuthResult.Fail("Bu e-posta veya kullanici adi kayitli degil.");

            if (user.passwordHash != Encode(password))
                return AuthResult.Fail("Sifre hatali.");

            LoggedInEmail = user.email;
            PlayerPrefs.SetString("LoggedInEmail", LoggedInEmail);
            
            if (!string.IsNullOrEmpty(user.username))
            {
                string ep = user.email + "_";
                PlayerPrefs.SetString(ep + "PlayerName", user.username);
            }
            
            PlayerPrefs.Save();

            Debug.Log($"[AuthManager] Giris basarili: {user.username} ({user.email})");
            return AuthResult.Success("Giris basarili!");
        }
        #endif

        /// <summary>Misafir olarak giris yapar.</summary>
        public AuthResult LoginAsGuest()
        {
            LoggedInEmail = "Misafir";
            PlayerPrefs.SetString("LoggedInEmail", "Misafir");
            PlayerPrefs.Save();
            Debug.Log("[AuthManager] Misafir girisi yapildi.");
            return AuthResult.Success("Misafir olarak giris yapildi!");
        }

        internal void ActivatePlayGamesProfile(string account)
        {
            LoggedInEmail = account;
            PlayerPrefs.SetString("LoggedInEmail", account);
            PlayerPrefs.Save();
        }

        /// <summary>Oturumu kapatir.</summary>
        public void Logout()
        {
            LoggedInEmail = null;
            PlayerPrefs.DeleteKey("LoggedInEmail");
            PlayerPrefs.Save();
        }

        /// <summary>Uygulama baslatildiginda onceki oturumu geri yukler.</summary>
        public bool TryRestoreSession()
        {
            string saved = PlayerPrefs.GetString("LoggedInEmail", "");
            if (!string.IsNullOrEmpty(saved))
            {
                LoggedInEmail = saved;
                return true;
            }
            return false;
        }

        // ---- Yardimci Private Metodlar ----

        internal IEnumerable<string> ReadLocalAccounts()
        {
            var accounts = LoadDatabase().users;
            if (accounts == null) yield break;
            foreach (var account in accounts)
            {
                if (account != null && !string.IsNullOrWhiteSpace(account.email)) yield return account.email;
            }
        }

        private UserDatabase LoadDatabase()
        {
            if (!File.Exists(_usersFilePath)) return new UserDatabase();

            try
            {
                string json = File.ReadAllText(_usersFilePath);
                return JsonUtility.FromJson<UserDatabase>(json) ?? new UserDatabase();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AuthManager] Veritabani okunamadi: {ex.Message}");
                return new UserDatabase();
            }
        }

        #if UNITY_EDITOR
        private void SaveDatabase(UserDatabase db)
        {
            try
            {
                string json = JsonUtility.ToJson(db, prettyPrint: true);
                File.WriteAllText(_usersFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AuthManager] Veritabani kaydedilemedi: {ex.Message}");
            }
        }

        private static bool UserExists(UserDatabase db, string email)
            => FindUser(db, email) != null;

        private static UserData FindUser(UserDatabase db, string email)
            => db.users.Find(u => u.email == email.ToLower().Trim());

        private static string Encode(string raw)
            => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(raw));

        private static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email.Trim();
            }
            catch { return false; }
        }
        #endif

        public static string GetAccountPrefKeyFromEmail(string email, string key)
        {
            return string.IsNullOrEmpty(email) ? key : email.ToLower().Trim() + "_" + key;
        }

        public static string GetAccountPrefKey(string key)
        {
            string email = Instance != null && !string.IsNullOrEmpty(Instance.LoggedInEmail) 
                ? Instance.LoggedInEmail 
                : UnityEngine.PlayerPrefs.GetString("LoggedInEmail", string.Empty);
            return GetAccountPrefKeyFromEmail(email, key);
        }
    }

    // ---- Sonuc Nesnesi (Result Pattern) ----

    public readonly struct AuthResult
    {
        public bool IsSuccess { get; }
        public string Message  { get; }

        private AuthResult(bool success, string msg) { IsSuccess = success; Message = msg; }

        public static AuthResult Success(string msg) => new AuthResult(true,  msg);
        public static AuthResult Fail   (string msg) => new AuthResult(false, msg);
    }
}
