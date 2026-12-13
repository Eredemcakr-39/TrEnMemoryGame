using System;
using System.Globalization;
using TMPro;
using TrEnMemoryGame.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class PlayerProfileView : MonoBehaviour
    {
        private const string AvatarKey = "PlayerAvatar";
        private const string NameKey = "PlayerName";

        [Serializable]
        private sealed class AvatarOption
        {
            public Button button;
            public Image portrait;
            public GameObject selection;
            public string displayName;
        }

        [Header("Main Menu")]
        [SerializeField] private Button openButton;
        [SerializeField] private Image menuAvatar;
        [SerializeField] private GameObject menuProgress;
        [SerializeField] private TextMeshProUGUI menuLevel;
        [SerializeField] private TextMeshProUGUI menuRemaining;
        [SerializeField] private RectTransform menuFill;

        [Header("Profile")]
        [SerializeField] private GameObject page;
        [SerializeField] private Button backButton;
        [SerializeField] private Image profileAvatar;
        [SerializeField] private TextMeshProUGUI profileAvatarName;
        [SerializeField] private TextMeshProUGUI profileLevel;
        [SerializeField] private GameObject nameDisplay;
        [SerializeField] private TextMeshProUGUI displayName;
        [SerializeField] private Button editNameButton;
        [SerializeField] private GameObject nameEditor;
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private Button saveNameButton;
        [SerializeField] private Button cancelNameButton;
        [SerializeField] private Button avatarTab;
        [SerializeField] private Button statisticsTab;
        [SerializeField] private GameObject avatarTabIndicator;
        [SerializeField] private GameObject statisticsTabIndicator;
        [SerializeField] private GameObject avatarPage;
        [SerializeField] private GameObject statisticsPage;
        [SerializeField] private TextMeshProUGUI profileExperience;
        [SerializeField] private TextMeshProUGUI profileRemaining;
        [SerializeField] private RectTransform profileFill;
        [SerializeField] private TextMeshProUGUI playedGames;
        [SerializeField] private TextMeshProUGUI matches;
        [SerializeField] private TextMeshProUGUI competitiveBest;
        [SerializeField] private TMP_Text dailyStreakBest;
        [SerializeField] private ScrollRect avatarScroll;
        [SerializeField] private AvatarOption[] avatars;

        internal GameObject Page => page;

        private void Awake()
        {
            var menu = GetComponent<MainMenuUIManager>();
            openButton.onClick.AddListener(menu.ShowProfile);
            backButton.onClick.AddListener(menu.ReturnFromProfile);
            editNameButton.onClick.AddListener(BeginNameEdit);
            saveNameButton.onClick.AddListener(SaveName);
            cancelNameButton.onClick.AddListener(EndNameEdit);
            nameInput.onValueChanged.AddListener(_ => UpdateNameSave());
            nameInput.onSubmit.AddListener(_ => SaveName());
            avatarTab.onClick.AddListener(() => ShowTab(true));
            statisticsTab.onClick.AddListener(() => ShowTab(false));
            foreach (var option in avatars)
            {
                var chosen = option;
                chosen.button.onClick.AddListener(() => SelectAvatar(chosen));
            }
        }

        internal void SetMenuProgressVisible(bool visible) => menuProgress.SetActive(visible);

        internal void RefreshMenu()
        {
            var progress = ReadProgress();
            menuLevel.text = $"SEVİYE {progress.Level}";
            menuRemaining.text = $"{progress.Remaining} XP kaldı";
            SetFill(menuFill, progress.Ratio);
            UpdateAvatarSelection();
        }

        internal void SetPageVisible(bool visible)
        {
            if (!visible)
            {
                if (page.activeSelf) EndNameEdit();
                page.SetActive(false);
                return;
            }

            page.SetActive(true);
            string account = PlayerPrefs.GetString("LoggedInEmail", string.Empty);
            string fallback = string.IsNullOrEmpty(account) ? "Misafir" :
                PlayGamesServices.IsPlayGamesAccount(account) ? "Oyuncu" : account.Split('@')[0];
            string savedName = PlayerPrefs.GetString(AuthManager.GetAccountPrefKey(NameKey));
            displayName.text = string.IsNullOrWhiteSpace(savedName) ? fallback : savedName;

            var progress = ReadProgress();
            profileLevel.text = $"SEVİYE {progress.Level}";
            profileExperience.text = $"{progress.Experience} / {progress.Required} XP";
            profileRemaining.text = $"Seviye {progress.Level + 1} için {progress.Remaining} XP kaldı";
            SetFill(profileFill, progress.Ratio);
            playedGames.text = FormatStat(PlayerPrefs.GetInt(AuthManager.GetAccountPrefKey("Ach_GamesPlayed")));
            matches.text = FormatStat(PlayerPrefs.GetInt(AuthManager.GetAccountPrefKey("Ach_CardMatches")));
            int best = Mathf.Max(CompetitiveScores.ReadBest(account, 12), CompetitiveScores.ReadBest(account, 16));
            best = Mathf.Max(best, CompetitiveScores.ReadBest(account, 20));
            competitiveBest.text = FormatStat(Mathf.Max(best, CompetitiveScores.ReadLegacyBest()));
            if (dailyStreakBest != null)
                dailyStreakBest.text = $"En uzun su serisi  ·  {DailyStreak.Read().Best} gün";

            var achievements = GetComponentInChildren<AchievementManager>(true);
            if (achievements == null) achievements = FindObjectOfType<AchievementManager>(true);
            if (achievements != null)
            {
                int completed = 0;
                foreach (var achievement in achievements.achievements)
                    if (AchievementManager.GetProgress(achievement) >= achievement.targetValue) completed++;
                profileRemaining.text += $"\nBaşarımlar: {completed} / {achievements.achievements.Count}";
            }

            UpdateAvatarSelection();
            EndNameEdit();
            ShowTab(true);
            avatarScroll.StopMovement();
            avatarScroll.verticalNormalizedPosition = 1f;
        }

        private void ShowTab(bool showAvatars)
        {
            avatarPage.SetActive(showAvatars);
            statisticsPage.SetActive(!showAvatars);
            avatarTabIndicator.SetActive(showAvatars);
            statisticsTabIndicator.SetActive(!showAvatars);
            StyleTab(avatarTab, showAvatars);
            StyleTab(statisticsTab, !showAvatars);
        }

        private static void StyleTab(Button tab, bool selected)
        {
            tab.GetComponentInChildren<TextMeshProUGUI>().color = selected
                ? new Color32(147, 248, 228, 255) : new Color32(223, 243, 250, 255);
        }

        private void BeginNameEdit()
        {
            nameInput.SetTextWithoutNotify(displayName.text);
            nameDisplay.SetActive(false);
            nameEditor.SetActive(true);
            UpdateNameSave();
            nameInput.Select();
            nameInput.ActivateInputField();
        }

        private void UpdateNameSave() => saveNameButton.interactable = CanSaveName(nameInput.text.Trim());

        private bool CanSaveName(string value) =>
            value.Length > 0 && value.Length <= nameInput.characterLimit && value != displayName.text;

        private void SaveName()
        {
            string value = nameInput.text.Trim();
            if (!nameEditor.activeSelf || !CanSaveName(value)) return;

            PlayerPrefs.SetString(AuthManager.GetAccountPrefKey(NameKey), value);
            PlayerPrefs.Save();
            displayName.text = value;
            EndNameEdit();
        }

        private void EndNameEdit()
        {
            if (nameEditor.activeSelf) nameInput.DeactivateInputField();
            nameEditor.SetActive(false);
            nameDisplay.SetActive(true);
        }

        private void SelectAvatar(AvatarOption option)
        {
            PlayerPrefs.SetString(AuthManager.GetAccountPrefKey(AvatarKey), option.portrait.sprite.name);
            PlayerPrefs.Save();
            UpdateAvatarSelection();
        }

        internal Sprite DefaultAvatar => avatars[0].portrait.sprite;

        internal Sprite GetAvatarForAccount(string account) =>
            FindAvatar(AuthManager.GetAccountPrefKeyFromEmail(account, AvatarKey)).portrait.sprite;

        private AvatarOption FindAvatar(string key)
        {
            string savedAvatar = PlayerPrefs.GetString(key);
            return Array.Find(avatars, option => option.portrait.sprite.name == savedAvatar) ?? avatars[0];
        }

        private void UpdateAvatarSelection()
        {
            var selected = FindAvatar(AuthManager.GetAccountPrefKey(AvatarKey));

            menuAvatar.sprite = selected.portrait.sprite;
            profileAvatar.sprite = selected.portrait.sprite;
            profileAvatarName.text = selected.displayName;
            foreach (var option in avatars)
                option.selection.SetActive(option == selected);
        }

        internal static (int Level, int Experience, int Required, int Remaining, float Ratio) ReadProgress()
        {
            int level = PlayerProgress.Level;
            int required = PlayerProgress.RequiredFor(level);
            int experience = Mathf.Clamp(PlayerProgress.Experience, 0, required);
            return (level, experience, required, required - experience, (float)experience / required);
        }

        private static void SetFill(RectTransform fill, float ratio) =>
            fill.anchorMax = new Vector2(ratio, 1);

        private static string FormatStat(int value) => value.ToString("N0", CultureInfo.GetCultureInfo("tr-TR"));
    }
}

